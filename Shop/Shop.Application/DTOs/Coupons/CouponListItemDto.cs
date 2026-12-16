using Shop.Domain.Enums;

namespace Shop.Application.DTOs.Coupons;

public sealed record CouponListItemDto(
    int Id,
    string Code,
    string? Title,
    CouponType Type,
    decimal Value,
    int UsageCount,
    int? UsageLimit,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    bool IsPublic,
    bool IsActive);
