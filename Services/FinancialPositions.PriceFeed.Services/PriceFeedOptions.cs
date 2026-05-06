namespace FinancialPositions.PriceFeed.Services
{
    public class PriceFeedOptions
    {
        public const string SectionName = "PriceFeed";

        /// <summary>
        /// Tick interval between published price updates.
        /// </summary>
        public TimeSpan TickInterval { get; set; } = TimeSpan.FromSeconds(60);
                

        /// <summary>
        /// Initial prices 
        /// </summary>
        public Dictionary<string, decimal> StartingPrices { get; set; } 
    }
}
