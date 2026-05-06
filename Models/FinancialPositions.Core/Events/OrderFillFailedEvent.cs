namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Step 3 of the order saga when it fails.
    /// Published by the Matching Engine when a fill cannot be made
    /// The Wallet service consumes this to unlock the previously locked funds.
    /// </summary>
    public class OrderFillFailedEvent
    {
        public Guid OrderId { get; set; }
        public Guid UserId { get; set; }
        public decimal LockedAmount { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
