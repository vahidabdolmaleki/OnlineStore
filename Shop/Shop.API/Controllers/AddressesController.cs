using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Addresses;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: مدیریت نشانی‌های یک فرد؛ همهٔ مسیرها زیر شناسهٔ همان فرد هستند.
// مسیر پایه: /api/persons/{personId:int}/addresses
[ApiController]
[Route("api/persons/{personId:int}/addresses")]
public sealed class AddressesController : ControllerBase
{
    private readonly IAddressService _addresses;

    public AddressesController(IAddressService addresses)
    {
        _addresses = addresses;
    }

    /// <summary>فهرست نشانی‌های فرد</summary>
    /// <remarks>فهرست نشانی‌های فرد را با شناسهٔ شخص برمی‌گرداند.</remarks>
    [HttpGet]
    public Task<IActionResult> GetAll(int personId) =>
        Run(async () => Ok(await _addresses.GetAllAsync(personId)));

    /// <summary>جزئیات نشانی</summary>
    /// <remarks>یک نشانی را با شناسهٔ فرد و شناسهٔ نشانی می‌خواند؛ نبودن رکورد به ۴۰۴ تبدیل می‌شود.</remarks>
    [HttpGet("{addressId:int}")]
    public Task<IActionResult> GetById(int personId, int addressId) =>
        Run(async () =>
            Ok(await _addresses.GetByIdAsync(personId, addressId)));

    /// <summary>ثبت نشانی جدید</summary>
    /// <remarks>نشانی جدید را از بدنه می‌گیرد و برای فرد ثبت می‌کند؛ پاسخ ۲۰۱ به مسیر خواندن نشانی اشاره دارد.</remarks>
    [HttpPost]
    public Task<IActionResult> Create(
        int personId, [FromBody] SaveAddressDto dto) =>
        Run(async () =>
        {
            var address = await _addresses.CreateAsync(personId, dto);

            return CreatedAtAction(
                nameof(GetById),
                new { personId, addressId = address.Id },
                address);
        });

    /// <summary>ویرایش نشانی</summary>
    /// <remarks>نشانی مشخص‌شده در مسیر را با اطلاعات بدنه به‌روزرسانی می‌کند.</remarks>
    [HttpPut("{addressId:int}")]
    public Task<IActionResult> Update(
        int personId, int addressId, [FromBody] SaveAddressDto dto) =>
        Run(async () =>
            Ok(await _addresses.UpdateAsync(personId, addressId, dto)));

    /// <summary>انتخاب نشانی پیش‌فرض</summary>
    /// <remarks>نشانی مشخص‌شده را به عنوان نشانی پیش‌فرض همان فرد انتخاب می‌کند.</remarks>
    [HttpPut("{addressId:int}/default")]
    public Task<IActionResult> SetDefault(int personId, int addressId) =>
        Run(async () =>
            Ok(await _addresses.SetDefaultAsync(personId, addressId)));

    /// <summary>حذف نشانی</summary>
    /// <remarks>نشانی مشخص‌شده را حذف می‌کند؛ پاسخ موفق ۲۰۴ و بدون بدنه است.</remarks>
    [HttpDelete("{addressId:int}")]
    public Task<IActionResult> Delete(int personId, int addressId) =>
        Run(async () =>
        {
            await _addresses.DeleteAsync(personId, addressId);
            return NoContent();
        });

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
