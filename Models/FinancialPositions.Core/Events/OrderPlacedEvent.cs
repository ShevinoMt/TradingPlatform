using FinancialPositions.PositionsServices.Core.Enums;

namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Step 1 of the order saga. 
    /// Published by the Trades API when a user submits an order.
    /// Consumed by the Wallet service to attempt a fund lock.
    /// </summary>
    public class OrderPlacedEvent
    {
        public Guid OrderId { get; set; }
        public Guid UserId { get; set; }
        public string InstrumentId { get; set; } = string.Empty;
        public PositionSide Side { get; set; }
        public decimal Quantity { get; set; }
        public decimal RequestedPrice { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
