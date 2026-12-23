using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Reports;

public class DailyRevenueModel(IHttpClientFactory factory, ILogger<DailyRevenueModel> logger) : PageModel
{
    public virtual bool ShowDetails => false;
    [BindProperty(SupportsGet = true)]
    public string? ReportDate { get; set; }
    public RevenueResult? Result { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var path = ShowDetails ? "api/reports/daily-revenue/details" : "api/reports/daily-revenue";
        if (!string.IsNullOrWhiteSpace(ReportDate))
        {
            if (!TryParseDate(ReportDate, out var date))
            {
                ModelState.AddModelError(nameof(ReportDate), "تاریخ شمسی معتبر نیست. قالب: سال/ماه/روز.");
                return;
            }
            path += "?date=" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        try
        {
            using var client = factory.CreateClient("ShopApi");
            Result = await client.GetFromJsonAsync<RevenueResult>(path, cancellationToken)
                ?? throw new InvalidOperationException("The revenue API returned an empty response.");
            var day = Result.Date.ToDateTime(TimeOnly.MinValue);
            var calendar = new PersianCalendar();
            ReportDate = FormattableString.Invariant($"{calendar.GetYear(day):0000}/{calendar.GetMonth(day):00}/{calendar.GetDayOfMonth(day):00}");
            ModelState.Remove(nameof(ReportDate));
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(e, "Could not load the daily revenue report.");
            Result = null;
            ErrorMessage = "دریافت گزارش انجام نشد. لطفاً دوباره تلاش کنید.";
        }
    }

    private static bool TryParseDate(string text, out DateOnly date)
    {
        date = default;
        var normalized = new string(text.Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'),
            >= '٠' and <= '٩' => (char)('0' + c - '٠'),
            _ => c
        }).ToArray());
        var parts = normalized.Split('/');
        if (parts.Length != 3 || parts[0].Length != 4 || parts[1].Length is < 1 or > 2 || parts[2].Length is < 1 or > 2)
            return false;
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day)) return false;
        try
        {
            date = DateOnly.FromDateTime(new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0));
            return date.Year != 9999;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public sealed record RevenueResult(DateOnly Date, decimal TotalAmountRials, long SuccessfulPaymentCount,
        IReadOnlyList<OrderRevenue>? Orders = null);
    public sealed record OrderRevenue(int OrderId, string OrderNumber, decimal AmountRials, long PaymentCount);
}
