namespace Shop.Application.DTOs.Coupons;

public sealed class UpdateCouponDto
{
    public string? Title { get; set; }
    public DateTimeOffset StartDateUtc { get; set; }
    public DateTimeOffset EndDateUtc { get; set; }
    public int? UsageLimit { get; set; }
    public int? UsageLimitPerPerson { get; set; }
}
