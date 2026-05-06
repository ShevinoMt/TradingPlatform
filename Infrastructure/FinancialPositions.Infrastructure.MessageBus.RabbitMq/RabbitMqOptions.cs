namespace FinancialPositions.Infrastructure.MessageBus.RabbitMq
{
    public class RabbitMqOptions
    {
        public const string SectionName = "RabbitMq";

        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string VirtualHost { get; set; } = "/";

        /// <summary>
        /// Topic exchange used by all services in the system.
        /// </summary>
        public string ExchangeName { get; set; } = "financialpositions.events";

        /// <summary>
        /// Logical name of the consumer (used to compose durable queue names).
        /// Two instances of the same service share the queue (work queue),
        /// while different services get different queues (broadcast).
        /// </summary>
        public string ConsumerGroup { get; set; } = "default";

        /// <summary>
        /// How many seconds to keep retrying when RabbitMQ is unreachable on startup.
        /// </summary>
        public int ConnectRetrySeconds { get; set; } = 60;
    }
}
