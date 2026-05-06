namespace FinancialPositions.PositionsServices.Core.Enums
{
    public enum OrderStatus
    {
        Pending = 1,    // submitted, awaiting wallet
        Locked = 2,     // funds reserved, awaiting fill
        Rejected = 3,   // wallet refused (insufficient funds, no wallet)
        Filled = 4,     // matching engine filled the order
        FillFailed = 5  // matching engine could not fill
    }
}
