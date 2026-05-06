using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinancialPositions.TradesLogger
{
    /// <summary>
    /// Subscribes to order events and prints a one-line audit trail per event.
    /// Demonstrates that the message queue and saga are working end-to-end.
    /// </summary>
    public class TradesLoggerService : IHostedService
    {
        private readonly IMessageBus bus;
        private readonly ILogger<TradesLoggerService> logger;

        public TradesLoggerService(IMessageBus bus, ILogger<TradesLoggerService> logger)
        {
            this.bus = bus;
            this.logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("Trades logger starting,  subscribing to order events");

            await bus.SubscribeAsync<OrderPlacedEvent>(Topics.OrderPlaced, e =>
            {
                logger.LogInformation("PLACED | order={OrderId} user={UserId} {Side} {Qty} {Instrument} @ {Price}",
                    e.OrderId, e.UserId, e.Side, e.Quantity, e.InstrumentId, e.RequestedPrice);
                return Task.CompletedTask;
            });

            await bus.SubscribeAsync<FundsLockedEvent>(Topics.FundsLocked, e =>
            {
                logger.LogInformation("LOCKED | order={OrderId} user={UserId} amount={Amount}",
                    e.OrderId, e.UserId, e.LockedAmount);
                return Task.CompletedTask;
            });

            await bus.SubscribeAsync<OrderRejectedEvent>(Topics.OrderRejected, e =>
            {
                logger.LogWarning("REJECTED | order={OrderId} user={UserId} reason={Reason}",
                    e.OrderId, e.UserId, e.Reason);
                return Task.CompletedTask;
            });

            await bus.SubscribeAsync<OrderFilledEvent>(Topics.OrderFilled, e =>
            {
                logger.LogInformation(
                    "FILLED | order={OrderId} user={UserId} {Side} {Qty} {Instrument} @ {Price} (cost {Cost})",
                    e.OrderId, e.UserId, e.Side, e.Quantity, e.InstrumentId, e.ExecutionPrice, e.ExecutedAmount);
                return Task.CompletedTask;
            });

            await bus.SubscribeAsync<OrderFillFailedEvent>(Topics.OrderFillFailed, e =>
            {
                logger.LogWarning("FAILED | order={OrderId} user={UserId} reason={Reason} (unlocking {Amount})",
                    e.OrderId, e.UserId, e.Reason, e.LockedAmount);
                return Task.CompletedTask;
            });

            logger.LogInformation("Trades logger ready. Awaiting events...");
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("Trades logger stopping.");
            return Task.CompletedTask;
        }
    }
}
