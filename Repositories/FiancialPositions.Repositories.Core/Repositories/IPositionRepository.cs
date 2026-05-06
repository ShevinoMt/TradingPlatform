using FinancialPositions.PositionsServices.Core.Entities;

namespace FinancialPositions.PositionsServices.Core.Repositories
{
    public interface IPositionRepository
    {
        /// <summary>
        /// Get position by ID
        /// </summary>
        Task<Position?> GetByIdAsync(Guid id);

        /// <summary>
        /// Get active positions for a specific instrument
        /// </summary>
        Task<IEnumerable<Position>> GetActivePositionsByInstrumentAsync(string instrumentId);

        /// <summary>
        /// Get all positions placed by a specific user (active and closed).
        /// </summary>
        Task<IEnumerable<Position>> GetByUserAsync(Guid userId);

        /// <summary>
        /// Add a new position
        /// </summary>
        Task<Position> AddAsync(Position position);

        /// <summary>
        /// Update an existing position
        /// </summary>
        Task UpdateAsync(Position position);

        /// <summary>
        /// Get all active positions
        /// </summary>
        Task<IEnumerable<Position>> GetAllActivePositionsAsync();
    }
}
