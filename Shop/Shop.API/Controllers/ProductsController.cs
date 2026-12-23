using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Products.Details;
using Shop.Application.DTOs.Products.Products;
using Shop.Application.DTOs.Products.Variant;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: مدیریت رکورد محصول، جزئیات تکمیلی، رنگ‌ها و واریانت‌ها؛ حذف محصول در این کنترلر منطقی است.
// مسیر پایه: /api/Products
[ApiController]
[Route("api/[controller]")]
public class ProductsController(IProductService productService) : ControllerBase
{
    private readonly IProductService _productService = productService;

    /// <summary>فهرست محصولات</summary>
    /// <remarks>فهرست محصولات را از سرویس می‌خواند و برمی‌گرداند.</remarks>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _productService.GetAllAsync();
        return Ok(products);
    }

    /// <summary>دریافت مشخصات محصول</summary>
    /// <remarks>رکورد محصول را با شناسه می‌خواند؛ اگر یافت نشود، ۴۰۴ می‌دهد.</remarks>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product == null)
            return NotFound(new { message = $"محصول با شناسه {id} یافت نشد." });

        return Ok(product);
    }

    /// <summary>ثبت محصول</summary>
    /// <remarks>محصول را از بدنه ثبت می‌کند؛ موفقیت ۲۰۱ همراه با مسیر خواندن محصول جدید است.</remarks>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var id = await _productService.CreateAsync(dto);
        return CreatedAtAction(
            nameof(GetById),
            new { id },
            new { id, message = "محصول با موفقیت ثبت شد." });
    }

    /// <summary>ویرایش محصول</summary>
    /// <remarks>اطلاعات پایهٔ محصول را تغییر می‌دهد؛ شناسهٔ مسیر و بدنه باید یکسان باشند.</remarks>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        if (id != dto.Id)
            return BadRequest(new { message = "عدم تطابق شناسه محصول." });

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _productService.UpdateAsync(dto);
        if (!result)
            return NotFound(new { message = $"محصول با شناسه {id} یافت نشد یا ویرایش ناموفق بود." });

        return Ok(new { message = "محصول با موفقیت ویرایش شد." });
    }

    /// <summary>حذف منطقی محصول</summary>
    /// <remarks>محصول را منطقی غیرفعال می‌کند؛ در صورت نبودن محصول یا ناموفق بودن عملیات، ۴۰۴ می‌دهد.</remarks>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _productService.DeleteAsync(id);
        if (!result)
            return NotFound(new { message = $"محصول با شناسه {id} یافت نشد یا حذف ناموفق بود." });

        return Ok(new { message = "محصول با موفقیت غیرفعال (حذف منطقی) شد." });
    }

    // جزئیات محصول

    /// <summary>دریافت جزئیات تکمیلی محصول</summary>
    /// <remarks>جزئیات تکمیلی محصول را با شناسهٔ محصول می‌خواند؛ اگر جزئیات ثبت نشده باشد، ۴۰۴ می‌دهد.</remarks>
    [HttpGet("{productId:int}/details")]
    public async Task<IActionResult> GetDetails(int productId)
    {
        var details = await _productService.GetDetailsByProductIdAsync(productId);
        if (details == null)
            return NotFound(new { message = $"جزئیاتی برای محصول با شناسه {productId} ثبت نشده است." });

        return Ok(details);
    }

    /// <summary>ثبت یا ویرایش جزئیات تکمیلی محصول</summary>
    /// <remarks>جزئیات تکمیلی را بر اساس DTO ثبت یا ویرایش می‌کند؛ این مسیر با POST فراخوانی می‌شود.</remarks>
    [HttpPost("details")]
    public async Task<IActionResult> SaveDetails([FromBody] UpsertProductDetailsDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _productService.UpsertDetailsAsync(dto);
        if (!result)
            return BadRequest(new { message = "ثبت جزئیات با خطا مواجه شد. ممکن است شناسه محصول نامعتبر باشد." });

        return Ok(new { message = "جزئیات محصول با موفقیت ثبت/ویرایش شد." });
    }

    // رنگ‌های محصول

    /// <summary>فهرست رنگ‌های محصول</summary>
    /// <remarks>رنگ‌های مرتبط با شناسهٔ محصول را برمی‌گرداند.</remarks>
    [HttpGet("{productId:int}/colors")]
    public async Task<IActionResult> GetColors(int productId)
    {
        var colors = await _productService.GetColorsByProductIdAsync(productId);
        return Ok(colors);
    }

    /// <summary>ثبت یا ویرایش رنگ محصول</summary>
    /// <remarks>رنگ را با DTO ثبت یا ویرایش می‌کند؛ دادهٔ نامعتبر یا نتیجهٔ ناموفق سرویس به ۴۰۰ تبدیل می‌شود.</remarks>
    [HttpPost("colors")]
    public async Task<IActionResult> SaveColor([FromBody] UpsertProductColorDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _productService.UpsertColorAsync(dto);
        if (!result)
            return BadRequest(new { message = "ثبت یا ویرایش رنگ انجام نشد؛ اطلاعات ارسالی را بررسی کنید." });

        return Ok(new { message = "رنگ محصول با موفقیت ثبت/ویرایش شد." });
    }

    /// <summary>حذف رنگ محصول</summary>
    /// <remarks>رنگ را با شناسهٔ خود رنگ حذف می‌کند؛ نبود رنگ یا ناموفق بودن عملیات ۴۰۴ است.</remarks>
    [HttpDelete("colors/{colorId:int}")]
    public async Task<IActionResult> DeleteColor(int colorId)
    {
        var result = await _productService.DeleteColorAsync(colorId);
        if (!result)
            return NotFound(new { message = $"رنگ با شناسه {colorId} یافت نشد یا حذف ناموفق بود." });

        return Ok(new { message = "رنگ محصول با موفقیت حذف شد." });
    }

    // واریانت‌های محصول

    /// <summary>فهرست واریانت‌های محصول</summary>
    /// <remarks>واریانت‌های ثبت‌شده برای شناسهٔ محصول را برمی‌گرداند.</remarks>
    [HttpGet("{productId:int}/variants")]
    public async Task<IActionResult> GetVariantsByProductId(int productId)
    {
        var variants = await _productService.GetVariantsByProductIdAsync(productId);
        return Ok(variants);
    }

    /// <summary>فهرست واریانت‌های یک رنگ</summary>
    /// <remarks>واریانت‌های مربوط به شناسهٔ رنگ را برمی‌گرداند؛ فیلتر ورودی رنگ است، نه محصول.</remarks>
    [HttpGet("colors/{colorId:int}/variants")]
    public async Task<IActionResult> GetVariantsByColorId(int colorId)
    {
        var variants = await _productService.GetVariantsByColorIdAsync(colorId);
        return Ok(variants);
    }

    /// <summary>ثبت یا ویرایش واریانت</summary>
    /// <remarks>با DTO واریانت را ثبت یا به‌روزرسانی می‌کند؛ ثبت ناموفق با ۴۰۰ گزارش می‌شود.</remarks>
    [HttpPost("variants")]
    public async Task<IActionResult> SaveVariant([FromBody] UpsertProductVariantDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _productService.UpsertVariantAsync(dto);
        if (!result)
            return BadRequest(new { message = "ثبت یا ویرایش واریانت انجام نشد؛ اطلاعات ارسالی را بررسی کنید." });

        return Ok(new { message = "واریانت محصول با موفقیت ثبت/ویرایش شد." });
    }

    /// <summary>حذف واریانت</summary>
    /// <remarks>واریانت را با شناسهٔ آن حذف می‌کند؛ نبود واریانت یا ناموفق بودن حذف ۴۰۴ است.</remarks>
    [HttpDelete("variants/{variantId:int}")]
    public async Task<IActionResult> DeleteVariant(int variantId)
    {
        var result = await _productService.DeleteVariantAsync(variantId);
        if (!result)
            return NotFound(new { message = $"واریانت با شناسه {variantId} یافت نشد یا حذف ناموفق بود." });

        return Ok(new { message = "واریانت محصول با موفقیت حذف شد." });
    }
}
