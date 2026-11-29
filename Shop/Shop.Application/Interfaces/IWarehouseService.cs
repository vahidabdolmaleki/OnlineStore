using Shop.Application.DTOs.Warehouses;

namespace Shop.Application.Interfaces;

public interface IWarehouseService
{
    Task<IReadOnlyList<WarehouseDto>> GetAllAsync();

    Task<WarehouseDto?> GetByIdAsync(int id);

    Task<(bool Success, string Message, WarehouseDto? Data)> CreateAsync(
        CreateWarehouseDto dto);

    Task<(bool Success, string Message)> UpdateAsync(
        int id,
        UpdateWarehouseDto dto);
}
