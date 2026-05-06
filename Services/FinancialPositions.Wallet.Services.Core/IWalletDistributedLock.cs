namespace FinancialPositions.Wallet.Services.Core
{
    /// <summary>
    /// Coordinates wallet balance updates so only one handler updates a wallet at a time.
    /// </summary>
    public interface IWalletDistributedLock
    {
        /// <summary>
        /// Executes the given action while holding a lock for the specified wallet. Returns true if the action was executed, false if the lock could not be acquired.
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="action"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<bool> ExecuteAsync(Guid userId, Func<Task> action, CancellationToken cancellationToken = default);
    }
}
