using FinancialPositions.Wallet.Core.Enums;

namespace FinancialPositions.Wallet.Core.Entities
{
    public class WalletTransaction
    {
        public Guid Id { get; set; }
        public Guid WalletId { get; set; }
        public Guid? OrderId { get; set; }
        public WalletTransactionType Type { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
