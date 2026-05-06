using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.Wallet.Services.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinancialPositions.Wallet.Services
{
    /// <summary>
    /// Subscribes the wallet to the saga events 
    /// </summary>
    public class WalletSagaHostedService : IHostedService
    {
        private readonly IMessageBus bus;
        private readonly IServiceProvider serviceProvider;
        private readonly ILogger<WalletSagaHostedService> logger;

        public WalletSagaHostedService(IMessageBus bus, IServiceProvider sp, ILogger<WalletSagaHostedService> logger)
        {
            this.bus = bus;
            serviceProvider = sp;
            this.logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("Starting wallet subscriptions");

            //This essentially will create a wallet for the user 
            await bus.SubscribeAsync<UserRegisteredEvent>(Topics.UserRegistered,
                evt => Dispatch(s => s.HandleUserRegisteredAsync(evt)));

            await bus.SubscribeAsync<OrderPlacedEvent>(Topics.OrderPlaced,
                evt => Dispatch(s => s.HandleOrderPlacedAsync(evt)));

            await bus.SubscribeAsync<OrderFilledEvent>(Topics.OrderFilled,
                evt => Dispatch(s => s.HandleOrderFilledAsync(evt)));

            await bus.SubscribeAsync<OrderFillFailedEvent>(Topics.OrderFillFailed,
                evt => Dispatch(s => s.HandleOrderFillFailedAsync(evt)));

            logger.LogInformation("Wallet subscriptions active");
        }

        // Helper to dispatch a message to a new scope and resolve the wallet service.
        // IWalletService is registered as scoped so each message gets a fresh instance and DbContext.
        private async Task Dispatch(Func<IWalletService, Task> action)
        {
            using var scope = serviceProvider.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<IWalletService>();
            await action(svc);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
