namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Fired by the Trades API after a user is successfully registered. 
    /// The Wallet service consumes this to creeate a wallet for the user
    /// </summary>
    public class UserRegisteredEvent
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
