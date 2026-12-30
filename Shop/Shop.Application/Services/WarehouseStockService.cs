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
    private const string ReceiptCorrectionReference = "ReceiptCorrection";

    public async Task<(bool Success, int StatusCode, string Message)> CorrectReceiptAsync(
        int warehouseId, int movementId, int quantity, string reason)
    {
        if (warehouseId <= 0 || movementId <= 0 || quantity < 0 || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return (false, 400, "تعداد نامعتبر است یا دلیل اصلاح وارد نشده است (حداکثر ۵۰۰ کاراکتر).");

        (bool Success, int StatusCode, string Message) result = default;
        await unitOfWork.ExecuteInTransactionAsync(async _ => { result = await CorrectAsync(); });
        return result;

        async Task<(bool, int, string)> CorrectAsync()
        {
            var warehouse = await unitOfWork.Repository<Warehouse>().GetFirstOrDefaultAsync(x => x.Id == warehouseId);
            var ledger = unitOfWork.Repository<InventoryTransaction>();
            var original = await ledger.GetFirstOrDefaultAsync(x => x.Id == movementId && x.WarehouseId == warehouseId);
            if (warehouse is null || original is null) return (false, 404, "انبار یا گردش یافت نشد.");
            if (original.TransactionType != InventoryTransactionType.Purchase)
                return (false, 409, "فقط گردش خرید قابل اصلاح است.");

            var corrections = await ledger.GetAsync(x => x.WarehouseId == warehouseId && x.ReferenceId == movementId
                && x.ReferenceType == ReceiptCorrectionReference && x.TransactionType == InventoryTransactionType.Adjustment);
            var delta = (long)quantity - original.Quantity - corrections.Sum(x => (long)x.Quantity);
            if (delta == 0) return (true, 200, "تعداد قبلاً همین مقدار بوده است.");

            var stock = await unitOfWork.Repository<WarehouseInventory>().GetFirstOrDefaultAsync(x => x.WarehouseId == warehouseId
                && x.ProductId == original.ProductId && x.ProductVariantId == original.ProductVariantId);
            if (stock is null) return (false, 409, "ردیف موجودی برای این گردش در دسترس نیست.");
            var next = stock.Quantity + delta;
            if (next < Math.Max(0, stock.ReservedQuantity) || next > int.MaxValue || delta < int.MinValue || delta > int.MaxValue)
                return (false, 409, "اصلاح مجاز نیست؛ موجودی نهایی نباید منفی یا کمتر از تعداد رزروشده باشد یا از سقف مجاز عبور کند.");

            stock.Quantity = (int)next;
            await ledger.AddAsync(new InventoryTransaction
            {
                WarehouseId = warehouseId, ProductId = original.ProductId, ProductVariantId = original.ProductVariantId,
                TransactionType = InventoryTransactionType.Adjustment, Quantity = (int)delta,
                ReferenceType = ReceiptCorrectionReference, ReferenceId = movementId, Description = reason.Trim(), IsActive = true
            });
            await unitOfWork.CompleteAsync();
            return (true, 200, "اصلاح ورود ثبت شد.");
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

        var purchaseIds = rows.Take(pageSize).Where(x => x.TransactionType == InventoryTransactionType.Purchase).Select(x => x.Id).ToArray();
        var corrections = purchaseIds.Length == 0 ? new Dictionary<int, long>() :
            (await unitOfWork.Repository<InventoryTransaction>().GetAsync(x => x.WarehouseId == warehouseId &&
                x.ReferenceType == ReceiptCorrectionReference && x.TransactionType == InventoryTransactionType.Adjustment &&
                x.ReferenceId.HasValue && purchaseIds.Contains(x.ReferenceId.Value)))
            .GroupBy(x => x.ReferenceId!.Value).ToDictionary(g => g.Key, g => g.Sum(x => (long)x.Quantity));

        var items = rows.Take(pageSize)
            .Select(x => new WarehouseMovementDto(
                x.Id,
                x.ProductId,
                x.ProductVariantId,
                x.TransactionType.ToString(),
                x.Quantity,
                x.ReferenceType,
                x.ReferenceId,
                x.Description,
                x.TransactionType == InventoryTransactionType.Purchase ? x.Quantity + corrections.GetValueOrDefault(x.Id) : null))
            .ToArray();

        return new WarehouseMovementsPageDto(
            page, pageSize, rows.Count > pageSize, items);
    }

}
