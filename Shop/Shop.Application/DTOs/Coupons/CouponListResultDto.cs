namespace Shop.Application.DTOs.Coupons;

public sealed record CouponListResultDto(
    IReadOnlyList<CouponListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
