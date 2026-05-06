using FinancialPositions.MatchingEngine.Services.Core;
using ZiggyCreatures.Caching.Fusion;

namespace FinancialPositions.MatchingEngine.Services
{
    public class HybridPriceCache : IPriceCache
    {
        private const string CacheKeyPrefix = "instrument_price:";
        private static readonly FusionCacheEntryOptions EntryOptions = new(TimeSpan.FromHours(12));
        private readonly IFusionCache fusionCache; //FusionCache is a high-performance in-memory cache library that supports various caching strategies, including absolute and sliding expiration, cache dependencies, and more. It provides a simple API for storing and retrieving cached data, making it an ideal choice for our price cache implementation.

        public HybridPriceCache(IFusionCache fusionCache)
        {
            this.fusionCache = fusionCache;
        }

        public void Update(string instrumentId, decimal price, DateTime timestamp)
        {
            var cacheKey = BuildKey(instrumentId);
            var existing = fusionCache.GetOrDefault<PriceEntry?>(cacheKey);

            if (!existing.HasValue || existing.Value.Timestamp < timestamp)
            {
                fusionCache.Set(cacheKey, new PriceEntry(price, timestamp), EntryOptions);
            }
        }

        public decimal? GetLatest(string instrumentId)
        {
            var entry = fusionCache.GetOrDefault<PriceEntry?>(BuildKey(instrumentId));
            return entry.HasValue ? entry.Value.Price : null;
        }

        private static string BuildKey(string instrumentId) => $"{CacheKeyPrefix}{instrumentId}";
        private readonly record struct PriceEntry(decimal Price, DateTime Timestamp);
    }
}
