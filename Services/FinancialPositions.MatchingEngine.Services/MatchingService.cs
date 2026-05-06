using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.MatchingEngine.Services.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinancialPositions.MatchingEngine.Services
{
    public class MatchingService : IMatchingService
    {
        private readonly IPriceCache priceCache;
        private readonly IMessageBus bus;
        private readonly ILogger<MatchingService> logger;
        //Maximum acceptable percentage difference between the requested price and the live market price. Anything beyond this the order is rejected.
        private const decimal DEFAULTSLIPPAGE = 0.05m; // 5%

        public MatchingService(
            IPriceCache priceCache,
            IMessageBus bus,
            ILogger<MatchingService> logger)
        {
            this.priceCache = priceCache;
            this.bus = bus;
            this.logger = logger;
        }

        /// <summary>
        /// Tries to fill the order. Order is already funded 
        /// </summary>
        /// <param name="evt"></param>
        /// <returns></returns>
        public async Task TryExecuteOrderAsync(FundsLockedEvent evt)
        {
            var current = priceCache.GetLatest(evt.InstrumentId);
            if (current is null)
            {
                await PublishFail(evt, "No market price available for instrument");
                return;
            }

            var slippage = Math.Abs((current.Value - evt.RequestedPrice) / evt.RequestedPrice);

            //Maximum acceptable percentage difference between the requested price and the live market price. Beyond this the order is rejected.
            if (slippage > DEFAULTSLIPPAGE)
            {
                await PublishFail(evt,
                    $"Price moved beyond slippage tolerance ({slippage:P2} > {DEFAULTSLIPPAGE:P2}). " +
                    $"Requested {evt.RequestedPrice}, current {current.Value}");
                return;
            }

            var executedAmount = evt.Quantity * current.Value;

            
            await bus.PublishAsync(new OrderFilledEvent
            {
                OrderId = evt.OrderId,
                UserId = evt.UserId,
                InstrumentId = evt.InstrumentId,
                Side = evt.Side,
                Quantity = evt.Quantity,
                ExecutionPrice = current.Value,
                LockedAmount = evt.LockedAmount,
                ExecutedAmount = executedAmount,
                Timestamp = DateTime.UtcNow
            }, Topics.OrderFilled);

            logger.LogInformation(
                "FILL  | order={OrderId} {Side} {Qty} {Instrument} @ {Price} (slippage {Slip:P2})",
                evt.OrderId, evt.Side, evt.Quantity, evt.InstrumentId, current.Value, slippage);

        }

        private Task PublishFail(FundsLockedEvent evt, string reason)
        {
            logger.LogWarning("FAIL | order={OrderId} {Reason}", evt.OrderId, reason);
            return bus.PublishAsync(new OrderFillFailedEvent
            {
                OrderId = evt.OrderId,
                UserId = evt.UserId,
                LockedAmount = evt.LockedAmount,
                Reason = reason,
                Timestamp = DateTime.UtcNow
            }, Topics.OrderFillFailed);
        }
    }
}
