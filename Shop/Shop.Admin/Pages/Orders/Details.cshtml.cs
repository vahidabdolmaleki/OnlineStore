using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace Shop.Admin.Pages.Orders;

public class DetailsModel(IHttpClientFactory httpClientFactory) : PageModel
{
    public OrderDetails? Order { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        try
        {
            var client = httpClientFactory.CreateClient("ShopApi");
            using var response = await client.GetAsync(
                $"api/Orders/{id}/details", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return NotFound();

            if (!response.IsSuccessStatusCode)
            {
                ErrorMessage = $"دریافت جزئیات ناموفق بود (HTTP {(int)response.StatusCode}).";
                return Page();
            }

            Order = await response.Content.ReadFromJsonAsync<OrderDetails>(
                cancellationToken: cancellationToken);

            if (Order is null)
                ErrorMessage = "API جزئیات سفارش را برنگرداند.";
            else if (HttpMethods.IsGet(Request.Method))
            {
                Shipping.TrackingCode = Order.TrackingCode ?? string.Empty;
                Shipping.CourierName = Order.CourierName ?? string.Empty;
            }

        }
        catch (HttpRequestException)
        {
            ErrorMessage = "اتصال به API برقرار نشد.";
        }
        catch (JsonException)
        {
            ErrorMessage = "ساختار پاسخ API با مدل جزئیات سفارش مطابقت ندارد.";
        }

        return Page();
    }
    [BindProperty]
    public ShippingInput Shipping { get; set; } = new();

    [TempData]
    public string? ShippingSuccessMessage { get; set; }

    public async Task<IActionResult> OnPostShipAsync(
        int id, CancellationToken cancellationToken) =>
        await SaveShippingAsync(id, HttpMethod.Post, "ship", cancellationToken);


    public async Task<IActionResult> OnPostUpdateShippingAsync(
        int id, CancellationToken cancellationToken) =>
        await SaveShippingAsync(id, HttpMethod.Put, "shipping", cancellationToken);

    /// <summary>
    /// تحویل سفارش را از طریق API ثبت می‌کند و پس از موفقیت
    /// به صفحهٔ جزئیات همان سفارش برمی‌گردد.
    /// </summary>
    public async Task<IActionResult> OnPostDeliverAsync(
        int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        // ثبت تحویل فرم مستقلی دارد و به فیلدهای Shipping نیاز ندارد.
        ModelState.Clear();

        try
        {
            var client = httpClientFactory.CreateClient("ShopApi");

            using var response = await client.PostAsync(
                $"api/Orders/{id}/deliver",
                content: null,
                cancellationToken: cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                ShippingSuccessMessage = "سفارش تحویل داده شد.";
                return RedirectToPage("./Details", new { id });
            }

            ModelState.AddModelError(
                string.Empty,
                $"ثبت تحویل انجام نشد (HTTP {(int)response.StatusCode}).");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "نتیجهٔ ثبت تحویل مشخص نشد. قبل از تلاش دوباره، وضعیت سفارش را بررسی کنید.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError(
                string.Empty,
                "پاسخ API به‌موقع نرسید. قبل از تلاش دوباره، وضعیت سفارش را بررسی کنید.");
        }

        var result = await OnGetAsync(id, cancellationToken);

        if (Order is { } order)
        {
            Shipping.CourierName = order.CourierName ?? string.Empty;
            Shipping.TrackingCode = order.TrackingCode ?? string.Empty;
        }

        return result;
    }
    public async Task<IActionResult> OnPostUndoDeliveryAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        // ثبت تحویل فرم مستقلی دارد و به فیلدهای Shipping نیاز ندارد.
        ModelState.Clear();

