using FinancialPositions.PositionsServices.Core.Enums;

namespace FinancialPositions.PositionsServices.Core.Entities
{
    public class Order
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string InstrumentId { get; set; } = string.Empty;
        public PositionSide Side { get; set; }
        public decimal Quantity { get; set; }
        public decimal RequestedPrice { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public string? StatusReason { get; set; }

        public decimal? LockedAmount { get; set; }
        public decimal? ExecutionPrice { get; set; }
        public decimal? ExecutedAmount { get; set; }
        public Guid? PositionId { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
