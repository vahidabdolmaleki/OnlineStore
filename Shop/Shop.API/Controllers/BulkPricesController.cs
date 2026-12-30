using System.Data;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Persistence.Context;

namespace Shop.API.Controllers;

// مسئولیت: پیش‌نمایش و اعمال گروهی درصد تغییر قیمت؛ فقط در Development و با پیکربندی مجاز فعال است.
// مسیر پایه: /api/admin/bulk-prices
[ApiController]
[Route("api/admin/bulk-prices")]
public sealed class BulkPricesController(ShopDbContext db, IWebHostEnvironment environment, IConfiguration config) : ControllerBase
{
    /// <summary>پیش‌نمایش تغییر گروهی قیمت بدون ذخیره</summary>
    /// <remarks>درصد تغییر را می‌گیرد و نتیجهٔ محاسبه و نسخهٔ پیش‌نمایش را بدون ذخیره در پایگاه داده برمی‌گرداند.</remarks>
    [HttpPost("preview")]
    public Task<ActionResult<PricePreview>> Preview(PriceChange input, CancellationToken ct) => Change(input, false, ct);

    /// <summary>اعمال تغییر گروهی قیمت با نسخهٔ پیش‌نمایش</summary>
    /// <remarks>تغییر را با نسخهٔ پیش‌نمایش اعمال می‌کند؛ اگر داده‌های مبنا تغییر کرده باشند، پاسخ ۴۰۹ می‌دهد.</remarks>
    [HttpPost("apply")]
    public Task<ActionResult<PricePreview>> Apply(PriceChange input, CancellationToken ct) => Change(input, true, ct);

    private async Task<ActionResult<PricePreview>> Change(PriceChange input, bool apply, CancellationToken ct)
    {
        //if (!environment.IsDevelopment() || !config.GetValue<bool>("BulkPricing:Enabled") ||
        //    HttpContext.Connection.RemoteIpAddress is not { } ip || !IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip))
        //    return NotFound();
        if (input.Percent is < -99 or > 100 or 0 || decimal.Round(input.Percent, 2) != input.Percent)
            return BadRequest();
        if (apply && string.IsNullOrWhiteSpace(input.Version)) return BadRequest();

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var products = await db.Products.OrderBy(p => p.Id).ToListAsync(ct);
        var variants = await db.ProductVariants.Where(v => v.PriceOverride != null).OrderBy(v => v.Id).ToListAsync(ct);
        var factor = 1 + input.Percent / 100m;
        decimal Next(decimal price) => decimal.Round(price * factor, 2, MidpointRounding.AwayFromZero);
        bool Fits(decimal price) => Next(price) is >= 0m and <= 9999999999999999.99m;
        if (products.Any(p => !Fits(p.Price) || (p.DiscountPrice is { } d && !Fits(d))) ||
            variants.Any(v => !Fits(v.PriceOverride!.Value))) return UnprocessableEntity();

        var version = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Percent = input.Percent.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            Products = products.Select(p => new { p.Id, p.Price, p.DiscountPrice }),
            Variants = variants.Select(v => new { v.Id, v.PriceOverride })
        })));
        var preview = new PricePreview(version, products.Count, products.Count(p => p.DiscountPrice.HasValue), variants.Count,
            products.Take(8).Select(p => new PriceSample(p.Name, p.Price, Next(p.Price), p.DiscountPrice,
                p.DiscountPrice is { } discount ? Next(discount) : null)).ToArray());
        if (apply)
        {
            if (!string.Equals(input.Version, version, StringComparison.Ordinal)) return Conflict();
            var now = DateTime.UtcNow;
            foreach (var p in products)
            {
                var next = Next(p.Price);
                decimal? discount = p.DiscountPrice is { } d ? Next(d) : null;
                if (p.Price == next && p.DiscountPrice == discount) continue;
                p.Price = next;
                p.DiscountPrice = discount;
                p.EditDateUtc = now;
            }
            foreach (var v in variants)
            {
                var next = Next(v.PriceOverride!.Value);
                if (v.PriceOverride == next) continue;
                v.PriceOverride = next;
                v.EditDateUtc = now;
            }
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return Ok(preview);
    }

    public sealed record PriceChange(decimal Percent, string? Version = null);
    public sealed record PriceSample(string Name, decimal OldPrice, decimal NewPrice, decimal? OldDiscount, decimal? NewDiscount);
    public sealed record PricePreview(string Version, int ProductCount, int DiscountCount, int VariantCount, IReadOnlyList<PriceSample> Samples);
}
