namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Last event of the saga
    /// Published by the Wallet service when funds cannot be locked (insufficient funds). 
    /// </summary>
    public class OrderRejectedEvent
    {
        public Guid OrderId { get; set; }
        public Guid UserId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
