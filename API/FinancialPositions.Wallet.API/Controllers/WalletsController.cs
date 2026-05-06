using FinancialPositions.Wallet.API.Models;
using FinancialPositions.Wallet.Core.Repositories;
using FinancialPositions.Wallet.Services.Core;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPositions.Wallet.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WalletsController : ControllerBase
    {
        private readonly IWalletService walletService;
        private readonly IWalletRepository repo;
        private readonly ILogger<WalletsController> logger;

        public WalletsController(IWalletService walletService, IWalletRepository repo, ILogger<WalletsController> logger)
        {
            this.walletService = walletService;
            this.repo = repo;
            this.logger = logger;
        }

        /// <summary>
        /// Get the wallet for a user 
        /// </summary>
        [HttpGet("{userId}")]
        public async Task<IActionResult> Get(Guid userId)
        {
            var wallet = await walletService.GetByUserAsync(userId);
            if (wallet == null) 
                return NotFound();


            return Ok(new
            {
                wallet.Id,
                wallet.UserId,
                wallet.Currency,
                wallet.AvailableBalance,
                wallet.LockedBalance,
                wallet.TotalBalance,
                wallet.UpdatedAt
            });
        }

        /// <summary>
        /// Get all transactions for a user's wallet. 
        /// </summary>
        [HttpGet("{userId}/transactions")]
        public async Task<IActionResult> GetTransactions(Guid userId)
        {
            var wallet = await walletService.GetByUserAsync(userId);
            if (wallet == null) return NotFound();
            var transactions = await repo.GetTransactionsAsync(wallet.Id);
            return Ok(transactions);
        }

        /// <summary>
        /// Deposit funds 
        /// </summary>
        [HttpPost("{userId}/deposit")]
        public async Task<IActionResult> Deposit(Guid userId, [FromBody] DepositRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var wallet = await walletService.DepositAsync(userId, request.Amount);
            return Ok(new { wallet.AvailableBalance, wallet.LockedBalance, wallet.TotalBalance });
        }
    }
}
