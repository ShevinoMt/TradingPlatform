using FinancialPositions.Infrastructure.MessageBus.RabbitMq;
using FinancialPositions.Wallet.Core.Repositories;
using FinancialPositions.Wallet.Repositories.EF;
using FinancialPositions.Wallet.Services;
using FinancialPositions.Wallet.Services.Core;
using Microsoft.EntityFrameworkCore;
using RedLockNet;
using RedLockNet.SERedis;
using RedLockNet.SERedis.Configuration;
using StackExchange.Redis;

namespace FinancialPositions.Wallet.API
{
    public static class ServiceCollectionExtension
    {
        public const string ConsumerGroup = "wallet-service";

        public static IServiceCollection PopulateApiAndHostedServiceServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<WalletDbContext>(options =>
            {
                var connectionString = configuration.GetConnectionString("WalletDb");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    options.UseInMemoryDatabase("WalletDb");
                }
                else
                {
                    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
                }
            });

            services.Configure<WalletOptions>(configuration.GetSection(WalletOptions.SectionName));
            services.AddScoped<IWalletRepository, WalletRepository>();
            services.AddScoped<IWalletService, WalletService>();
            services.AddScoped<IWalletDistributedLock, NoOpWalletDistributedLock>();

            var redisConnectionString = configuration.GetConnectionString("Redis");
            if (!string.IsNullOrWhiteSpace(redisConnectionString))
            {
                services.AddSingleton(_ => ConnectionMultiplexer.Connect(redisConnectionString));
                services.AddSingleton<IDistributedLockFactory>(sp =>
                {
                    var mux = sp.GetRequiredService<ConnectionMultiplexer>();
                    var multiplexers = new List<RedLockMultiplexer> { new(mux) };
                    return RedLockFactory.Create(multiplexers);
                });
                services.AddScoped<IWalletDistributedLock, RedisWalletDistributedLock>();
            }

            services.AddRabbitMqMessageBus(configuration, ConsumerGroup);
            services.AddHostedService<WalletSagaHostedService>();

            return services;
        }
    }
}
