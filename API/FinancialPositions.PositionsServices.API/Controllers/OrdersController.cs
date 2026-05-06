using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.API.Models;
using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Enums;
using FinancialPositions.PositionsServices.Core.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPositions.PositionsServices.API.Controllers
{
    /// <summary>
    /// Order entry point. The API never fills an order directly - it persists a
    /// pending order, publishes OrderPlacedEvent, and returns 202.
    /// The Wallet service then locks funds, the Matching Engine fills, and the
    /// Positions saga handler creates the Position from the resulting OrderFilledEvent.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderRepository orders;
        private readonly IUserRepository users;
        private readonly IMessageBus bus;
        private readonly ILogger<OrdersController> logger;

        public OrdersController(
            IOrderRepository orders,
            IUserRepository users,
            IMessageBus bus,
            ILogger<OrdersController> logger)
        {
            this.orders = orders;
            this.users = users;
            this.bus = bus;
            this.logger = logger;
        }

        /// <summary>
        /// Place a new order for an instrument.
        /// Example request MSFT or AAPL, quantity 100, price 414.44, side Buy or Sell.
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Place([FromBody] PlaceOrderRequest request)
        {
            if (!ModelState.IsValid) 
                return BadRequest(ModelState);

            var user = await users.GetByIdAsync(request.UserId);

            if (user == null)
                return BadRequest(new { error = $"User {request.UserId} is not registered" });

            var orderId = Guid.NewGuid();
            var now = DateTime.UtcNow;

            // Persist before publishing so a user can always resolve the order id.
            var order = new Order
            {
                Id = orderId,
                UserId = request.UserId,
                InstrumentId = request.InstrumentId,
                Side = request.Side,
                Quantity = request.Quantity,
                RequestedPrice = request.RequestedPrice,
                Status = OrderStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            };
            await orders.AddAsync(order);

            //Order entry
            await bus.PublishAsync(new OrderPlacedEvent
            {
                OrderId = orderId,
                UserId = request.UserId,
                InstrumentId = request.InstrumentId,
                Side = request.Side,
                Quantity = request.Quantity,
                RequestedPrice = request.RequestedPrice,
                Timestamp = now
            }, Topics.OrderPlaced);

            logger.LogInformation("Order {OrderId} placed by user {UserId} ({Side} {Qty} {Instrument} @ {Price})",
                orderId, request.UserId, request.Side, request.Quantity, request.InstrumentId, request.RequestedPrice);

            return AcceptedAtAction(nameof(Get), new { id = orderId }, new { orderId, status = order.Status.ToString() });
        }

        /// <summary>
        /// Get order
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var order = await orders.GetByIdAsync(id);

            if (order == null) 
                return NotFound();


            return Ok(order);
        }

        /// <summary>
        /// Get order by user
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        [HttpGet("by-user/{userId}")]
        public async Task<IActionResult> GetByUser(Guid userId)
        {
            var user = await users.GetByIdAsync(userId);

            if (user == null) 
                return NotFound(new { error = $"User {userId} not found" });


            var userOrders = await orders.GetByUserAsync(userId);
            return Ok(userOrders);
        }
    }
}
