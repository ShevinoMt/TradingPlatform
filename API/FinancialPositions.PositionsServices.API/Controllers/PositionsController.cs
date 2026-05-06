using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.Core.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPositions.PositionsServices.API.Controllers
{
    /// <summary>
    /// Endpoints for retrieving and closing positions.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class PositionsController : ControllerBase
    {
        private readonly IPositionRepository positionRepository;
        private readonly IUserRepository userRepository;
        private readonly IMessageBus messageBus;
        private readonly ILogger<PositionsController> logger;

        public PositionsController(
            IPositionRepository positionRepository,
            IUserRepository userRepository,
            IMessageBus messageBus,
            ILogger<PositionsController> logger)
        {
            this.positionRepository = positionRepository;
            this.userRepository = userRepository;
            this.messageBus = messageBus;
            this.logger = logger;
        }

        /// <summary>
        /// Get open positions
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetActivePositions()
        {
            var positions = await positionRepository.GetAllActivePositionsAsync();
            return Ok(positions);
        }

        /// <summary>
        /// Get position by id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPosition(Guid id)
        {
            var position = await positionRepository.GetByIdAsync(id);
            if (position == null) 
                return NotFound();


            return Ok(position);
        }

        /// <summary>
        /// Get positions by user id
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        [HttpGet("by-user/{userId}")]
        public async Task<IActionResult> GetByUser(Guid userId)
        {
            var user = await userRepository.GetByIdAsync(userId);
            if (user == null) 
                return NotFound(new { error = $"User {userId} not found" });


            var positions = await positionRepository.GetByUserAsync(userId);
            return Ok(positions);
        }

        /// <summary>
        /// Close position
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> ClosePosition(Guid id)
        {
            var position = await positionRepository.GetByIdAsync(id);

            if (position == null) 
                return NotFound();


            if (position.IsClosed) 
                return BadRequest(new { error = "Position is already closed" });

            await messageBus.PublishAsync(new PositionClosedEvent
            {
                PositionId = id,
                Timestamp = DateTime.UtcNow
            }, Topics.PositionClosed);

            logger.LogInformation("Published position closed for {PositionId}", id);
            return Accepted();
        }
    }
}
