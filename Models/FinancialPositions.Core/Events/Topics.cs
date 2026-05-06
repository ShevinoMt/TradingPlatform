namespace FinancialPositions.Core.Events
{
    /// <summary>
    /// Message bus topics
    /// </summary>
    public static class Topics
    {
        // Orders
        public const string OrderPlaced = "order-placed";
        public const string FundsLocked = "funds-locked";
        public const string OrderRejected = "order-rejected";
        public const string OrderFilled = "order-filled";
        public const string OrderFillFailed = "order-fill-failed";

        // User 
        public const string UserRegistered = "user-registered";

        // Positions 
        public const string PositionClosed = "position-closed";
        public const string PositionValues = "position-values";
        public const string PriceUpdated = "price-updated";
        public const string RateChanges = "rate-changes";
    }
}
