namespace FinancialPositions.Wallet.Services
{
    public class WalletOptions
    {
        public const string SectionName = "Wallet";

        /// <summary>
        /// Demo balance auto-deposited when a user is registered. Set to 0 to disable.
        /// </summary>
        public decimal StartingBalance { get; set; } = 100_000m;

        public string Currency { get; set; } = "USD";
    }
}
