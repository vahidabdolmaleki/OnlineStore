using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Shop.Application.DTOs.Coupons;
using Shop.Application.Interfaces;
using Shop.Domain.Exceptions;

namespace Shop.API.Controllers;

// مسئولیت: مدیریت کوپن‌های تخفیف در Development؛ خارج از این محیط اکشن‌های این کنترلر ۴۰۴ می‌دهند.
// مسیر پایه: /api/Coupons
[ApiController]
[Route("api/[controller]")]
public sealed class CouponsController(ICouponService couponService, IWebHostEnvironment environment) : ControllerBase
{
    /// <summary>ایجاد کوپن تخفیف</summary>
    /// <remarks>
    /// کد کوپن باید یکتا باشد؛ کد یک کوپن غیرفعال هم قابل ثبت دوباره نیست.
    /// مبالغ ورودی به ریال هستند.
    /// </remarks>
    /// <param name="dto">مشخصات کوپن جدید، شامل کد، نوع، مقدار و شرایط استفاده.</param>
    /// <response code="201">کوپن ثبت شد؛ پاسخ شامل couponId و message است.</response>
    /// <response code="400">بدنه درخواست یا مقادیر کوپن نامعتبر است.</response>
    /// <response code="404">این عملیات خارج از محیط Development در دسترس نیست.</response>
    /// <response code="409">کد کوپن قبلاً ثبت شده است.</response>
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    /// <summary>ثبت کوپن</summary>
    /// <remarks>کوپن را از بدنه می‌سازد؛ موفقیت ۲۰۱، دادهٔ نامعتبر ۴۰۰ و تعارض قواعد ثبت ۴۰۹ است.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCouponDto dto)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        try
        {
            var couponId = await couponService.CreateAsync(dto);

            return StatusCode(201, new
            {
                couponId,
                message = "کوپن با موفقیت ثبت شد."
            });
        }
        catch (DuplicateCouponCodeException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
    /// <summary>دریافت فهرست صفحه‌بندی‌شده کوپن‌ها</summary>
    /// <param name="cancellationToken">توکن لغو درخواست که توسط سرور فراهم می‌شود.</param>
    /// <param name="pageNumber">شماره صفحه از ۱ شروع می‌شود؛ پیش‌فرض ۱ است.</param>
    /// <param name="pageSize">تعداد آیتم در هر صفحه، بین ۱ تا ۱۰۰؛ پیش‌فرض ۲۰ است.</param>
    /// <param name="isActive">
    /// true برای کوپن‌های فعال، false برای غیرفعال‌ها؛ در صورت ارسال‌نکردن، هر دو نمایش داده می‌شوند.
    /// این فیلتر فقط وضعیت فعال‌بودن را بررسی می‌کند، نه اعتبار زمانی یا سهمیه.
    /// </param>
    /// <response code="200">فهرست کوپن‌ها و اطلاعات صفحه‌بندی: items، totalCount، pageNumber و pageSize.</response>
    /// <response code="400">پارامترهای فیلتر یا صفحه‌بندی نامعتبرند.</response>
    /// <response code="404">این عملیات خارج از محیط Development در دسترس نیست.</response>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    /// <summary>فهرست کوپن‌ها</summary>
    /// <remarks>کوپن‌ها را با pageNumber و pageSize صفحه‌بندی و در صورت ارسال isActive بر اساس وضعیت فیلتر می‌کند.</remarks>
    [HttpGet]
    public async Task<IActionResult> GetList(CancellationToken cancellationToken, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] bool? isActive = null)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        if (pageNumber < 1 || pageSize is < 1 or > 100)
        {
            return BadRequest(new
            {
                message = "شماره صفحه باید مثبت و اندازه صفحه بین ۱ تا ۱۰۰ باشد."
            });
        }

        var offset = (pageNumber - 1L) * pageSize;

        if (offset > int.MaxValue)
            return BadRequest(new { message = "شماره صفحه بیش از حد بزرگ است." });

        var (items, totalCount) = await couponService.GetPagedAsync(
            isActive, (int)offset, pageSize, cancellationToken);

