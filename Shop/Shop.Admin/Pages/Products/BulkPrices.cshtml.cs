using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Products;

public sealed class BulkPricesModel(IHttpClientFactory factory, IWebHostEnvironment env, IConfiguration config,
    ILogger<BulkPricesModel> logger) : PageModel
{
    [BindProperty] public string? Percent { get; set; }
    [BindProperty] public string? Version { get; set; }
    [BindProperty] public bool Confirmed { get; set; }
    [TempData] public string? SavedMessage { get; set; }
    public PricePreview? Preview { get; private set; }
    public string? Error { get; private set; }
    public bool Enabled => env.IsDevelopment() && config.GetValue<bool>("BulkPricing:Enabled") &&
        HttpContext.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    public Task<IActionResult> OnPostPreviewAsync(CancellationToken ct) => Send(false, ct);
    public Task<IActionResult> OnPostApplyAsync(CancellationToken ct) => Send(true, ct);

    private async Task<IActionResult> Send(bool apply, CancellationToken ct)
    {
        if (!Enabled) return NotFound();
        var normalized = string.Concat((Percent ?? "").Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'),
            >= '٠' and <= '٩' => (char)('0' + c - '٠'),
            '٫' => '.', '−' => '-', _ => c
        }));
        if (!decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var percent) || percent is < -99 or > 100 or 0 || decimal.Round(percent, 2) != percent)
        {
            Error = "درصد غیرصفر بین منفی ۹۹ و مثبت ۱۰۰، با حداکثر دو رقم اعشار وارد کنید.";
            return Page();
        }
        if (apply && (!Confirmed || string.IsNullOrWhiteSpace(Version)))
        {
            Error = "برای اعمال تغییر، دوباره پیش‌نمایش بگیرید و تأیید کنید.";
            return Page();
        }
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var response = await client.PostAsJsonAsync($"api/admin/bulk-prices/{(apply ? "apply" : "preview")}", new { percent, version = Version }, ct);
            if (!response.IsSuccessStatusCode)
            {
                Error = response.StatusCode switch
                {
                    HttpStatusCode.Conflict => "قیمت‌ها پس از پیش‌نمایش تغییر کرده‌اند. دوباره پیش‌نمایش بگیرید.",
                    HttpStatusCode.UnprocessableEntity => "حداقل یک قیمت از محدودهٔ قابل ذخیره خارج می‌شود.",
                    _ when apply => "اعمال تغییر تأیید نشد؛ قبل از تکرار، قیمت‌ها را بررسی کنید.",
                    _ => "پیش‌نمایش دریافت نشد. تنظیمات و وضعیت API توسعه را بررسی کنید."
                };
                return Page();
            }
            if (apply)
            {
                SavedMessage = "تغییر گروهی قیمت‌ها با موفقیت اعمال شد.";
                return RedirectToPage();
            }
            Preview = await response.Content.ReadFromJsonAsync<PricePreview>(cancellationToken: ct);
            if (Preview is null) Error = "API پیش‌نمایش قابل نمایش برنگرداند.";
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Bulk pricing request failed");
            Error = apply ? "نتیجهٔ عملیات مشخص نیست؛ پیش از تکرار قیمت‌ها را بررسی کنید." : "دریافت پیش‌نمایش ممکن نشد.";
        }
        return Page();
    }

    public sealed record PriceSample(string Name, decimal OldPrice, decimal NewPrice, decimal? OldDiscount, decimal? NewDiscount);
    public sealed record PricePreview(string Version, int ProductCount, int DiscountCount, int VariantCount, IReadOnlyList<PriceSample> Samples);
}
