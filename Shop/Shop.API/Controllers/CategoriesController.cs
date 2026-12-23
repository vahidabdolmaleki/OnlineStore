using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Categories;
using Shop.Application.Interfaces;
using Shop.Application.Services;

namespace Shop.API.Controllers;

// مسئولیت: خواندن و مدیریت دسته‌بندی‌های سلسله‌مراتبی؛ قواعد والد و وابستگی‌ها در سرویس کنترل می‌شوند.
// مسیر پایه: /api/Categories
[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    private readonly ICategoryService _categoryService = categoryService;

    /// <summary>فهرست دسته‌بندی‌ها</summary>
    /// <remarks>فهرست دسته‌بندی‌ها را از سرویس می‌گیرد و برمی‌گرداند.</remarks>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _categoryService.GetAllAsync();
        return Ok(categories);
    }

    /// <summary>جزئیات دسته‌بندی</summary>
    /// <remarks>دسته‌بندی را با شناسهٔ مسیر می‌خواند؛ اگر یافت نشود، پاسخ ۴۰۴ است.</remarks>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category == null)
            return NotFound(new { message = $"دسته‌بندی با شناسه {id} یافت نشد." });

        return Ok(category);
    }

    /// <summary>ایجاد دسته‌بندی</summary>
    /// <remarks>دسته‌بندی را از بدنه می‌سازد؛ موفقیت ۲۰۱ همراه با شناسه و نقض قواعد دسته‌بندی ۴۰۹ است.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        int id;
        try { id = await _categoryService.CreateAsync(dto); }
        catch (CategoryRuleException ex) { return Conflict(new { message = ex.Message }); }
        return CreatedAtAction(nameof(GetById), new { id }, new { id, message = "دسته‌بندی با موفقیت ایجاد شد." });
    }

    /// <summary>ویرایش دسته‌بندی</summary>
    /// <remarks>دسته‌بندی را ویرایش می‌کند؛ شناسهٔ مسیر باید با بدنه یکی باشد و قواعد سلسله‌مراتب رعایت شوند.</remarks>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryDto dto)
    {
        if (id != dto.Id)
            return BadRequest(new { message = "عدم تطابق شناسه دسته‌بندی." });

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        bool result;
        try { result = await _categoryService.UpdateAsync(dto); }
        catch (CategoryRuleException ex) { return Conflict(new { message = ex.Message }); }
        if (!result)
            return NotFound(new { message = $"دسته‌بندی با شناسه {id} یافت نشد یا ویرایش ناموفق بود." });

        return Ok(new { message = "دسته‌بندی با موفقیت ویرایش شد." });
    }

    /// <summary>حذف منطقی دسته‌بندی</summary>
    /// <remarks>دسته‌بندی را منطقی غیرفعال می‌کند؛ وابستگی‌های مانع حذف با پاسخ ۴۰۹ گزارش می‌شوند.</remarks>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool result;
        try { result = await _categoryService.DeleteAsync(id); }
        catch (CategoryRuleException ex) { return Conflict(new { message = ex.Message }); }
        if (!result)
            return NotFound(new { message = $"دسته‌بندی با شناسه {id} یافت نشد یا حذف ناموفق بود." });

        return Ok(new { message = "دسته‌بندی با موفقیت غیرفعال (حذف منطقی) شد." });
    }
}
