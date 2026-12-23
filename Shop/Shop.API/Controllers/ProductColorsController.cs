using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.ProductColors;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: مسیرهای مستقل خواندن، ایجاد، ویرایش و حذف رنگ‌های محصول؛ مسیرهای ثبت/ویرایش ترکیبی در Products قرار دارند.
// مسیر پایه: /api/ProductColors
[ApiController]
[Route("api/[controller]")]
public class ProductColorsController(IProductColorService colorService) : ControllerBase
{
    /// <summary>فهرست رنگ‌های محصول</summary>
    /// <remarks>رنگ‌های یک محصول را با productId فهرست می‌کند؛ شناسهٔ نامعتبر ۴۰۰ است.</remarks>
    [HttpGet("product/{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        if (productId < 1)
            return BadRequest(new { message = "شناسه محصول نامعتبر است." });

        var colors = await colorService.GetByProductIdAsync(productId);
        return Ok(colors);
    }

    /// <summary>جزئیات رنگ محصول</summary>
    /// <remarks>یک رکورد رنگ را با شناسهٔ خودش می‌خواند؛ شناسهٔ نامعتبر ۴۰۰ و نبود رکورد ۴۰۴ است.</remarks>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (id < 1)
            return BadRequest(new { message = "شناسه نامعتبر است." });

        var color = await colorService.GetByIdAsync(id);
        if (color is null)
            return NotFound(new { message = "رنگ محصول یافت نشد." });

        return Ok(color);
    }

    /// <summary>ثبت رنگ محصول</summary>
    /// <remarks>رنگ محصول را با DTO ثبت می‌کند؛ موفقیت ۲۰۱ با دادهٔ ایجادشده و رد سرویس ۴۰۰ است.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductColorDto dto)
    {
        var result = await colorService.CreateAsync(dto);
        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return StatusCode(StatusCodes.Status201Created, result.Data);
    }

    /// <summary>ویرایش رنگ محصول</summary>
    /// <remarks>رنگ ثبت‌شده را با شناسهٔ مسیر و بدنه ویرایش می‌کند؛ در موفقیت پیام سرویس را می‌دهد.</remarks>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductColorDto dto)
    {
        var result = await colorService.UpdateAsync(id, dto);
        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(new { message = result.Message });
    }

    /// <summary>حذف رنگ محصول</summary>
    /// <remarks>رکورد رنگ را با شناسه حذف می‌کند؛ پاسخ رد عملیات از سرویس با ۴۰۰ برگردانده می‌شود.</remarks>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await colorService.DeleteAsync(id);
        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(new { message = result.Message });
    }
}
