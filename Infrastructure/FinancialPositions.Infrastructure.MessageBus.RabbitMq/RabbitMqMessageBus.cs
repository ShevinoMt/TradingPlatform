using System.Text;
using System.Text.Json;
using FinancialPositions.Infrastructure.MessageBus.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace FinancialPositions.Infrastructure.MessageBus.RabbitMq
{
    /// <summary>
    /// RabbitMQ-backed implementation of <see cref="IMessageBus"/>.
    /// Uses a single durable topic exchange. Each <see cref="SubscribeAsync"/>
    /// call creates (or attaches to) a durable queue named
    /// <c>{ConsumerGroup}.{topic}</c> bound to that exchange with the topic
    /// as the routing key.
    /// </summary>
    public class RabbitMqMessageBus : IMessageBus, IDisposable
    {
        private readonly RabbitMqOptions options;
        private readonly ILogger<RabbitMqMessageBus> logger;
        private readonly object publishLock = new();
        private readonly List<IModel> consumerChannels = new();
        private IConnection? connection;
        private IModel? publishChannel;
        private bool disposed;

        public RabbitMqMessageBus(IOptions<RabbitMqOptions> options, ILogger<RabbitMqMessageBus> logger)
        {
            this.options = options.Value;
            this.logger = logger;
        }

        /// <summary>
        /// Publishes a message to the specified topic. The topic is used as the routing key
        /// Message is serialized as JSON.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="message"></param>
        /// <param name="topic"></param>
        /// <returns></returns>
        public Task PublishAsync<T>(T message, string topic) where T : class
        {
            EnsureConnection();
            var channel = publishChannel!;
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            lock (publishLock)
            {
                var props = channel.CreateBasicProperties();
                props.ContentType = "application/json";
                props.DeliveryMode = 2; // persistent
                props.MessageId = Guid.NewGuid().ToString();
                props.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                props.Type = typeof(T).Name;
                channel.BasicPublish(options.ExchangeName, topic, props, body);
            }

            logger.LogDebug("Published {Type} to {Exchange}/{Topic}", typeof(T).Name, options.ExchangeName, topic);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Subscribes to messages of type T on the specified topic. The handler will be called for each message received.
        /// Message is deserialized from JSON.  
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="topic"></param>
        /// <param name="handler"></param>
        /// <returns></returns>
        public Task SubscribeAsync<T>(string topic, Func<T, Task> handler) where T : class
        {
            EnsureConnection();
            var channel = connection!.CreateModel();
            channel.ExchangeDeclare(options.ExchangeName, ExchangeType.Topic, durable: true);

            var queueName = $"{options.ConsumerGroup}.{topic}";
            channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(queueName, options.ExchangeName, topic);
            channel.BasicQos(prefetchSize: 0, prefetchCount: 16, global: false);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    var message = JsonSerializer.Deserialize<T>(json);
                    if (message != null)
                    {
                        await handler(message);
                    }
                    channel.BasicAck(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to process message from {Queue} (topic {Topic})", queueName, topic);
                    channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                }
            };

            channel.BasicConsume(queueName, autoAck: false, consumer: consumer);
            consumerChannels.Add(channel);

            logger.LogInformation("Subscribed {ConsumerGroup} to topic {Topic} via queue {Queue}",
                options.ConsumerGroup, topic, queueName);

            return Task.CompletedTask;
        }

        private void EnsureConnection()
        {
            if (connection is { IsOpen: true } && publishChannel is { IsOpen: true })
                return;

            lock (publishLock)
            {
                if (connection is { IsOpen: true } && publishChannel is { IsOpen: true })
                    return;

                var factory = new ConnectionFactory
                {
                    HostName = options.HostName,
                    Port = options.Port,
                    UserName = options.UserName,
                    Password = options.Password,
                    VirtualHost = options.VirtualHost,
                    DispatchConsumersAsync = true,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                };

                var deadline = DateTime.UtcNow.AddSeconds(options.ConnectRetrySeconds);
                Exception? lastError = null;
                while (DateTime.UtcNow < deadline)
                {
                    try
                    {
                        connection = factory.CreateConnection($"financialpositions.{options.ConsumerGroup}");
                        publishChannel = connection.CreateModel();
                        publishChannel.ExchangeDeclare(options.ExchangeName, ExchangeType.Topic, durable: true);
                        logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}", options.HostName, options.Port);
                        return;
                    }
                    catch (BrokerUnreachableException ex)
                    {
                        lastError = ex;
                        logger.LogWarning("RabbitMQ at {Host}:{Port} not yet reachable, retrying...",
                            options.HostName, options.Port);
                        Thread.Sleep(TimeSpan.FromSeconds(2));
                    }
                }
                throw new InvalidOperationException(
                    $"Could not connect to RabbitMQ at {options.HostName}:{options.Port} within {options.ConnectRetrySeconds}s",
                    lastError);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            foreach (var ch in consumerChannels)
            {
                try { ch.Close(); ch.Dispose(); } catch { /* swallow */ }
            }
            try { publishChannel?.Close(); publishChannel?.Dispose(); } catch { /* swallow */ }
            try { connection?.Close(); connection?.Dispose(); } catch { /* swallow */ }
        }
    }
}
