using FinancialPositions.Core.Events;
using FinancialPositions.PositionsServices.Core.Entities;

namespace FinancialPositions.PositionsServices.Services.Core
{
    public interface IPositionService
    {
        /// <summary>
        /// Persist a new position from a successfully filled order. This should also check for idempotency in case of duplicate events
        /// </summary>
        Task<Position> CreateFromOrderFillAsync(OrderFilledEvent orderFilled);

        /// <summary>
        /// Close a position 
        /// </summary>
        Task ClosePositionAsync(PositionClosedEvent closedEvent);

        /// <summary>
        /// Recalculate P/L of all open positions for the given price update.
        /// Publishes <c>PositionValueCalculatedEvent</c> per recalculated position.
        /// </summary>
        Task RecalculatePositionsAsync(PriceUpdatedEvent priceEvent);
    }

    public interface IOrderTrackingService
    {
        Task OnOrderPlacedAsync(OrderPlacedEvent evt);
        Task OnFundsLockedAsync(FundsLockedEvent evt);
        Task OnOrderRejectedAsync(OrderRejectedEvent evt);
        Task OnOrderFilledAsync(OrderFilledEvent evt);
        Task OnOrderFillFailedAsync(OrderFillFailedEvent evt);
    }
}
