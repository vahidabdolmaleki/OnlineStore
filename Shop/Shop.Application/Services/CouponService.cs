using Shop.Application.DTOs.Coupons;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Domain.Enums;
using Shop.Domain.Interfaces;
using System.Data;

namespace Shop.Application.Services;

public sealed class CouponService(IUnitOfWork uow) : ICouponService
{
    public async Task<int> CreateAsync(CreateCouponDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var code = (dto.Code ?? string.Empty).Trim().ToUpperInvariant();

        if (code.Length is < 1 or > 64 ||
            code.Any(c => c is not (>= 'A' and <= 'Z'
                or >= '0' and <= '9' or '-' or '_')))
        {
            throw new ArgumentException(
                "کد تخفیف باید ۱ تا ۶۴ کاراکتر و شامل حروف انگلیسی، اعداد، خط تیره یا زیرخط باشد.");
        }

        if (dto.Type is not (CouponType.Percentage or CouponType.FixedAmount))
            throw new ArgumentException("نوع تخفیف نامعتبر است.");

        if (dto.Value <= 0 ||
            (dto.Type == CouponType.Percentage && dto.Value > 100))
        {
            throw new ArgumentException("مقدار تخفیف نامعتبر است.");
        }

        if (dto.MaxDiscountAmount is <= 0 || dto.MinOrderAmount is < 0)
            throw new ArgumentException("سقف تخفیف یا حداقل مبلغ سفارش نامعتبر است.");

        if (!FitsDecimalColumn(dto.Value) ||
            !FitsDecimalColumn(dto.MaxDiscountAmount) ||
            !FitsDecimalColumn(dto.MinOrderAmount))
        {
            throw new ArgumentException(
                "مبالغ و مقدار تخفیف باید در محدودهٔ مجاز و با حداکثر دو رقم اعشار باشند.");
        }

        if (dto.UsageLimit is <= 0 || dto.UsageLimitPerPerson is <= 0)
            throw new ArgumentException("سقف استفاده باید بزرگ‌تر از صفر باشد.");

        if (dto.UsageLimit is int totalLimit &&
            dto.UsageLimitPerPerson is int personLimit &&
            personLimit > totalLimit)
        {
            throw new ArgumentException(
                "سقف استفادهٔ هر مشتری نمی‌تواند بیشتر از سقف کل باشد.");
        }

        var now = DateTimeOffset.UtcNow;

        if (dto.StartDateUtc == default ||
            dto.EndDateUtc <= dto.StartDateUtc ||
            dto.EndDateUtc <= now)
        {
            throw new ArgumentException("بازهٔ اعتبار کوپن نامعتبر است.");
        }

        var coupon = new Coupon
        {
            Code = code,
            Title = string.IsNullOrWhiteSpace(dto.Title) ? null : dto.Title.Trim(),
            Type = dto.Type,
            Value = dto.Value,
            MaxDiscountAmount = dto.MaxDiscountAmount,
            MinOrderAmount = dto.MinOrderAmount,
            UsageLimit = dto.UsageLimit,
            UsageLimitPerPerson = dto.UsageLimitPerPerson,
            UsageCount = 0,
            StartDateUtc = dto.StartDateUtc.UtcDateTime,
            EndDateUtc = dto.EndDateUtc.UtcDateTime,
            IsPublic = dto.IsPublic,
            IsActive = true,
            CreateDateUtc = now.UtcDateTime
        };

        await uow.Repository<Coupon>().AddAsync(coupon);
        await uow.CompleteAsync();

        return coupon.Id;
    }

    private static bool FitsDecimalColumn(decimal? value)
        => value is not decimal n ||
           (n <= 9_999_999_999_999_999.99m && n == decimal.Round(n, 2));

