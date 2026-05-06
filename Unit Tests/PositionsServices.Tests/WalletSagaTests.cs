using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.Core.Enums;
using FinancialPositions.Wallet.Repositories.EF;
using FinancialPositions.Wallet.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace PositionsServices.Tests
{
    
    public class WalletSagaTests : IDisposable
    {
        private readonly WalletDbContext db;
        private readonly WalletRepository repo;
        private readonly Mock<IMessageBus> bus = new();
        private readonly WalletService wallet;

        public WalletSagaTests()
        {
            db = new WalletDbContext(new DbContextOptionsBuilder<WalletDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            repo = new WalletRepository(db);
            wallet = new WalletService(
                repo,
                bus.Object,
                Options.Create(new WalletOptions { StartingBalance = 10_000m, Currency = "USD" }),
                NullLogger<WalletService>.Instance,
                new NoOpWalletDistributedLock());
        }

        public void Dispose()
        {
            db.Dispose();
        }

        [Fact]
        public async Task UserRegistered_CreatesWalletWithStartingBalance()
        {
            var userId = Guid.NewGuid();
            await wallet.HandleUserRegisteredAsync(new UserRegisteredEvent { UserId = userId, Username = "u", Email = "u@x" });

            var w = await repo.GetByUserAsync(userId);
            Assert.NotNull(w);
            Assert.Equal(10_000m, w!.AvailableBalance);
        }

        [Fact]
        public async Task OrderPlaced_BuyWithEnoughFunds_LocksAndPublishesFundsLocked()
        {
            var userId = Guid.NewGuid();
            await wallet.CreateWalletAsync(userId, 10_000m);

            var orderId = Guid.NewGuid();
            await wallet.HandleOrderPlacedAsync(new OrderPlacedEvent
            {
                OrderId = orderId,
                UserId = userId,
                Side = PositionSide.Buy,
                Quantity = 0.1m,
                RequestedPrice = 50_000m,   // -> 5,000 needed
                InstrumentId = "AAPL"
            });

            var w = await repo.GetByUserAsync(userId);
            Assert.Equal(5_000m, w!.LockedBalance);
            Assert.Equal(5_000m, w.AvailableBalance);
            bus.Verify(b => b.PublishAsync(
                It.Is<FundsLockedEvent>(e => e.OrderId == orderId && e.LockedAmount == 5_000m),
                Topics.FundsLocked), Times.Once);
        }

        [Fact]
        public async Task OrderPlaced_InsufficientFunds_PublishesOrderRejected()
        {
            var userId = Guid.NewGuid();
            await wallet.CreateWalletAsync(userId, 100m);

            await wallet.HandleOrderPlacedAsync(new OrderPlacedEvent
            {
                OrderId = Guid.NewGuid(),
                UserId = userId,
                Side = PositionSide.Buy,
                Quantity = 1m,
                RequestedPrice = 50_000m,
                InstrumentId = "AAPL"
            });

            bus.Verify(b => b.PublishAsync(It.IsAny<OrderRejectedEvent>(), Topics.OrderRejected), Times.Once);
            bus.Verify(b => b.PublishAsync(It.IsAny<FundsLockedEvent>(), Topics.FundsLocked), Times.Never);
        }

        [Fact]
        public async Task OrderFillFailed_UnlocksFunds_SagaCompensation()
        {
            var userId = Guid.NewGuid();
            await wallet.CreateWalletAsync(userId, 10_000m);
            var orderId = Guid.NewGuid();

            await wallet.HandleOrderPlacedAsync(new OrderPlacedEvent
            {
                OrderId = orderId,
                UserId = userId,
                Side = PositionSide.Buy,
                Quantity = 0.1m,
                RequestedPrice = 50_000m,
                InstrumentId = "AAPL"
            });

            await wallet.HandleOrderFillFailedAsync(new OrderFillFailedEvent
            {
                OrderId = orderId,
                UserId = userId,
                LockedAmount = 5_000m,
                Reason = "no liquidity"
            });

            var w = await repo.GetByUserAsync(userId);
            Assert.Equal(0m, w!.LockedBalance);
            Assert.Equal(10_000m, w.AvailableBalance);
        }

        [Fact]
        public async Task OrderFilled_ConsumesLockAndDebitsActualAmount()
        {
            var userId = Guid.NewGuid();
            await wallet.CreateWalletAsync(userId, 10_000m);
            var orderId = Guid.NewGuid();

            await wallet.HandleOrderPlacedAsync(new OrderPlacedEvent
            {
                OrderId = orderId, UserId = userId, Side = PositionSide.Buy,
                Quantity = 0.1m, RequestedPrice = 50_000m, InstrumentId = "AAPL"
            });

            // Filled at a slightly better price than requested -> lockedAmount > executedAmount.
            await wallet.HandleOrderFilledAsync(new OrderFilledEvent
            {
                OrderId = orderId, UserId = userId,
                Quantity = 0.1m, ExecutionPrice = 49_000m,
                LockedAmount = 5_000m, ExecutedAmount = 4_900m
            });

            var w = await repo.GetByUserAsync(userId);
            Assert.Equal(0m, w!.LockedBalance);
            Assert.Equal(5_100m, w.AvailableBalance); // 5_000 originally free + 100 refund of unused lock
        }

        [Fact]
        public async Task OrderPlaced_IsIdempotent()
        {
            var userId = Guid.NewGuid();
            await wallet.CreateWalletAsync(userId, 10_000m);
            var orderId = Guid.NewGuid();

            var evt = new OrderPlacedEvent
            {
                OrderId = orderId, UserId = userId, Side = PositionSide.Buy,
                Quantity = 0.1m, RequestedPrice = 50_000m, InstrumentId = "AAPL"
            };

            await wallet.HandleOrderPlacedAsync(evt);
            await wallet.HandleOrderPlacedAsync(evt); // duplicate delivery

            var w = await repo.GetByUserAsync(userId);
            Assert.Equal(5_000m, w!.LockedBalance); // not double-locked
            bus.Verify(b => b.PublishAsync(It.IsAny<FundsLockedEvent>(), Topics.FundsLocked), Times.Once);
        }
    }
}
