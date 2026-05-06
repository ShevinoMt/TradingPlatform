using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.MatchingEngine.Services;
using FinancialPositions.PositionsServices.Core.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ZiggyCreatures.Caching.Fusion;

namespace PositionsServices.Tests
{
    public class MatchingEngineTests
    {
        private readonly HybridPriceCache cache;
        private readonly Mock<IMessageBus> bus = new();
        private readonly MatchingService matching;

        public MatchingEngineTests()
        {
            var services = new ServiceCollection();
            services.AddFusionCache();
            cache = new HybridPriceCache(services.BuildServiceProvider().GetRequiredService<IFusionCache>());

            matching = new MatchingService(
                cache,
                bus.Object,
                NullLogger<MatchingService>.Instance);
        }

        private FundsLockedEvent BuildEvent(string instrument = "AAPL", decimal qty = 1m, decimal price = 280.14m) => new()
        {
            OrderId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            InstrumentId = instrument,
            Side = PositionSide.Buy,
            Quantity = qty,
            RequestedPrice = price,
            LockedAmount = qty * price
        };

        [Fact]
        public async Task TryFillAsync_NoPriceAvailable_PublishesFailure()
        {
            await matching.TryExecuteOrderAsync(BuildEvent());
            bus.Verify(b => b.PublishAsync(
                It.Is<OrderFillFailedEvent>(e => e.Reason.Contains("No market price")),
                Topics.OrderFillFailed), Times.Once);
            bus.Verify(b => b.PublishAsync(It.IsAny<OrderFilledEvent>(), Topics.OrderFilled), Times.Never);
        }

        [Fact]
        public async Task TryFillAsync_PriceWithinSlippage_PublishesFill()
        {
            cache.Update("AAPL", 280m, DateTime.UtcNow); // Slippage allowed is of 0.5% - 279.3 is within 5% of 280
            var evt = BuildEvent(price: 279.3m, qty: 0.5m);

            await matching.TryExecuteOrderAsync(evt);

            bus.Verify(b => b.PublishAsync(
                It.Is<OrderFilledEvent>(e =>
                    e.OrderId == evt.OrderId &&
                    e.ExecutionPrice == 280m &&
                    e.ExecutedAmount == 140m), //price * qty
                Topics.OrderFilled), Times.Once);
            bus.Verify(b => b.PublishAsync(It.IsAny<OrderFillFailedEvent>(), Topics.OrderFillFailed), Times.Never);
        }

        [Fact]
        public async Task TryFillAsync_PriceBeyondSlippage_PublishesFailure()
        {
            cache.Update("MSFT", 100m, DateTime.UtcNow); // 12% above requested - exceeds 5% slippage
            await matching.TryExecuteOrderAsync(BuildEvent(instrument: "MSFT", price: 94m));

            bus.Verify(b => b.PublishAsync(
                It.Is<OrderFillFailedEvent>(e => e.Reason.Contains("slippage")),
                Topics.OrderFillFailed), Times.Once);
            bus.Verify(b => b.PublishAsync(It.IsAny<OrderFilledEvent>(), Topics.OrderFilled), Times.Never);
        }
    }
}
