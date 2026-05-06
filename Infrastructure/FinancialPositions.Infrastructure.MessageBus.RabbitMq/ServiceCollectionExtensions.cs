using FinancialPositions.Infrastructure.MessageBus.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialPositions.Infrastructure.MessageBus.RabbitMq
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers RabbitMqMessageBus as a singleton since it manages its own connection and channels internally; no need for DI scopes.
        /// </summary>
        public static IServiceCollection AddRabbitMqMessageBus(
            this IServiceCollection services,
            IConfiguration configuration,
            string consumerGroup)
        {
            services.Configure<RabbitMqOptions>(opts =>
            {
                configuration.GetSection(RabbitMqOptions.SectionName).Bind(opts);
                if (!string.IsNullOrWhiteSpace(consumerGroup))
                    opts.ConsumerGroup = consumerGroup;
            });

            services.AddSingleton<RabbitMqMessageBus>();
            services.AddSingleton<IMessageBus>(sp => sp.GetRequiredService<RabbitMqMessageBus>());
            return services;
        }
    }
}
