using FinancialPositions.PositionsServices.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace FinancialPositions.PositionsServices.API.Models
{
    /// <summary>
    /// Place order request
    /// </summary>
    public class PlaceOrderRequest
    {
        [Required] public Guid UserId { get; set; }
        [Required] public string InstrumentId { get; set; } = string.Empty;
        [Range(typeof(decimal), "0.00000001", "1000000000")] public decimal Quantity { get; set; }
        [Range(typeof(decimal), "0.00000001", "1000000000")] public decimal RequestedPrice { get; set; }
        [Required] public PositionSide Side { get; set; }
    }
}
