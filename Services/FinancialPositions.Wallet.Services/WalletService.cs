using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.Core.Enums;
using FinancialPositions.Wallet.Core.Entities;
using FinancialPositions.Wallet.Core.Enums;
using FinancialPositions.Wallet.Core.Repositories;
using FinancialPositions.Wallet.Services.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WalletEntity = FinancialPositions.Wallet.Core.Entities.Wallet;

namespace FinancialPositions.Wallet.Services
{
    public class WalletService : IWalletService
    {
        private readonly IWalletRepository repo;
        private readonly IMessageBus bus;
        private readonly WalletOptions options;
        private readonly ILogger<WalletService> logger;
        private readonly IWalletDistributedLock walletLock;

        public WalletService(
            IWalletRepository repo,
            IMessageBus bus,
            IOptions<WalletOptions> options,
            ILogger<WalletService> logger,
            IWalletDistributedLock walletLock)
        {
            this.repo = repo;
            this.bus = bus;
            this.options = options.Value;
            this.logger = logger;
            this.walletLock = walletLock;
        }

        public Task<WalletEntity?> GetByUserAsync(Guid userId) => repo.GetByUserAsync(userId);

        /// <summary>
        /// Create wallet with a starting balance
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="startingBalance"></param>
        /// <returns></returns>
        public async Task<WalletEntity> CreateWalletAsync(Guid userId, decimal startingBalance)
        {
            var existing = await repo.GetByUserAsync(userId);
            if (existing != null) return existing;

            var wallet = new WalletEntity
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Currency = options.Currency,
                AvailableBalance = startingBalance,
                LockedBalance = 0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await repo.CreateAsync(wallet);

            if (startingBalance > 0)
            {
                await repo.RecordTransactionAsync(new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    Type = WalletTransactionType.Deposit,
                    Amount = startingBalance,
                    Note = "Initial wallet balance",
                    Timestamp = DateTime.UtcNow
                });
            }

            logger.LogInformation("Created wallet {WalletId} for user {UserId} (balance {Balance} {Currency})",
                wallet.Id, userId, startingBalance, options.Currency);
            return wallet;
        }

        /// <summary>
        /// Deposit into wallet
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="amount"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<WalletEntity> DepositAsync(Guid userId, decimal amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Deposit must be positive");
            WalletEntity? updatedWallet = null;
            var acquired = await walletLock.ExecuteAsync(userId, async () =>
            {
                var wallet = await repo.GetByUserAsync(userId)
                             ?? await CreateWalletAsync(userId, 0);

                wallet.Deposit(amount);
                await repo.UpdateAsync(wallet);
                await repo.RecordTransactionAsync(new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    Type = WalletTransactionType.Deposit,
                    Amount = amount,
                    Timestamp = DateTime.UtcNow
                });

                logger.LogInformation("Deposited {Amount} to wallet {WalletId} (new available {Balance})",
                    amount, wallet.Id, wallet.AvailableBalance);
                updatedWallet = wallet;
            });

            if (!acquired || updatedWallet is null)
            {
                throw new InvalidOperationException($"Could not acquire wallet lock for user {userId}");
            }