        try
        {
            var client = httpClientFactory.CreateClient("ShopApi");

            using var response = await client.PostAsJsonAsync($"api/Orders/{id}/undo-delivery",new { reason });


            if (response.IsSuccessStatusCode)
            {
                ShippingSuccessMessage = "ثبت تحویل سفارش برگشت داده شد";
                return RedirectToPage("./Details", new { id });
            }

            ModelState.AddModelError(
                string.Empty,
                $"ثبت برگشت از حالت تحویل انجام نشد (HTTP {(int)response.StatusCode}).");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "نتیجهٔ ثبت برگشت از حالت تحویل مشخص نشد. قبل از تلاش دوباره، وضعیت سفارش را بررسی کنید.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError(
                string.Empty,
                "پاسخ API به‌موقع نرسید. قبل از تلاش دوباره، وضعیت سفارش را بررسی کنید.");
        }

        var result = await OnGetAsync(id, cancellationToken);

        if (Order is { } order)
        {
            Shipping.CourierName = order.CourierName ?? string.Empty;
            Shipping.TrackingCode = order.TrackingCode ?? string.Empty;
        }

        return result;
    }
    private async Task<IActionResult> SaveShippingAsync(
        int id, HttpMethod method, string action, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        if (!ModelState.IsValid)
            return await OnGetAsync(id, cancellationToken);

        try
        {
            var client = httpClientFactory.CreateClient("ShopApi");
            using var request = new HttpRequestMessage(method, $"api/Orders/{id}/{action}")
            {
                Content = JsonContent.Create(new
                {
                    trackingCode = Shipping.TrackingCode.Trim(),
                    courierName = Shipping.CourierName.Trim()
                })
            };

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                ShippingSuccessMessage = method == HttpMethod.Post
                    ? "کد مرسوله ثبت شد."
                    : "اطلاعات مرسوله با موفقیت به‌روزرسانی شد.";

                return RedirectToPage("./Details", new { id });
            }
            var errorMessage = (int)response.StatusCode >= 500
                ? "خطایی در سرور رخ داد. پیش از تلاش دوباره، وضعیت سفارش را بررسی کنید."
                : $"ثبت تحویل انجام نشد (HTTP {(int)response.StatusCode}).";

            // پیام خطای قابل‌نمایش را از پاسخ 400 کنترلر می‌خوانیم.
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                try
                {
                    var body = await response.Content
                        .ReadFromJsonAsync<System.Text.Json.JsonElement>(
                            cancellationToken: cancellationToken);

                    if (body.ValueKind == System.Text.Json.JsonValueKind.Object &&
                        body.TryGetProperty("message", out var message) &&
                        message.ValueKind == System.Text.Json.JsonValueKind.String &&
                        message.GetString() is { } apiMessage &&
                        !string.IsNullOrWhiteSpace(apiMessage))
                    {
                        errorMessage = apiMessage;
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                    // اگر پاسخ JSON معتبر نبود، پیام پیش‌فرض باقی می‌ماند.
                }
            }

            ModelState.AddModelError(string.Empty, errorMessage);

        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty,
                "نتیجهٔ ذخیره مشخص نشد. قبل از تلاش دوباره، اطلاعات مرسوله را بررسی کنید.");
        }

        return await OnGetAsync(id, cancellationToken);
    }
    public async Task<IActionResult> OnPostUndoShipmentAsync(
    int orderId,
    string? reason,
    CancellationToken cancellationToken)
    {
        if (orderId <= 0)
            return BadRequest();

        var client = httpClientFactory.CreateClient("ShopApi");

        using var response = await client.PostAsJsonAsync(
            $"api/Orders/{orderId}/undo-shipment",
            new { reason },
            cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            TempData["UndoShipmentSuccess"] =
                "ثبت ارسال اصلاح شد؛ سفارش به آمادهٔ ارسال برگشت.";

            return RedirectToPage("./Details", new { id = orderId });
        }

        var errorMessage =
            $"اصلاح ثبت ارسال انجام نشد (HTTP {(int)response.StatusCode}).";

        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<
                    System.Text.Json.JsonElement>(
                    cancellationToken: cancellationToken);

                if (error.ValueKind == System.Text.Json.JsonValueKind.Object &&
                    error.TryGetProperty("message", out var message) &&
                    message.ValueKind == System.Text.Json.JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(message.GetString()))
                {
                    errorMessage = message.GetString()!;
                }
            }
            catch (System.Text.Json.JsonException)
            {
                // اگر پاسخ JSON معتبر نبود، پیام پیش‌فرض نمایش داده می‌شود.
            }
        }

        var result = await OnGetAsync(orderId, cancellationToken);
        if (result is PageResult)
            ErrorMessage = errorMessage;

        return result;
    }

    public sealed class ShippingInput
    {
        [Required(ErrorMessage = "کد رهگیری را وارد کنید.")]
        public string TrackingCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "نام شرکت حمل را وارد کنید.")]
        public string CourierName { get; set; } = string.Empty;
    }

    public sealed record OrderDetails(
        int Id,
        int PersonId,
        string Status,
        string PaymentStatus,
        decimal TotalAmount,
        string? TrackingCode,
        string? CourierName,
        DateTime OrderDateUtc,
        decimal FinalAmount,
        string? OrderNumber = null,
        IReadOnlyList<OrderLine>? Items = null
        );

    public sealed record OrderLine(string ProductName, string ProductCode, string? VariantName,
        int Quantity, decimal UnitPrice, decimal TotalPrice);
}
