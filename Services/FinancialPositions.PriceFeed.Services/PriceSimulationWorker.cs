using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinancialPositions.PriceFeed.Services
{
    /// <summary>
    /// Simulates a price feed by emitting random price updates for a configurable set of instruments.
    /// </summary>
    public class PriceSimulationWorker : BackgroundService
    {
        private readonly IMessageBus bus;
        private readonly PriceFeedOptions options;
        private readonly ILogger<PriceSimulationWorker> logger;
        private readonly Dictionary<string, decimal> prices = new();
        private readonly Random random = new();

        public PriceSimulationWorker(
            IMessageBus bus,
            IOptions<PriceFeedOptions> options,
            ILogger<PriceSimulationWorker> logger)
        {
            this.bus = bus;
            this.options = options.Value;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            foreach (var (id, price) in options.StartingPrices)
            {
                prices[id] = price;
            }
            logger.LogInformation("Price feed simulator started for {Count} instruments, tick = {Interval}",
                prices.Count, options.TickInterval);

            // Publish initial prices immediately on startup so we have a baseline before the first tick.
            await PublishAllAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(options.TickInterval, stoppingToken);
                }
                catch (OperationCanceledException) 
                { 
                    break; 
                }

                //Simulate price changes
                foreach (var instrument in prices.Keys.ToList())
                {
                    prices[instrument] = AdjustRandomlyByPercentage(prices[instrument], 2m); // Adjust by up to +/-2%
                }
                await PublishAllAsync(stoppingToken);
            }
        }

        public decimal AdjustRandomlyByPercentage(decimal value, decimal maxPercentage)
        {            
            // Random percentage between -maxPercentage and +maxPercentage
            decimal percentage = (decimal)(random.NextDouble() * (double)(maxPercentage * 2))
                                 - maxPercentage;

            // Apply percentage change
            decimal adjustedValue = value * (1 + (percentage / 100m));

            return adjustedValue;
        }

        /// <summary>
        /// publish all price changes
        /// </summary>
        /// <param name="ct"></param>
        /// <returns></returns>
        private async Task PublishAllAsync(CancellationToken ct)
        {
            foreach (var (instrument, price) in prices)
            {
                if (ct.IsCancellationRequested) return;
                await bus.PublishAsync(new PriceUpdatedEvent
                {
                    InstrumentId = instrument,
                    Price = price,
                    Timestamp = DateTime.UtcNow
                }, Topics.PriceUpdated);
            }
        }
    }
}
