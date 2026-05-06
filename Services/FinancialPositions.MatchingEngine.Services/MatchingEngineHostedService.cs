using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.MatchingEngine.Services.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinancialPositions.MatchingEngine.Services
{
    /// <summary>
    /// Wires the matching engine into the message bus: subscribes to live prices
    /// (to keep the cache warm) and to <c>FundsLockedEvent</c> (to attempt fills).
    /// </summary>
    public class MatchingEngineHostedService : IHostedService
    {
        private readonly IMessageBus bus;
        private readonly IPriceCache priceCache;
        private readonly IMatchingService matching;
        private readonly ILogger<MatchingEngineHostedService> logger;

        public MatchingEngineHostedService(
            IMessageBus bus,
            IPriceCache priceCache,
            IMatchingService matching,
            ILogger<MatchingEngineHostedService> logger)
        {
            this.bus = bus;
            this.priceCache = priceCache;
            this.matching = matching;
            this.logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("Starting matching engine subscriptions");

            await bus.SubscribeAsync<PriceUpdatedEvent>(Topics.PriceUpdated, evt =>
            {
                //update price in cache
                priceCache.Update(evt.InstrumentId, evt.Price, evt.Timestamp);
                return Task.CompletedTask;
            });

            await bus.SubscribeAsync<FundsLockedEvent>(Topics.FundsLocked, matching.TryExecuteOrderAsync);

            logger.LogInformation("Matching engine ready");
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
