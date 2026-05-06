namespace FinancialPositions.MatchingEngine.Services.Core
{
    /// <summary>
    /// Snapshot of the latest known prices, fed by <c>PriceUpdatedEvent</c> messages
    /// and queried by the matching engine to fill orders.
    /// </summary>
    public interface IPriceCache
    {
        void Update(string instrumentId, decimal price, DateTime timestamp);
        decimal? GetLatest(string instrumentId);
    }
}
