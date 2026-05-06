using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FinancialPositions.PositionsServices.Repositories.EF
{
    public class UserRepository : IUserRepository
    {
        private readonly PositionsDbContext context;

        public UserRepository(PositionsDbContext context)
        {
            this.context = context;
        }

        public async Task<User?> GetByIdAsync(Guid id)
        {
            return await context.Users.FindAsync(id);
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            return await context.Users.FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task<User> AddAsync(User user)
        {
            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            return await context.Users.ToListAsync();
        }
    }
}
