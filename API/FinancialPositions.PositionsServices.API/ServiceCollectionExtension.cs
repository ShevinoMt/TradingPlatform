using FinancialPositions.PositionsServices.Core.Repositories;
using FinancialPositions.PositionsServices.Repositories.EF;
using FinancialPositions.PositionsServices.Services;
using FinancialPositions.PositionsServices.Services.Core;
using Microsoft.EntityFrameworkCore;
using FinancialPositions.Infrastructure.MessageBus.RabbitMq;

namespace FinancialPositions.PositionsServices.API
{
    public static class ServiceCollectionExtension
    {
        public const string ConsumerGroup = "positions-service";

        public static IServiceCollection PopulateApiServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<PositionsDbContext>(options =>
            {
                var connectionString = configuration.GetConnectionString("PositionsDb");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    options.UseInMemoryDatabase("PositionsDb");
                }
                else
                {
                    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
                }
            });

            services.AddScoped<IPositionRepository, PositionRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IPositionService, PositionService>();
            services.AddScoped<IOrderTrackingService, OrderTrackingService>();

            services.AddRabbitMqMessageBus(configuration, ConsumerGroup);
            services.AddHostedService<PositionsEventHandlerService>();

            return services;
        }
    }
}
