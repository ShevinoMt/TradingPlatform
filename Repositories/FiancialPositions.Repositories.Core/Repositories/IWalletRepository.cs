using FinancialPositions.Wallet.Core.Entities;
using FinancialPositions.Wallet.Core.Enums;

namespace FinancialPositions.Wallet.Core.Repositories
{
    public interface IWalletRepository
    {
        Task<Entities.Wallet?> GetByUserAsync(Guid userId);
        Task<Entities.Wallet> CreateAsync(Entities.Wallet wallet);
        Task UpdateAsync(Entities.Wallet wallet);

        Task RecordTransactionAsync(WalletTransaction tx);
        Task<IEnumerable<WalletTransaction>> GetTransactionsAsync(Guid walletId);

        /// <summary>
        /// True when a transaction of the given type already exists for the given order.        
        /// </summary>
        Task<bool> HasTransactionAsync(Guid orderId, WalletTransactionType type);
    }
}
