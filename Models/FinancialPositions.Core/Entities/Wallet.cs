namespace FinancialPositions.Wallet.Core.Entities
{
    /// <summary>
    /// Represents a single currency wallet for a user. The available balance is the amount freely usable
    /// The locked balance is held by in-flight orders. Going in negative is not allowed. 
    /// </summary>
    public class Wallet
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Currency { get; set; } = "USD";
        public decimal AvailableBalance { get; set; }
        public decimal LockedBalance { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public decimal TotalBalance 
        {
            get { return AvailableBalance + LockedBalance;  }
        }

        /// <summary>
        /// Increment wallet balance by a given amount.
        /// </summary>
        /// <param name="amount"></param>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public void Deposit(decimal amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount));


            AvailableBalance += amount;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Deduct amount and lock it for an in-flight order. Returns false if the amount is invalid or insufficient funds.
        /// </summary>
        /// <param name="amount"></param>
        /// <returns></returns>
        public bool TryLock(decimal amount)
        {
            if (amount <= 0)
                return false;

            if (AvailableBalance < amount)
                return false;

            AvailableBalance -= amount;
            LockedBalance += amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Releases a specified amount from the locked balance, making it available for use.
        /// </summary>
        /// <remarks>If the amount is less than or equal to zero, no action is taken. The method updates
        /// the available and locked balances accordingly and records the update time.</remarks>
        /// <param name="amount">The amount to unlock from the locked balance. Must be greater than zero. If the specified amount exceeds the
        /// locked balance, only the available locked balance is unlocked.</param>
        public void Unlock(decimal amount)
        {
            if (amount <= 0)
                return;

            var toUnlock = Math.Min(LockedBalance, amount);
            LockedBalance -= toUnlock;
            AvailableBalance += toUnlock;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Settle a fill. Removes <paramref name="lockedAmount"/> from the locked balance.
        /// If the actual cost is less than locked (e.g., the price moved in our favour),
        /// the difference is returned to the available balance.
        /// </summary>
        public void ConfirmDebit(decimal lockedAmount, decimal actualAmount)
        {
            if (lockedAmount < 0 || actualAmount < 0)
                throw new ArgumentOutOfRangeException();

            var releasedFromLock = Math.Min(LockedBalance, lockedAmount);
            LockedBalance -= releasedFromLock;
            if (releasedFromLock > actualAmount)
            {
                AvailableBalance += releasedFromLock - actualAmount;
            }
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
