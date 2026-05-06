using System.ComponentModel.DataAnnotations;

namespace FinancialPositions.Wallet.API.Models
{
    public class DepositRequest
    {
        [Range(typeof(decimal), "0.00000001", "100000")]
        public decimal Amount { get; set; }
    }
}