    public Task<(IReadOnlyList<Coupon> Items, int TotalCount)> GetPagedAsync(
    bool? isActive,
    int offset,
    int pageSize,
    CancellationToken cancellationToken = default)
    {
        if (offset < 0)
            throw new ArgumentOutOfRangeException(
                nameof(offset), "تعداد رکوردهای قابل رد شدن نمی‌تواند منفی باشد.");

        if (pageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(
                nameof(pageSize), "اندازه صفحه باید بین ۱ تا ۱۰۰ باشد.");

        return uow.Repository<Coupon>().GetPageIncludingInactiveAsync(
            c => !isActive.HasValue || c.IsActive == isActive.Value,
            offset,
            pageSize,
            cancellationToken);
    }

    public async Task<bool> DeactivateAsync(int couponId)
    {
        var coupon = await uow.Repository<Coupon>()
            .GetFirstOrDefaultIncludingInactiveAsync(c => c.Id == couponId);

        if (coupon is null)
            return false;

        if (!coupon.IsActive)
            return true;

        coupon.IsActive = false;
        coupon.EditDateUtc = DateTime.UtcNow;

        await uow.CompleteAsync();
        return true;
    }

    public async Task<bool> UpdateAsync(int couponId,UpdateCouponDto dto,CancellationToken cancellationToken = default)
    {
        if (couponId <= 0)
            throw new ArgumentException("شناسه کوپن نامعتبر است.");

        ArgumentNullException.ThrowIfNull(dto);

        if (dto.StartDateUtc == default || dto.EndDateUtc <= dto.StartDateUtc)
            throw new ArgumentException("تاریخ پایان باید بعد از تاریخ شروع باشد.");

        if (dto.UsageLimit is <= 0 || dto.UsageLimitPerPerson is <= 0)
            throw new ArgumentException("سقف استفاده باید بزرگ‌تر از صفر باشد.");

        if (dto.UsageLimit is int totalLimit &&
            dto.UsageLimitPerPerson is int personLimit &&
            personLimit > totalLimit)
        {
            throw new ArgumentException(
                "سقف استفادهٔ هر مشتری نمی‌تواند بیشتر از سقف کل باشد.");
        }

        var found = false;

        await uow.ExecuteInTransactionAsync(
            async token =>
            {
                token.ThrowIfCancellationRequested();

                var coupon = await uow.Repository<Coupon>()
                    .GetFirstOrDefaultIncludingInactiveAsync(c => c.Id == couponId);

                found = coupon is not null;

                if (coupon is null)
                    return;

                if (dto.UsageLimit is int newLimit && newLimit < coupon.UsageCount)
                {
                    throw new InvalidOperationException(
                        "سقف کل نمی‌تواند کمتر از تعداد استفاده‌های ثبت‌شده باشد.");
                }

                coupon.Title = string.IsNullOrWhiteSpace(dto.Title)
                    ? null
                    : dto.Title.Trim();

                coupon.StartDateUtc = dto.StartDateUtc.UtcDateTime;
                coupon.EndDateUtc = dto.EndDateUtc.UtcDateTime;
                coupon.UsageLimit = dto.UsageLimit;
                coupon.UsageLimitPerPerson = dto.UsageLimitPerPerson;
                coupon.EditDateUtc = DateTime.UtcNow;

                token.ThrowIfCancellationRequested();
                await uow.CompleteAsync();
            },
            isolationLevel: IsolationLevel.Serializable,
            cancellationToken: cancellationToken);

        return found;
    }
    public async Task<bool> ActivateAsync(int couponId)
    {
        var coupon = await uow.Repository<Coupon>()
            .GetFirstOrDefaultIncludingInactiveAsync(c => c.Id == couponId);

        if (coupon is null)
            return false;

        if (coupon.IsActive)
            return true;

        coupon.IsActive = true;
        coupon.EditDateUtc = DateTime.UtcNow;

        await uow.CompleteAsync();
        return true;
    }
    public async Task<Coupon?> GetByIdAsync(int couponId)
    {
        return await uow.Repository<Coupon>().GetFirstOrDefaultIncludingInactiveAsync(c => c.Id == couponId);
    }


}
