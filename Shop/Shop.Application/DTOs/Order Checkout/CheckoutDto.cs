namespace Shop.Application.DTOs.Orders;

public class CheckoutDto
{
    public int AddressId { get; set; }
    public string? Description { get; set; }
    public string? CouponCode { get; set; }
}
