using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.DTOs.Inventory;

public sealed class StockAdjustmentRequest
{
    [Range(-1000000, 1000000)]
    public int QuantityDelta { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}