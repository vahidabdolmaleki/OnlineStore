using Shop.Application.DTOs.Warehouses;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Domain.Enums;
using Shop.Domain.Interfaces;

namespace Shop.Application.Services;

public sealed class WarehouseStockService(IUnitOfWork unitOfWork)
    : IWarehouseStockService
{
    public async Task<(bool Success, int StatusCode, string Message)> ReceiveAsync(
        int warehouseId,
        ReceiveStockDto dto)
    {
        if (warehouseId <= 0 ||
            dto.ProductId <= 0 ||
            dto.ProductVariantId <= 0 ||
            dto.Quantity <= 0 ||
            dto.Description is { Length: > 500 })
        {
            return (false, 400,
                "شناسه‌ها و تعداد باید مثبت باشند و توضیحات حداکثر ۵۰۰ کاراکتر باشد.");
        }

        (bool Success, int StatusCode, string Message) result = default;

        await unitOfWork.ExecuteInTransactionAsync(async _ =>
        {
            result = await ReceiveCoreAsync();
        });

        return result;

        async Task<(bool Success, int StatusCode, string Message)> ReceiveCoreAsync()
        {
            var warehouse = await unitOfWork.Repository<Warehouse>()
                .GetFirstOrDefaultAsync(x => x.Id == warehouseId);

            if (warehouse is null)
                return (false, 404, "انبار یافت نشد یا غیرفعال است.");

            var product = await unitOfWork.Repository<Product>()
                .GetFirstOrDefaultAsync(x => x.Id == dto.ProductId);

            if (product is null)
                return (false, 404, "محصول یافت نشد یا غیرفعال است.");

            var variant = await unitOfWork.Repository<ProductVariant>()
                .GetFirstOrDefaultAsync(x =>
                    x.Id == dto.ProductVariantId &&
                    x.ProductId == dto.ProductId);

            if (variant is null)
                return (false, 404, "تنوع فعال برای این محصول یافت نشد.");

            var inventoryRepository = unitOfWork.Repository<WarehouseInventory>();

            var inventory = await inventoryRepository
                .GetFirstOrDefaultIncludingInactiveAsync(x =>
                    x.WarehouseId == warehouseId &&
                    x.ProductId == dto.ProductId &&
                    x.ProductVariantId == dto.ProductVariantId);

            if (inventory is null)
            {
                await inventoryRepository.AddAsync(new WarehouseInventory
                {
                    WarehouseId = warehouseId,
                    ProductId = dto.ProductId,
                    ProductVariantId = dto.ProductVariantId,
                    Quantity = dto.Quantity,
                    ReservedQuantity = 0,
                    IsActive = true
                });
            }
            else
            {
                if (!inventory.IsActive)
                    return (false, 409, "ردیف موجودی این کالا در انبار غیرفعال است.");

                if (inventory.Quantity > int.MaxValue - dto.Quantity)
                    return (false, 409, "موجودی نهایی از حداکثر مقدار مجاز بیشتر است.");

                inventory.Quantity += dto.Quantity;
            }

            await unitOfWork.Repository<InventoryTransaction>()
                .AddAsync(new InventoryTransaction
                {
                    WarehouseId = warehouseId,
                    ProductId = dto.ProductId,
                    ProductVariantId = dto.ProductVariantId,
                    TransactionType = InventoryTransactionType.Purchase,
                    Quantity = dto.Quantity,
                    Description = string.IsNullOrWhiteSpace(dto.Description)
                        ? null
                        : dto.Description.Trim(),
                    IsActive = true
                });

            await unitOfWork.CompleteAsync();

            return (true, 200, "ورود کالا با موفقیت ثبت شد.");
        }
    }
    public async Task<IReadOnlyList<WarehouseStockItemDto>?> GetStockAsync(
    int warehouseId)
    {
        var warehouse = await unitOfWork.Repository<Warehouse>()
            .GetFirstOrDefaultAsync(x => x.Id == warehouseId);

        if (warehouse is null)
            return null;

        var rows = await unitOfWork.Repository<WarehouseInventory>()
            .GetAsync(x => x.WarehouseId == warehouseId);

        return rows
            .OrderBy(x => x.ProductId)
            .ThenBy(x => x.ProductVariantId)
            .Select(x => new WarehouseStockItemDto(
                x.ProductId,
                x.ProductVariantId,
                x.Quantity,
                x.ReservedQuantity,
                x.AvailableQuantity))
            .ToArray();
    }
    public async Task<WarehouseMovementsPageDto?> GetMovementsAsync(
    int warehouseId,
    int page,
    int pageSize)
    {
        if (page is < 1 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(page));

        if (pageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(pageSize));

        var warehouse = await unitOfWork.Repository<Warehouse>()
            .GetFirstOrDefaultAsync(x => x.Id == warehouseId);

        if (warehouse is null)
            return null;

        var rows = await unitOfWork.Repository<InventoryTransaction>()
            .GetPageAsync(
                x => x.WarehouseId == warehouseId,
                skip: (page - 1) * pageSize,
                take: pageSize + 1);

        var items = rows.Take(pageSize)
            .Select(x => new WarehouseMovementDto(
                x.Id,
                x.ProductId,
                x.ProductVariantId,
                x.TransactionType.ToString(),
                x.Quantity,
                x.ReferenceType,
                x.ReferenceId,
                x.Description))
            .ToArray();

        return new WarehouseMovementsPageDto(
            page, pageSize, rows.Count > pageSize, items);
    }

}
