using Shop.Application.DTOs.Warehouses;

namespace Shop.Application.Interfaces;

public interface IWarehouseStockService
{
    Task<(bool Success, int StatusCode, string Message)> ReceiveAsync(
        int warehouseId,
        ReceiveStockDto dto);
    Task<(bool Success, int StatusCode, string Message)> CorrectReceiptAsync(int warehouseId, int movementId, int quantity, string reason);
    Task<IReadOnlyList<WarehouseStockItemDto>?> GetStockAsync(int warehouseId);
    Task<WarehouseMovementsPageDto?> GetMovementsAsync(
    int warehouseId,
    int page,
    int pageSize);

}
