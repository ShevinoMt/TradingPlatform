namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Event to update instrument prices. In a real system, this would likely be a little more complex 
    /// </summary>
    public class PriceUpdatedEvent
    {
        public string InstrumentId { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
