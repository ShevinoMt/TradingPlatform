using FinancialPositions.Core.Events;
using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Enums;
using FinancialPositions.PositionsServices.Core.Repositories;
using FinancialPositions.PositionsServices.Services.Core;
using Microsoft.Extensions.Logging;

namespace FinancialPositions.PositionsServices.Services
{
    /// <summary>
    /// This service is responsible for tracking the status of orders as they move through the system. 
    /// It subscribes to the saga events and updates the order status in the database accordingly.
    /// This allows the API to return accurate order status when queried, and also serves as a source of truth for the current state of each order. 
    /// </summary>
    public class OrderTrackingService : IOrderTrackingService
    {
        private readonly IOrderRepository orders;
        private readonly ILogger<OrderTrackingService> logger;

        public OrderTrackingService(IOrderRepository orders, ILogger<OrderTrackingService> logger)
        {
            this.orders = orders;
            this.logger = logger;
        }

        public async Task OnOrderPlacedAsync(OrderPlacedEvent evt)
        {
            // We check if the order already exists to handle the case where the OrderPlacedEvent is published multiple times (e.g. due to retries).
            var existing = await orders.GetByIdAsync(evt.OrderId);
            if (existing != null)
                return;

            await orders.AddAsync(new Order
            {
                Id = evt.OrderId,
                UserId = evt.UserId,
                InstrumentId = evt.InstrumentId,
                Side = evt.Side,
                Quantity = evt.Quantity,
                RequestedPrice = evt.RequestedPrice,
                Status = OrderStatus.Pending,
                CreatedAt = evt.Timestamp,
                UpdatedAt = evt.Timestamp
            });
        }

        public async Task OnFundsLockedAsync(FundsLockedEvent evt)
        {
            var order = await orders.GetByIdAsync(evt.OrderId);
            if (order == null)
            {
                logger.LogWarning("Order {OrderId} not found for status update", evt.OrderId);
                return;
            }

            if (order.Status != OrderStatus.Pending) 
                return;

            order.Status = OrderStatus.Locked;
            order.LockedAmount = evt.LockedAmount;
            order.UpdatedAt = DateTime.UtcNow;
            await orders.UpdateAsync(order);
            logger.LogInformation("Order {OrderId} -> {Status} ({Reason})", order.Id, order.Status, order.StatusReason);
        }

        public async Task OnOrderRejectedAsync(OrderRejectedEvent evt)
        {
            var order = await orders.GetByIdAsync(evt.OrderId);
            if (order == null)
            {
                logger.LogWarning("Order {OrderId} not found for status update", evt.OrderId);
                return;
            }

            if (order.Status is OrderStatus.Filled or OrderStatus.FillFailed) return;

            order.Status = OrderStatus.Rejected;
            order.StatusReason = evt.Reason;
            order.UpdatedAt = DateTime.UtcNow;
            await orders.UpdateAsync(order);
            logger.LogInformation("Order {OrderId} -> {Status} ({Reason})", order.Id, order.Status, order.StatusReason);
        }

        public async Task OnOrderFilledAsync(OrderFilledEvent evt)
        {
            var order = await orders.GetByIdAsync(evt.OrderId);
            if (order == null)
            {
                logger.LogWarning("Order {OrderId} not found for status update", evt.OrderId);
                return;
            }

            if (order.Status == OrderStatus.Filled) 
                return;

            order.Status = OrderStatus.Filled;
            order.ExecutionPrice = evt.ExecutionPrice;
            order.ExecutedAmount = evt.ExecutedAmount;
            order.PositionId = evt.OrderId; // we use orderId == positionId
            order.UpdatedAt = DateTime.UtcNow;
            await orders.UpdateAsync(order);
            logger.LogInformation("Order {OrderId} -> {Status} ({Reason})", order.Id, order.Status, order.StatusReason);
        }

        public async Task OnOrderFillFailedAsync(OrderFillFailedEvent evt)
        {
            var order = await orders.GetByIdAsync(evt.OrderId);
            if (order == null)
            {
                logger.LogWarning("Order {OrderId} not found for status update", evt.OrderId);
                return;
            }

            if (order.Status is OrderStatus.Filled) 
                return;

            order.Status = OrderStatus.FillFailed;
            order.StatusReason = evt.Reason;
            order.UpdatedAt = DateTime.UtcNow;
            await orders.UpdateAsync(order);
            logger.LogInformation("Order {OrderId} -> {Status} ({Reason})", order.Id, order.Status, order.StatusReason);
        }
    }
}
