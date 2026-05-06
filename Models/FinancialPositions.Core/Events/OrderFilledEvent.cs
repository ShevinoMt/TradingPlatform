using FinancialPositions.PositionsServices.Core.Enums;

namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Step 3 of the order saga.
    /// Published by the Matching Engine after a fill.
    /// Consumed by the Wallet service to confirm the debit and by the positions service to create the position record.
    /// The console Trades Logger also consumes this.
    /// </summary>
    public class OrderFilledEvent
    {
        public Guid OrderId { get; set; }
        public Guid UserId { get; set; }
        public string InstrumentId { get; set; } = string.Empty;
        public PositionSide Side { get; set; }
        public decimal Quantity { get; set; }
        public decimal ExecutionPrice { get; set; }

        /// <summary>Amount that was originally locked by the wallet.</summary>
        public decimal LockedAmount { get; set; }

        /// <summary>Actual amount debited at fill time. May differ from <see cref="LockedAmount"/>.</summary>
        public decimal ExecutedAmount { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
