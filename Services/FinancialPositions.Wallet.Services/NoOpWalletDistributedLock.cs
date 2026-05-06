using FinancialPositions.Wallet.Services.Core;

namespace FinancialPositions.Wallet.Services
{
    /// <summary>
    /// Fallback used when Redis locking is not configured.
    /// </summary>
    public class NoOpWalletDistributedLock : IWalletDistributedLock
    {
        public async Task<bool> ExecuteAsync(Guid userId, Func<Task> action, CancellationToken cancellationToken = default)
        {
            await action();
            return true;
        }
    }
}
