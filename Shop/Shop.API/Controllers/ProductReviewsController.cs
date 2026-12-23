using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Shop.Application.DTOs.ProductReviews;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: خواندن نظرات منتشرشده و گردش کار بررسی نظرات از ثبت تا تأیید، رد یا بازگشت به صف.
// مسیر پایه: /api/ProductReviews
[ApiController]
[Route("api/[controller]")]
public class ProductReviewsController(
    IProductReviewService reviewService,
    IHostEnvironment environment) : ControllerBase
{
    /// <summary>فهرست نظرات تأییدشدهٔ محصول</summary>
    /// <remarks>نظرهای تأییدشدهٔ محصول را می‌خواند؛ شناسهٔ نامعتبر با ۴۰۰ گزارش می‌شود.</remarks>
    [HttpGet("product/{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        if (productId < 1)
            return BadRequest(new { message = "شناسه محصول نامعتبر است." });

        var reviews =
            await reviewService.GetApprovedByProductIdAsync(productId);

        return Ok(reviews);
    }

    /// <summary>ثبت نظر محصول (محیط توسعه)</summary>
    /// <remarks>نظر را از بدنه ثبت می‌کند و در موفقیت ۲۰۱ می‌دهد؛ خارج از Development این اکشن ۴۰۳ است.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductReviewDto dto)
    {
        if (!environment.IsDevelopment())
            return StatusCode(403, new
            {
                message = "ثبت نظر تا زمان اتصال احراز هویت غیرفعال است."
            });

        var result = await reviewService.CreateAsync(dto);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return StatusCode(StatusCodes.Status201Created, result.Data);
    }

    /// <summary>فهرست نظرات در انتظار بررسی</summary>
    /// <remarks>صف نظرهای در انتظار را برمی‌گرداند؛ خارج از Development پاسخ ۴۰۳ است.</remarks>
    [HttpGet("pending")]
    public async Task<IActionResult> GetPending()
    {
        if (!environment.IsDevelopment())
            return StatusCode(403, new
            {
                message = "مدیریت نظرات تا زمان اتصال دسترسی مدیر غیرفعال است."
            });

        return Ok(await reviewService.GetPendingAsync());
    }

    /// <summary>فهرست نظرات بر اساس وضعیت و محصول</summary>
    /// <remarks>نظرها را بر اساس status و در صورت ارسال productId برای یک محصول می‌خواند؛ وضعیت یا شناسهٔ نامعتبر ۴۰۰ است.</remarks>
    [HttpGet("moderation")]
    public async Task<IActionResult> GetForModeration([FromQuery] Shop.Domain.Enums.ReviewStatus status, [FromQuery] int? productId)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!Enum.IsDefined(status) || productId is <= 0) return BadRequest();
        return Ok(await reviewService.GetForModerationAsync(status, productId));
    }

    /// <summary>تأیید، رد یا بازگرداندن نظر به صف</summary>
    /// <remarks>وضعیت نظر را از DTO تغییر می‌دهد؛ برای تأیید، رد یا بازگرداندن به صف. خارج از Development پاسخ ۴۰۳ است.</remarks>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] UpdateProductReviewStatusDto dto)
    {
        if (!environment.IsDevelopment())
            return StatusCode(403, new
            {
                message = "مدیریت نظرات تا زمان اتصال دسترسی مدیر غیرفعال است."
            });

        var result = await reviewService.UpdateStatusAsync(id, dto.Status);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(new { message = result.Message });
    }
}
