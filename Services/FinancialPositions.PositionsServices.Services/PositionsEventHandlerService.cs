using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.Services.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinancialPositions.PositionsServices.Services
{
    /// <summary>
    /// Subscribes the Positions service to the saga events. 
    /// Each event creates a fresh scope so the EF DbContext is per-message and the order-tracking + position writes don't fight over the same context.
    /// </summary>
    public class PositionsEventHandlerService : IHostedService
    {
        private readonly IMessageBus bus;
        private readonly IServiceProvider serviceProvider;
        private readonly ILogger<PositionsEventHandlerService> logger;

        public PositionsEventHandlerService(
            IMessageBus bus,
            IServiceProvider sp,
            ILogger<PositionsEventHandlerService> logger)
        {
            this.bus = bus;
            serviceProvider = sp;
            this.logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("Starting positions subscriptions");

            await bus.SubscribeAsync<OrderPlacedEvent>(Topics.OrderPlaced,
                evt => Tracking(t => t.OnOrderPlacedAsync(evt)));

            await bus.SubscribeAsync<FundsLockedEvent>(Topics.FundsLocked,
                evt => Tracking(t => t.OnFundsLockedAsync(evt)));

            await bus.SubscribeAsync<OrderRejectedEvent>(Topics.OrderRejected,
                evt => Tracking(t => t.OnOrderRejectedAsync(evt)));

            await bus.SubscribeAsync<OrderFillFailedEvent>(Topics.OrderFillFailed,
                evt => Tracking(t => t.OnOrderFillFailedAsync(evt)));

            await bus.SubscribeAsync<OrderFilledEvent>(Topics.OrderFilled, async evt =>
            {
                using var scope = serviceProvider.CreateScope();
                var positions = scope.ServiceProvider.GetRequiredService<IPositionService>();
                var tracking = scope.ServiceProvider.GetRequiredService<IOrderTrackingService>();

                //add the position and update tracking
                await positions.CreateFromOrderFillAsync(evt);
                await tracking.OnOrderFilledAsync(evt);
            });

            await bus.SubscribeAsync<PositionClosedEvent>(Topics.PositionClosed, async evt =>
            {
                using var scope = serviceProvider.CreateScope();
                var positions = scope.ServiceProvider.GetRequiredService<IPositionService>();
                await positions.ClosePositionAsync(evt);
            });

            await bus.SubscribeAsync<PriceUpdatedEvent>(Topics.PriceUpdated, async evt =>
            {
                using var scope = serviceProvider.CreateScope();
                var positions = scope.ServiceProvider.GetRequiredService<IPositionService>();
                await positions.RecalculatePositionsAsync(evt);
            });

            logger.LogInformation("Positions subscriptions active");
        }

        private async Task Tracking(Func<IOrderTrackingService, Task> action)
        {
            using var scope = serviceProvider.CreateScope();
            var tracking = scope.ServiceProvider.GetRequiredService<IOrderTrackingService>();
            await action(tracking);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
