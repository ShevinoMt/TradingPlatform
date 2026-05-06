using System.ComponentModel.DataAnnotations;

namespace FinancialPositions.PositionsServices.API.Models
{
    /// <summary>
    /// Request to register a new client user that can place trades.
    /// </summary>
    public class RegisterUserRequest
    {
        [Required]
        [StringLength(64, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}
