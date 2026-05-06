using FinancialPositions.Wallet.Core.Entities;
using FinancialPositions.Wallet.Core.Enums;
using FinancialPositions.Wallet.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FinancialPositions.Wallet.Repositories.EF
{
    public class WalletRepository : IWalletRepository
    {
        private readonly WalletDbContext context;

        public WalletRepository(WalletDbContext context)
        {
            this.context = context;
        }

        public async Task<Core.Entities.Wallet?> GetByUserAsync(Guid userId)
        {
            return await context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId);
        }

        public async Task<Core.Entities.Wallet> CreateAsync(Core.Entities.Wallet wallet)
        {
            context.Wallets.Add(wallet);
            await context.SaveChangesAsync();
            return wallet;
        }

        public async Task UpdateAsync(Core.Entities.Wallet wallet)
        {
            context.Wallets.Update(wallet);
            await context.SaveChangesAsync();
        }

        public async Task RecordTransactionAsync(WalletTransaction tx)
        {
            context.Transactions.Add(tx);
            await context.SaveChangesAsync();
        }

        public async Task<IEnumerable<WalletTransaction>> GetTransactionsAsync(Guid walletId)
        {
            return await context.Transactions
                .Where(t => t.WalletId == walletId)
                .OrderByDescending(t => t.Timestamp)
                .ToListAsync();
        }

        public async Task<bool> HasTransactionAsync(Guid orderId, WalletTransactionType type)
        {
            return await context.Transactions.AnyAsync(t => t.OrderId == orderId && t.Type == type);
        }
    }
}
