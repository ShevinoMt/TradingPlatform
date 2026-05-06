using FinancialPositions.PositionsServices.Core.Enums;

namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Step 2 of the order saga. 
    /// Published by the Wallet service after it has successfully locked funds for the order. 
    /// Consumed by the Matching Engine.
    /// </summary>
    public class FundsLockedEvent
    {
        public Guid OrderId { get; set; }
        public Guid UserId { get; set; }
        public decimal LockedAmount { get; set; }
        public string InstrumentId { get; set; } = string.Empty;
        public PositionSide Side { get; set; }
        public decimal Quantity { get; set; }
        public decimal RequestedPrice { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
