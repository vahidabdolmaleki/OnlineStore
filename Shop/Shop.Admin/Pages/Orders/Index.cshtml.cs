using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Orders;

public class IndexModel(IHttpClientFactory httpClientFactory) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? PaymentStatus { get; set; }

    public OrdersResponse? Result { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var filters = new List<string>();

        if (Status is int status)
            filters.Add($"Status={status}");

        if (PaymentStatus is int paymentStatus)
            filters.Add($"PaymentStatus={paymentStatus}");

        var path = filters.Count == 0
            ? "api/Orders"
            : $"api/Orders?{string.Join("&", filters)}";

        try
        {
            var client = httpClientFactory.CreateClient("ShopApi");
            using var response = await client.GetAsync(path, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                ErrorMessage = $"دریافت سفارش‌ها ناموفق بود (HTTP {(int)response.StatusCode}).";
                return;
            }

            Result = await response.Content.ReadFromJsonAsync<OrdersResponse>(
                cancellationToken: cancellationToken);

            if (Result is null)
                ErrorMessage = "API پاسخ معتبری برای لیست سفارش‌ها برنگرداند.";
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "09108540392 :دریافت فهرست سفارش‌ها ممکن نشد. صفحه را دوباره بارگذاری کنید. اگر مشکل ادامه داشت، با پشتیبانی تماس بگیرید.";
        }
        catch (System.Text.Json.JsonException)
        {
            ErrorMessage = "ساختار پاسخ API با مدل لیست سفارش‌ها مطابقت ندارد.";
        }
    }

    public sealed record OrdersResponse(
        List<OrderRow> Items,
        int TotalCount,
        int PageNumber,
        int PageSize,
        int TotalPages);

    public sealed record OrderRow(
        int Id,
        string OrderNumber,
        string CustomerName,
        int Status,
        int PaymentStatus,
        decimal FinalAmount,
        DateTime OrderDateUtc);
}
