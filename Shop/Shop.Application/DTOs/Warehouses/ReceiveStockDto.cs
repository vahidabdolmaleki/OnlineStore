using System.ComponentModel.DataAnnotations;

namespace Shop.Application.DTOs.Warehouses;

public sealed class ReceiveStockDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProductVariantId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}
