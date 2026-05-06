using FinancialPositions.Core.Events;

namespace FinancialPositions.MatchingEngine.Services.Core
{
    public interface IMatchingService
    {
        /// <summary>
        /// Tries to execute the given, already funded, order.
        /// </summary>
        Task TryExecuteOrderAsync(FundsLockedEvent evt);
    }
}
