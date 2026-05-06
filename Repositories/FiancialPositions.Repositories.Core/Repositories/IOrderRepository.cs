using FinancialPositions.PositionsServices.Core.Entities;

namespace FinancialPositions.PositionsServices.Core.Repositories
{
    public interface IOrderRepository
    {
        Task<Order?> GetByIdAsync(Guid id);
        Task<IEnumerable<Order>> GetByUserAsync(Guid userId);
        Task<Order> AddAsync(Order order);
        Task UpdateAsync(Order order);
    }
}
