using FinancialPositions.Core.Events;

namespace FinancialPositions.Wallet.Services.Core
{
    public interface IWalletService
    {
        Task<FinancialPositions.Wallet.Core.Entities.Wallet> CreateWalletAsync(Guid userId, decimal startingBalance);
        Task<FinancialPositions.Wallet.Core.Entities.Wallet?> GetByUserAsync(Guid userId);
        Task<FinancialPositions.Wallet.Core.Entities.Wallet> DepositAsync(Guid userId, decimal amount);

        // Saga handlers


        /// <summary>
        /// Register a new user and create wallet
        /// </summary>
        /// <param name="evt"></param>
        /// <returns></returns>
        Task HandleUserRegisteredAsync(UserRegisteredEvent evt);
        
        /// <summary>
        /// Handles the processing logic when an order has been placed.
        /// </summary>
        /// <param name="evt">The event data containing information about the placed order. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task HandleOrderPlacedAsync(OrderPlacedEvent evt);
        Task HandleOrderFilledAsync(OrderFilledEvent evt);
        Task HandleOrderFillFailedAsync(OrderFillFailedEvent evt);
    }
}
