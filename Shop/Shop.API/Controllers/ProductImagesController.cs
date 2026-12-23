using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Images;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: مدیریت تصاویر محصول یا واریانت؛ دریافت فهرست، بارگذاری، تعیین تصویر اصلی و حذف.
// مسیر پایه: /api/ProductImages
[ApiController]
[Route("api/[controller]")]
public class ProductImagesController(
    IProductImageService imageService,
    IWebHostEnvironment env) : ControllerBase
{
    private readonly IProductImageService _imageService = imageService;
    private readonly IWebHostEnvironment _env = env;

    /// <summary>فهرست تصاویر محصول</summary>
    /// <remarks>فهرست تصاویر مرتبط با شناسهٔ محصول را می‌خواند.</remarks>
    [HttpGet("product/{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        var images = await _imageService.GetByProductIdAsync(productId);
        return Ok(images);
    }

    /// <summary>فهرست تصاویر واریانت</summary>
    /// <remarks>فهرست تصاویر مرتبط با شناسهٔ واریانت را می‌خواند.</remarks>
    [HttpGet("variant/{variantId:int}")]
    public async Task<IActionResult> GetByVariantId(int variantId)
    {
        var images = await _imageService.GetByVariantIdAsync(variantId);
        return Ok(images);
    }

    /// <summary>بارگذاری تصویر محصول یا واریانت</summary>
    /// <remarks>فایل و داده‌های تصویر را از فرم می‌گیرد و بارگذاری را به سرویس می‌سپارد؛ اعتبارسنجی ناموفق ۴۰۰ است.</remarks>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] UploadProductImageDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var webRootPath = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

        try
        {
            var result = await _imageService.UploadImageAsync(dto, webRootPath);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>انتخاب تصویر اصلی</summary>
    /// <remarks>تصویر مشخص‌شده را اصلی می‌کند؛ اگر تصویر یافت نشود یا عملیات انجام نشود، ۴۰۴ می‌دهد.</remarks>
    [HttpPatch("{id:int}/set-main")]
    public async Task<IActionResult> SetMain(int id)
    {
        var success = await _imageService.SetMainImageAsync(id);
        if (!success)
            return NotFound(new { message = "تصویر یافت نشد یا عملیات ناموفق بود." });

        return Ok(new { message = "تصویر به عنوان تصویر اصلی تنظیم شد." });
    }

    /// <summary>حذف تصویر</summary>
    /// <remarks>حذف تصویر با شناسه را به سرویس واگذار می‌کند؛ تصویر ناموجود با ۴۰۴ گزارش می‌شود.</remarks>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var webRootPath = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var success = await _imageService.DeleteImageAsync(id, webRootPath);
        if (!success)
            return NotFound(new { message = "تصویر یافت نشد." });

        return Ok(new { message = "تصویر با موفقیت حذف شد." });
    }
}
