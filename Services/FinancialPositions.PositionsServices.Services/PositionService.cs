using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Repositories;
using FinancialPositions.PositionsServices.Services.Core;
using Microsoft.Extensions.Logging;

namespace FinancialPositions.PositionsServices.Services
{
    public class PositionService : IPositionService
    {
        private readonly IPositionRepository positionRepository;
        private readonly IMessageBus messageBus;
        private readonly ILogger<PositionService> logger;

        public PositionService(
            IPositionRepository positionRepository,
            IMessageBus messageBus,
            ILogger<PositionService> logger)
        {
            this.positionRepository = positionRepository;
            this.messageBus = messageBus;
            this.logger = logger;
        }

        /// <summary>
        /// Persist a new position from a successfully filled order. This should also check for idempotency in case of duplicate events
        /// </summary>
        /// <param name="orderFilled"></param>
        /// <returns></returns>
        public async Task<Position> CreateFromOrderFillAsync(OrderFilledEvent orderFilled)
        {
            // Idempotency: an OrderFilledEvent may be redelivered. We treat the order id
            // as the position id so a duplicate insert would be detected; do an existence
            // check first to avoid unique-key noise.
            var existing = await positionRepository.GetByIdAsync(orderFilled.OrderId);
            if (existing != null)
            {
                logger.LogDebug("Position for order {OrderId} already exists - skipping", orderFilled.OrderId);
                return existing;
            }

            var position = new Position
            {
                Id = orderFilled.OrderId,
                UserId = orderFilled.UserId,
                InstrumentId = orderFilled.InstrumentId,
                Quantity = orderFilled.Quantity,
                InitialRate = orderFilled.ExecutionPrice,
                Side = orderFilled.Side,
                CreatedAt = orderFilled.Timestamp,
                IsClosed = false
            };

            await positionRepository.AddAsync(position);
            logger.LogInformation(
                "Created position {PositionId} for user {UserId} from filled order ({Side} {Qty} {Instrument} @ {Price})",
                position.Id, position.UserId, position.Side, position.Quantity, position.InstrumentId, position.InitialRate);
            return position;
        }

        public async Task ClosePositionAsync(PositionClosedEvent closedEvent)
        {
            var position = await positionRepository.GetByIdAsync(closedEvent.PositionId);
            if (position == null)
            {
                logger.LogWarning("Position {PositionId} not found", closedEvent.PositionId);
                return;
            }
            if (position.IsClosed) return;

            position.IsClosed = true;
            position.ClosedAt = closedEvent.Timestamp;
            await positionRepository.UpdateAsync(position);
            logger.LogInformation("Position {PositionId} closed", position.Id);
        }

        /// <summary>
        /// Recalculate the profit/loss for all active positions of the given instrument based on the new price and publish PositionValueCalculatedEvent for each. 
        /// This will be called when a new price update is received for an instrument.
        /// </summary>
        /// <param name="priceEvent"></param>
        /// <returns></returns>
        public async Task RecalculatePositionsAsync(PriceUpdatedEvent priceEvent)
        {
            var positions = await positionRepository
                .GetActivePositionsByInstrumentAsync(priceEvent.InstrumentId);

            foreach (var position in positions)
            {
                var profitLoss = position.CalculateProfitLoss(priceEvent.Price);
                logger.LogDebug(
                    "Position {PositionId} ({Side} {Qty} {Instrument}) P/L: {PL} at price {Price}",
                    position.Id, position.Side, position.Quantity, position.InstrumentId, profitLoss, priceEvent.Price);

                await messageBus.PublishAsync(new PositionValueCalculatedEvent
                {
                    PositionId = position.Id,
                    InstrumentId = position.InstrumentId,
                    ProfitLoss = profitLoss,
                    CurrentRate = priceEvent.Price,
                    Timestamp = DateTime.UtcNow
                }, Topics.PositionValues);
            }
        }
    }
}