        return Ok(new
        {
            items = items.Select(c => new
            {
                c.Id,
                c.Code,
                c.Title,
                c.Type,
                c.Value,
                c.MaxDiscountAmount,
                c.MinOrderAmount,
                c.UsageCount,
                c.UsageLimit,
                c.UsageLimitPerPerson,
                StartDateUtc = DateTime.SpecifyKind(c.StartDateUtc, DateTimeKind.Utc),
                EndDateUtc = DateTime.SpecifyKind(c.EndDateUtc, DateTimeKind.Utc),
                c.IsPublic,
                c.IsActive
            }),
            totalCount,
            pageNumber,
            pageSize
        });
    }
    /// <summary>دریافت جزئیات یک کوپن</summary>
    /// <remarks>کوپن غیرفعال هم قابل مشاهده است؛ این مسیر برای نمایش جزئیات و پرکردن فرم ویرایش کاربرد دارد.</remarks>
    /// <param name="id">شناسه عددی کوپن، نه کد تخفیف.</param>
    /// <response code="200">جزئیات کوپن، شامل شرایط استفاده، تعداد مصرف و وضعیت فعال‌بودن.</response>
    /// <response code="400">شناسه کوپن باید مثبت باشد.</response>
    /// <response code="404">کوپن یافت نشد یا عملیات خارج از محیط Development فراخوانی شد.</response>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    /// <summary>جزئیات کوپن</summary>
    /// <remarks>جزئیات قابل ویرایش کوپن را از روی شناسه می‌خواند؛ شناسهٔ نامعتبر ۴۰۰ و کوپن ناموجود ۴۰۴ است.</remarks>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        if (id <= 0)
            return BadRequest(new { message = "شناسه کوپن نامعتبر است." });

        var coupon = await couponService.GetByIdAsync(id);

        if (coupon is null)
            return NotFound(new { message = "کوپن یافت نشد." });

        return Ok(new
        {
            coupon.Id,
            coupon.Code,
            coupon.Title,
            coupon.Type,
            coupon.Value,
            coupon.MaxDiscountAmount,
            coupon.MinOrderAmount,
            coupon.UsageCount,
            coupon.UsageLimit,
            coupon.UsageLimitPerPerson,
            StartDateUtc = DateTime.SpecifyKind(coupon.StartDateUtc, DateTimeKind.Utc),
            EndDateUtc = DateTime.SpecifyKind(coupon.EndDateUtc, DateTimeKind.Utc),
            coupon.IsPublic,
            coupon.IsActive
        });
    }
    /// <summary>غیرفعال‌سازی کوپن بدون حذف آن</summary>
    /// <remarks>
    /// درخواست بدنه ندارد. کوپن حذف نمی‌شود و کد آن برای ثبت مجدد آزاد نمی‌شود.
    /// کوپن غیرفعال در Checkout پذیرفته نمی‌شود.
    /// </remarks>
    /// <param name="id">شناسه عددی کوپن، نه کد تخفیف.</param>
    /// <response code="204">کوپن غیرفعال است؛ پاسخ بدنه ندارد.</response>
    /// <response code="400">شناسه کوپن باید مثبت باشد.</response>
    /// <response code="404">کوپن یافت نشد یا عملیات خارج از محیط Development فراخوانی شد.</response>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    /// <summary>غیرفعال‌سازی کوپن</summary>
    /// <remarks>کوپن را بدون حذف رکورد غیرفعال می‌کند؛ پاسخ موفق ۲۰۴ است.</remarks>
    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        if (id <= 0)
            return BadRequest(new { message = "شناسه کوپن نامعتبر است." });

        if (!await couponService.DeactivateAsync(id))
            return NotFound(new { message = "کوپن یافت نشد." });

        return NoContent();
    }
    /// <summary>فعال‌سازی مجدد کوپن</summary>
    /// <remarks>
    /// درخواست بدنه ندارد. فعال‌سازی فقط وضعیت کوپن را تغییر می‌دهد؛
    /// تاریخ اعتبار، سقف مصرف و تعداد استفاده‌ها دست‌نخورده می‌مانند.
    /// اگر کوپن از قبل فعال باشد، درخواست موفق است و تغییری ذخیره نمی‌شود.
    /// این مسیر فعلاً فقط در محیط Development در دسترس است.
    /// </remarks>
    /// <param name="id">شناسه کوپن، نه کد تخفیف.</param>
    /// <response code="204">کوپن فعال است؛ پاسخ شامل پیام موفقیت است.</response>
    /// <response code="400">شناسه کوپن نامعتبر است.</response>
    /// <response code="404">کوپن یافت نشد یا مسیر در این محیط فعال نیست.</response>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    /// <summary>فعال‌سازی کوپن</summary>
    /// <remarks>کوپن را فعال می‌کند؛ این کار به‌تنهایی تاریخ اعتبارش را تغییر نمی‌دهد. پاسخ موفق ۲۰۴ است.</remarks>
    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        if (id <= 0)
            return BadRequest(new { message = "شناسه کوپن نامعتبر است." });

        if (!await couponService.ActivateAsync(id))
            return NotFound(new { message = "کوپن یافت نشد." });

        return NoContent();
    }
    /// <summary>ویرایش عنوان، بازه اعتبار و سقف‌های مصرف کوپن</summary>
    /// <remarks>
    /// کد، نوع، مقدار تخفیف، تعداد استفاده‌ها و وضعیت فعال‌بودن تغییر نمی‌کنند.
    /// برای فعال یا غیرفعال‌کردن کوپن، از مسیرهای جداگانه استفاده کنید.
    /// </remarks>
    /// <param name="id">شناسه عددی کوپن، نه کد تخفیف.</param>
    /// <param name="dto">عنوان، بازه اعتبار و سقف‌های مصرف جدید.</param>
    /// <param name="cancellationToken">توکن لغو درخواست که توسط سرور فراهم می‌شود.</param>
    /// <response code="200">ویرایش موفق بود؛ پاسخ شامل message است.</response>
    /// <response code="400">بدنه درخواست یا مقادیر ویرایش نامعتبر است.</response>
    /// <response code="404">کوپن یافت نشد یا عملیات خارج از محیط Development فراخوانی شد.</response>
    /// <response code="409">ویرایش با وضعیت فعلی کوپن سازگار نیست؛ مثلاً سقف کل جدید از تعداد مصرف‌شده کمتر است.</response>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    /// <summary>ویرایش کوپن</summary>
    /// <remarks>مشخصات کوپن را از بدنه به‌روز می‌کند؛ نبودن کوپن ۴۰۴ و تعارض قواعد ویرایش ۴۰۹ است.</remarks>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCouponDto dto, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        try
        {
            if (!await couponService.UpdateAsync(id, dto, cancellationToken))
                return NotFound(new { message = "کوپن یافت نشد." });

            // قبلی: return NoContent();
            return Ok(new { message = "کوپن با موفقیت ویرایش شد." });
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
}

