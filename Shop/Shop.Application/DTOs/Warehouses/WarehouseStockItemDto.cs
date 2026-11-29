namespace Shop.Application.DTOs.Warehouses;

public sealed record WarehouseStockItemDto(
    int ProductId,
    int ProductVariantId,
    int Quantity,
    int ReservedQuantity,
    int AvailableQuantity);
