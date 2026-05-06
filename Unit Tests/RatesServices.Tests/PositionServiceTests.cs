using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Enums;
using FinancialPositions.PositionsServices.Core.Repositories;
using FinancialPositions.PositionsServices.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace PositionsServices.Tests
{
    public class PositionServiceTests
    {
        private readonly Mock<IPositionRepository> positionRepositoryMock;
        private readonly Mock<IMessageBus> messageBusMock;
        private readonly Mock<ILogger<PositionService>> loggerMock;
        private readonly PositionService service;

        public PositionServiceTests()
        {
            positionRepositoryMock = new Mock<IPositionRepository>();
            messageBusMock = new Mock<IMessageBus>();
            loggerMock = new Mock<ILogger<PositionService>>();

            service = new PositionService(
                positionRepositoryMock.Object,
                messageBusMock.Object,
                loggerMock.Object);
        }

        [Fact]
        public async Task RecalculatePositionsAsync_PublishesProfitLossForBuy()
        {
            var instrumentId = "AAPL";
            var position = new Position
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                InstrumentId = instrumentId,
                Quantity = 1m,
                InitialRate = 50000m,
                Side = PositionSide.Buy
            };

            positionRepositoryMock
                .Setup(x => x.GetActivePositionsByInstrumentAsync(instrumentId))
                .ReturnsAsync(new[] { position });

            await service.RecalculatePositionsAsync(new PriceUpdatedEvent
            {
                InstrumentId = instrumentId,
                Price = 55000m,
                Timestamp = DateTime.UtcNow
            });

            messageBusMock.Verify(x => x.PublishAsync(
                It.Is<PositionValueCalculatedEvent>(e => e.PositionId == position.Id && e.ProfitLoss == 5000m),
                Topics.PositionValues), Times.Once);
        }

        

        [Fact]
        public async Task CreateFromOrderFillAsync_PersistsPositionWithUserAndExecutionPrice()
        {
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var orderFilled = new OrderFilledEvent
            {
                OrderId = orderId,
                UserId = userId,
                InstrumentId = "AAPL",
                Side = PositionSide.Buy,
                Quantity = 1m,
                ExecutionPrice = 50500m,
                LockedAmount = 50000m,
                ExecutedAmount = 50500m,
                Timestamp = DateTime.UtcNow
            };

            var result = await service.CreateFromOrderFillAsync(orderFilled);

            Assert.Equal(orderId, result.Id);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(50500m, result.InitialRate);
            Assert.False(result.IsClosed);
            positionRepositoryMock.Verify(x => x.AddAsync(It.Is<Position>(p => p.UserId == userId && p.Id == orderId)), Times.Once);
        }

        [Fact]
        public async Task CreateFromOrderFillAsync_IsIdempotent()
        {
            var orderId = Guid.NewGuid();
            var existing = new Position { Id = orderId, IsClosed = false };
            positionRepositoryMock.Setup(x => x.GetByIdAsync(orderId)).ReturnsAsync(existing);

            var orderFilled = new OrderFilledEvent { OrderId = orderId, UserId = Guid.NewGuid(), Quantity = 1m, ExecutionPrice = 100m };
            var result = await service.CreateFromOrderFillAsync(orderFilled);

            Assert.Same(existing, result);
            positionRepositoryMock.Verify(x => x.AddAsync(It.IsAny<Position>()), Times.Never);
        }

        [Fact]
        public async Task ClosePositionAsync_ClosesExistingPosition()
        {
            var positionId = Guid.NewGuid();
            var position = new Position { Id = positionId, IsClosed = false };
            positionRepositoryMock.Setup(x => x.GetByIdAsync(positionId)).ReturnsAsync(position);

            await service.ClosePositionAsync(new PositionClosedEvent { PositionId = positionId, Timestamp = DateTime.UtcNow });

            Assert.True(position.IsClosed);
            Assert.NotNull(position.ClosedAt);
            positionRepositoryMock.Verify(x => x.UpdateAsync(position), Times.Once);
        }

        [Fact]
        public async Task ClosePositionAsync_IsIdempotent()
        {
            var positionId = Guid.NewGuid();
            var position = new Position { Id = positionId, IsClosed = true, ClosedAt = DateTime.UtcNow };
            positionRepositoryMock.Setup(x => x.GetByIdAsync(positionId)).ReturnsAsync(position);

            await service.ClosePositionAsync(new PositionClosedEvent { PositionId = positionId, Timestamp = DateTime.UtcNow });

            positionRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Position>()), Times.Never);
        }
    }
}
