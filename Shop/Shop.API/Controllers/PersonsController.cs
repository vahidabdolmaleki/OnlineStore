using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Person;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: خواندن و تغییر پروندهٔ افراد؛ مدیریت آدرس‌ها در کنترلر Addresses انجام می‌شود.
// مسیر پایه: /api/Persons
[ApiController]
[Route("api/[controller]")]
public class PersonsController(IPersonService service) : ControllerBase
{
    /// <summary>فهرست افراد</summary>
    /// <remarks>فهرست افراد را از سرویس می‌خواند و در بدنهٔ پاسخ برمی‌گرداند.</remarks>
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await service.GetAllAsync());

    /// <summary>دریافت مشخصات فرد</summary>
    /// <remarks>پروندهٔ یک فرد را با شناسهٔ مسیر می‌خواند؛ نبود فرد ۴۰۴ است.</remarks>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var person = await service.GetByIdAsync(id);
        return person is null ? NotFound() : Ok(person);
    }

    /// <summary>ثبت فرد</summary>
    /// <remarks>فرد را با دادهٔ بدنه ایجاد می‌کند و رکورد خروجی سرویس را می‌دهد؛ خطای ثبت به ۴۰۰ تبدیل می‌شود.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePersonDto dto)
    {
        try { return Ok(await service.CreateAsync(dto)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>ویرایش اطلاعات فرد</summary>
    /// <remarks>اطلاعات فرد را با شناسهٔ مسیر و دادهٔ بدنه ویرایش می‌کند؛ اگر سرویس رکوردی برنگرداند، ۴۰۴ است.</remarks>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePersonDto dto)
    {
        var person = await service.UpdateAsync(id, dto);
        return person is null ? NotFound() : Ok(person);
    }
    /// <summary>
    /// حذف نرم کاربر (IsActive = false)
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await service.DeleteAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }
}
