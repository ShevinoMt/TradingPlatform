using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FinancialPositions.PositionsServices.Repositories.EF
{
    public class PositionRepository : IPositionRepository
    {
        private readonly PositionsDbContext context;

        public PositionRepository(PositionsDbContext context)
        {
            this.context = context;
        }

        public async Task<Position?> GetByIdAsync(Guid id)
        {
            return await context.Positions.FindAsync(id);
        }

        public async Task<IEnumerable<Position>> GetActivePositionsByInstrumentAsync(string instrumentId)
        {
            return await context.Positions
                .Where(p => p.InstrumentId == instrumentId && !p.IsClosed)
                .ToListAsync();
        }

        public async Task<IEnumerable<Position>> GetByUserAsync(Guid userId)
        {
            return await context.Positions
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<Position> AddAsync(Position position)
        {
            context.Positions.Add(position);
            await context.SaveChangesAsync();
            return position;
        }

        public async Task UpdateAsync(Position position)
        {
            context.Positions.Update(position);
            await context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Position>> GetAllActivePositionsAsync()
        {
            return await context.Positions
                .Where(p => !p.IsClosed)
                .ToListAsync();
        }
    }
}
