using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinancialPositions.Infrastructure.MessageBus.Core
{
    public interface IMessageBus
    {
        /// <summary>
        /// Publishes a message to the specified topic. The topic is used as the routing key
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="message"></param>
        /// <param name="topic"></param>
        /// <returns></returns>
        Task PublishAsync<T>(T message, string topic) where T : class;

        /// <summary>
        /// Subscribes to messages of type T on the specified topic. The handler will be called for each message received. 
        /// The topic is used as the routing key. Each subscription creates a durable queue, 
        /// so messages will be load-balanced across multiple subscribers with the same topic and handler type.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="topic"></param>
        /// <param name="handler"></param>
        /// <returns></returns>
        Task SubscribeAsync<T>(string topic, Func<T, Task> handler) where T : class;
    }
}
