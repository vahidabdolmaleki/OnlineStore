using System.ComponentModel.DataAnnotations;

namespace Shop.Application.DTOs.Warehouses;

public class CreateWarehouseDto
{
    [Required(ErrorMessage = "عنوان انبار الزامی است.")]
    [StringLength(200, ErrorMessage = "عنوان انبار حداکثر ۲۰۰ کاراکتر است.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "کد انبار الزامی است.")]
    [StringLength(50, ErrorMessage = "کد انبار حداکثر ۵۰ کاراکتر است.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "توضیحات حداکثر ۱۰۰۰ کاراکتر است.")]
    public string? Description { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "شناسه آدرس نامعتبر است.")]
    public int? AddressId { get; set; }
}
