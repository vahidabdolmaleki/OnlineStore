using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Person.PersonType;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: تعریف و نگهداری نوع افراد؛ حذف نوع فیزیکی نیست و وابستگی فعال می‌تواند مانع آن شود.
// مسیر پایه: /api/PersonTypes
[ApiController]
[Route("api/[controller]")]
public class PersonTypesController : ControllerBase
{
    private readonly IPersonTypeService _service;

    public PersonTypesController(IPersonTypeService service)
    {
        _service = service;
    }

    /// <summary>فهرست انواع افراد</summary>
    /// <remarks>فهرست نوع‌های افراد را از سرویس برمی‌گرداند.</remarks>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    /// <summary>جزئیات نوع فرد</summary>
    /// <remarks>نوع فرد را با شناسهٔ مسیر می‌خواند؛ اگر سرویس آن را پیدا نکند، ۴۰۴ می‌دهد.</remarks>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return result is null
            ? NotFound(new { message = "نوع کاربر یافت نشد." })
            : Ok(result);
    }

    /// <summary>ثبت نوع فرد</summary>
    /// <remarks>نوع فرد را از بدنه ایجاد می‌کند؛ ۲۰۱ همراه با لینک خواندن رکورد، ۴۰۰ برای دادهٔ نامعتبر و ۴۰۹ برای تعارض.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreatePersonTypeDto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>ویرایش نوع فرد</summary>
    /// <remarks>نوع فرد را بر اساس شناسهٔ مسیر و دادهٔ بدنه ویرایش می‌کند؛ نبودن رکورد ۴۰۴ و تعارض ۴۰۹ است.</remarks>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdatePersonTypeDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);

            return result is null
                ? NotFound(new { message = "نوع کاربر یافت نشد." })
                : Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>حذف منطقی نوع فرد</summary>
    /// <remarks>نوع فرد را منطقی حذف می‌کند؛ وجود وابستگی مانع با ۴۰۹ گزارش می‌شود.</remarks>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _service.DeleteAsync(id);

            return deleted
                ? NoContent()
                : NotFound(new { message = "نوع کاربر یافت نشد." });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
