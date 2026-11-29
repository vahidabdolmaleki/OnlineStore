using Shop.Application.DTOs.Warehouses;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Domain.Interfaces;

namespace Shop.Application.Services;

public class WarehouseService(IUnitOfWork unitOfWork)
    : IWarehouseService
{
    public async Task<IReadOnlyList<WarehouseDto>> GetAllAsync()
    {
        var warehouses = await unitOfWork.Repository<Warehouse>()
            .GetAsync(x => x.IsActive);

        return warehouses
            .OrderBy(x => x.Id)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<WarehouseDto?> GetByIdAsync(int id)
    {
        if (id <= 0)
            return null;

        var warehouse = await unitOfWork.Repository<Warehouse>()
            .GetByIdAsync(id);

        if (warehouse is null || !warehouse.IsActive)
            return null;

        return MapToDto(warehouse);
    }

    public async Task<(bool Success, string Message, WarehouseDto? Data)>
        CreateAsync(CreateWarehouseDto dto)
    {
        var validationMessage = Validate(
            dto.Title,
            dto.Code,
            dto.Description,
            dto.AddressId);

        if (validationMessage is not null)
            return (false, validationMessage, null);

        var title = dto.Title.Trim();
        var code = dto.Code.Trim().ToUpperInvariant();

        var duplicates = await unitOfWork.Repository<Warehouse>()
            .GetAsync(x =>
                x.IsActive &&
                x.Code.Trim().ToUpper() == code);

        if (duplicates.Count > 0)
        {
            return (
                false,
                "انبار فعالی با این کد قبلاً ثبت شده است.",
                null);
        }

        if (!await AddressExistsAsync(dto.AddressId))
        {
            return (
                false,
                "آدرس انتخاب‌شده یافت نشد یا غیرفعال است.",
                null);
        }

        var warehouse = new Warehouse
        {
            Title = title,
            Code = code,
            Description = NormalizeDescription(dto.Description),
            AddressId = dto.AddressId,
            IsActive = true
        };

        await unitOfWork.Repository<Warehouse>().AddAsync(warehouse);
        await unitOfWork.CompleteAsync();

        return (
            true,
            "انبار با موفقیت ثبت شد.",
            MapToDto(warehouse));
    }

    public async Task<(bool Success, string Message)> UpdateAsync(
        int id,
        UpdateWarehouseDto dto)
    {
        if (id <= 0)
            return (false, "شناسه انبار نامعتبر است.");

        var validationMessage = Validate(
            dto.Title,
            dto.Code,
            dto.Description,
            dto.AddressId);

        if (validationMessage is not null)
            return (false, validationMessage);

        // GetByIdAsync در ریپازیتوری پروژه Tracking دارد.
        var warehouse = await unitOfWork.Repository<Warehouse>()
            .GetByIdAsync(id);

        if (warehouse is null || !warehouse.IsActive)
            return (false, "انبار یافت نشد.");

        var title = dto.Title.Trim();
        var code = dto.Code.Trim().ToUpperInvariant();

        var duplicates = await unitOfWork.Repository<Warehouse>()
            .GetAsync(x =>
                x.IsActive &&
                x.Id != id &&
                x.Code.Trim().ToUpper() == code);

        if (duplicates.Count > 0)
            return (false, "انبار فعال دیگری با این کد وجود دارد.");

        if (!await AddressExistsAsync(dto.AddressId))
        {
            return (
                false,
                "آدرس انتخاب‌شده یافت نشد یا غیرفعال است.");
        }

        warehouse.Title = title;
        warehouse.Code = code;
        warehouse.Description = NormalizeDescription(dto.Description);
        warehouse.AddressId = dto.AddressId;
        warehouse.EditDateUtc = DateTime.UtcNow;

        // موجودیت Tracking است و نیازی به Update نیست.
        await unitOfWork.CompleteAsync();

        return (true, "اطلاعات انبار با موفقیت ویرایش شد.");
    }

    private async Task<bool> AddressExistsAsync(int? addressId)
    {
        if (!addressId.HasValue)
            return true;

        var address = await unitOfWork.Repository<Address>()
            .GetByIdAsync(addressId.Value);

        return address is not null && address.IsActive;
    }

    private static string? Validate(
        string? title,
        string? code,
        string? description,
        int? addressId)
    {
        if (string.IsNullOrWhiteSpace(title))
            return "عنوان انبار الزامی است.";

        if (title.Length > 200)
            return "عنوان انبار حداکثر ۲۰۰ کاراکتر است.";

        if (string.IsNullOrWhiteSpace(code))
            return "کد انبار الزامی است.";

        if (code.Length > 50)
            return "کد انبار حداکثر ۵۰ کاراکتر است.";

        if (description is { Length: > 1000 })
            return "توضیحات حداکثر ۱۰۰۰ کاراکتر است.";

        if (addressId.HasValue && addressId.Value <= 0)
            return "شناسه آدرس نامعتبر است.";

        return null;
    }

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();
    }

    private static WarehouseDto MapToDto(Warehouse warehouse)
    {
        return new WarehouseDto
        {
            Id = warehouse.Id,
            Title = warehouse.Title,
            Code = warehouse.Code,
            Description = warehouse.Description,
            AddressId = warehouse.AddressId,
            CreateDateUtc = warehouse.CreateDateUtc,
            EditDateUtc = warehouse.EditDateUtc
        };
    }
}
