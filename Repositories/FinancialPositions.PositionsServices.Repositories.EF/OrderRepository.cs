using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FinancialPositions.PositionsServices.Repositories.EF
{
    public class OrderRepository : IOrderRepository
    {
        private readonly PositionsDbContext context;

        public OrderRepository(PositionsDbContext context)
        {
            this.context = context;
        }

        public Task<Order?> GetByIdAsync(Guid id) => context.Orders.FirstOrDefaultAsync(o => o.Id == id);

        public async Task<IEnumerable<Order>> GetByUserAsync(Guid userId)
        {
            return await context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<Order> AddAsync(Order order)
        {
            context.Orders.Add(order);
            await context.SaveChangesAsync();
            return order;
        }

        public async Task UpdateAsync(Order order)
        {
            context.Orders.Update(order);
            await context.SaveChangesAsync();
        }
    }
}
