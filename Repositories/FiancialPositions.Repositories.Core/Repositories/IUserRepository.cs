using FinancialPositions.PositionsServices.Core.Entities;

namespace FinancialPositions.PositionsServices.Core.Repositories
{
    public interface IUserRepository
    {
        /// <summary>
        /// Get a user by id.
        /// </summary>
        Task<User?> GetByIdAsync(Guid id);

        /// <summary>
        /// Get a user by username.
        /// </summary>
        Task<User?> GetByUsernameAsync(string username);

        /// <summary>
        /// Add a new user.
        /// </summary>
        Task<User> AddAsync(User user);

        /// <summary>
        /// Get all users.
        /// </summary>
        Task<IEnumerable<User>> GetAllAsync();
    }
}
