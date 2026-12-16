using Shop.Application.DTOs.Coupons;
using Shop.Domain.Entities;

namespace Shop.Application.Interfaces;

public interface ICouponService
{
    Task<int> CreateAsync(CreateCouponDto dto);
    Task<(IReadOnlyList<Coupon> Items, int TotalCount)> GetPagedAsync(bool? isActive, int offset, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> DeactivateAsync(int couponId);
    Task<bool> UpdateAsync(int couponId, UpdateCouponDto dto, CancellationToken cancellationToken = default);
    Task<bool> ActivateAsync(int couponId);
    Task<Coupon?> GetByIdAsync(int couponId);

}