            return updatedWallet;
        }

        #region Hosted event handlers for the order processing

        /// <summary>
        /// User registration
        /// </summary>
        /// <param name="evt"></param>
        /// <returns></returns>
        public async Task HandleUserRegisteredAsync(UserRegisteredEvent evt)
        {
            await CreateWalletAsync(evt.UserId, options.StartingBalance);
        }


        /// <summary>
        /// Handles the processing logic when an order has been placed.
        /// It attempts to lock the required funds for the order. If successful, it publishes a FundsLockedEvent.
        /// </summary>
        /// <param name="evt">The event data containing information about the placed order. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task HandleOrderPlacedAsync(OrderPlacedEvent evt)
        {
            //We perform this under a distributed lock to ensure that concurrent orders for the same user don't update the wallet at the same time and cause issues
            var acquired = await walletLock.ExecuteAsync(evt.UserId, async () =>
            {
                // Idempotency check
                if (await repo.HasTransactionAsync(evt.OrderId, WalletTransactionType.LockBalance))
                {
                    logger.LogDebug("Order {OrderId} already processed for lock - skipping", evt.OrderId);
                    return;
                }

                var wallet = await repo.GetByUserAsync(evt.UserId);
                if (wallet == null)
                {
                    await PublishRejected(evt.OrderId, evt.UserId, "No wallet for user");
                    return;
                }

                //I'm only implementing buy for this demo platform.
                var lockAmount = evt.Side == PositionSide.Buy
                    ? evt.Quantity * evt.RequestedPrice
                    : 0m; // sell

                if (lockAmount > 0 && !wallet.TryLock(lockAmount))
                {
                    await PublishRejected(evt.OrderId, evt.UserId,
                        $"Insufficient funds: amount {lockAmount} {wallet.Currency}, available {wallet.AvailableBalance}");
                    return;
                }

                await repo.UpdateAsync(wallet);
                await repo.RecordTransactionAsync(new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    OrderId = evt.OrderId,
                    Type = WalletTransactionType.LockBalance,
                    Amount = lockAmount,
                    Timestamp = DateTime.UtcNow
                });

                logger.LogInformation("Locked {Amount} for order {OrderId} (user {UserId})",
                    lockAmount, evt.OrderId, evt.UserId);

                await bus.PublishAsync(new FundsLockedEvent
                {
                    OrderId = evt.OrderId,
                    UserId = evt.UserId,
                    LockedAmount = lockAmount,
                    InstrumentId = evt.InstrumentId,
                    Side = evt.Side,
                    Quantity = evt.Quantity,
                    RequestedPrice = evt.RequestedPrice,
                    Timestamp = DateTime.UtcNow
                }, Topics.FundsLocked);
            });

            if (!acquired)
            {
                await PublishRejected(evt.OrderId, evt.UserId, "Wallet is busy, please retry");
            }
        }

        public async Task HandleOrderFilledAsync(OrderFilledEvent evt)
        {
            var acquired = await walletLock.ExecuteAsync(evt.UserId, async () =>
            {
                if (await repo.HasTransactionAsync(evt.OrderId, WalletTransactionType.Debit))
                    return;

                var wallet = await repo.GetByUserAsync(evt.UserId);
                if (wallet == null)
                {
                    logger.LogError("OrderFilled for {OrderId}: no wallet for user {UserId}", evt.OrderId, evt.UserId);
                    return;
                }

                wallet.ConfirmDebit(evt.LockedAmount, evt.ExecutedAmount);
                await repo.UpdateAsync(wallet);
                await repo.RecordTransactionAsync(new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    OrderId = evt.OrderId,
                    Type = WalletTransactionType.Debit,
                    Amount = evt.ExecutedAmount,
                    Note = evt.LockedAmount > evt.ExecutedAmount
                        ? $"Refund of {evt.LockedAmount - evt.ExecutedAmount} for unused lock"
                        : null,
                    Timestamp = DateTime.UtcNow
                });

                logger.LogInformation("Settled fill for order {OrderId}: locked={Locked}, debited={Debited}",
                    evt.OrderId, evt.LockedAmount, evt.ExecutedAmount);
            });

            if (!acquired)
            {
                logger.LogWarning("Could not process fill for order {OrderId}: wallet lock not acquired", evt.OrderId);
            }
        }

        public async Task HandleOrderFillFailedAsync(OrderFillFailedEvent evt)
        {
            var acquired = await walletLock.ExecuteAsync(evt.UserId, async () =>
            {
                if (await repo.HasTransactionAsync(evt.OrderId, WalletTransactionType.UnlockBalance))
                    return;

                var wallet = await repo.GetByUserAsync(evt.UserId);
                if (wallet == null) return;

                wallet.Unlock(evt.LockedAmount);
                await repo.UpdateAsync(wallet);
                await repo.RecordTransactionAsync(new WalletTransaction
                {
                    Id = Guid.NewGuid(),
                    WalletId = wallet.Id,
                    OrderId = evt.OrderId,
                    Type = WalletTransactionType.UnlockBalance,
                    Amount = evt.LockedAmount,
                    Note = evt.Reason,
                    Timestamp = DateTime.UtcNow
                });

                logger.LogInformation(
                    "Reverted: unlocked {Amount} for failed order {OrderId} (reason: {Reason})",
                    evt.LockedAmount, evt.OrderId, evt.Reason);
            });

            if (!acquired)
            {
                logger.LogWarning("Could not process revert for order {OrderId}: wallet lock not acquired", evt.OrderId);
            }
        }

        #endregion

        private Task PublishRejected(Guid orderId, Guid userId, string reason)
        {
            logger.LogWarning("Rejecting order {OrderId} for user {UserId}: {Reason}", orderId, userId, reason);
            return bus.PublishAsync(new OrderRejectedEvent
            {
                OrderId = orderId,
                UserId = userId,
                Reason = reason,
                Timestamp = DateTime.UtcNow
            }, Topics.OrderRejected);
        }
    }
}
