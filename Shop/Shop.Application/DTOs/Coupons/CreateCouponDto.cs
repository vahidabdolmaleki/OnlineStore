using Shop.Domain.Enums;

namespace Shop.Application.DTOs.Coupons;

public sealed class CreateCouponDto
{
    public string Code { get; set; } = string.Empty;
    public string? Title { get; set; }
    public CouponType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MaxDiscountAmount { get; set; }
    public decimal? MinOrderAmount { get; set; }
    public int? UsageLimit { get; set; }
    public int? UsageLimitPerPerson { get; set; }
    public DateTimeOffset StartDateUtc { get; set; }
    public DateTimeOffset EndDateUtc { get; set; }
    public bool IsPublic { get; set; }
}
