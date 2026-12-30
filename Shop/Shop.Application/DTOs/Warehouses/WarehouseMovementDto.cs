namespace Shop.Application.DTOs.Warehouses;

public sealed record WarehouseMovementDto(
    int Id,
    int ProductId,
    int ProductVariantId,
    string TransactionType,
    int Quantity,
    string? ReferenceType,
    int? ReferenceId,
    string? Description,
    long? EffectiveQuantity = null);

public sealed record WarehouseMovementsPageDto(
    int Page,
    int PageSize,
    bool HasNextPage,
    IReadOnlyList<WarehouseMovementDto> Items);
