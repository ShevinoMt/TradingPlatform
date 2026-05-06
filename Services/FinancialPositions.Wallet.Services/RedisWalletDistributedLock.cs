using FinancialPositions.Wallet.Services.Core;
using Microsoft.Extensions.Logging;
using RedLockNet;

namespace FinancialPositions.Wallet.Services
{
    public class RedisWalletDistributedLock : IWalletDistributedLock
    {
        private static readonly TimeSpan LockExpiry = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan WaitTime = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan RetryTime = TimeSpan.FromMilliseconds(200);
        private readonly IDistributedLockFactory distributedLockFactory;
        private readonly ILogger<RedisWalletDistributedLock> logger;

        public RedisWalletDistributedLock(
            IDistributedLockFactory distributedLockFactory,
            ILogger<RedisWalletDistributedLock> logger)
        {
            this.distributedLockFactory = distributedLockFactory;
            this.logger = logger;
        }

        public async Task<bool> ExecuteAsync(Guid userId, Func<Task> action, CancellationToken cancellationToken = default)
        {
            var resource = $"wallet:{userId:N}";
            var redLock = await distributedLockFactory.CreateLockAsync(
                resource,
                LockExpiry,
                WaitTime,
                RetryTime,
                cancellationToken);

            await using (redLock)
            {
                if (!redLock.IsAcquired)
                {
                    logger.LogWarning("Unable to acquire wallet lock for user {UserId}", userId);
                    return false;
                }

                await action();
                return true;
            }
        }
    }
}
