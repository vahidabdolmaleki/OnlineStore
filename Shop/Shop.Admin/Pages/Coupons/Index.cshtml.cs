using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Coupons;

public sealed class IndexModel(IHttpClientFactory factory, ILogger<IndexModel> logger) : PageModel
{
    private const string Endpoint = "api/Coupons";
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
    [BindProperty] public CouponInput Input { get; set; } = new();
    [TempData] public string? Success { get; set; }
    public string? Error { get; private set; }
    public bool ShowForm { get; private set; }
    public int? EditId { get; private set; }
    public int Number { get; private set; }
    public CouponPage? List { get; private set; }

    public async Task OnGetAsync(int number, int? edit, bool add, CancellationToken ct)
    {
        await Load(number, ct);
        if (List is null) return;
        if (edit is { } id)
        {
            var row = await Request<CouponRow>(HttpMethod.Get, $"{Endpoint}/{id}", null, ct);
            if (row is null) return;
            EditId = id;
            Input = new() { Code = row.Code, Type = row.Type, Value = row.Value, Title = row.Title,
                Start = Format(row.StartDateUtc), End = Format(row.EndDateUtc), UsageLimit = row.UsageLimit,
                UsageLimitPerPerson = row.UsageLimitPerPerson };
            ShowForm = true;
        }
        else if (add)
        {
            Input.Start = Format(DateTimeOffset.UtcNow);
            Input.End = Format(DateTimeOffset.UtcNow.AddDays(7));
            ShowForm = true;
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(int number, int? edit, CancellationToken ct)
    {
        EditId = edit;
        ShowForm = true;
        var startValid = TryDate(Input.Start, out var start);
        var endValid = TryDate(Input.End, out var end);
        if (!startValid || !endValid || end <= start)
            ModelState.AddModelError("", "بازهٔ اعتبار نامعتبر است. تاریخ و ساعت شمسی را با قالب ۱۴۰۵/۱۰/۰۲ ۱۴:۳۰ وارد کنید؛ پایان باید پس از شروع باشد.");
        if (!edit.HasValue && (string.IsNullOrWhiteSpace(Input.Code) || Input.Type is not (1 or 2) || Input.Value is null or <= 0))
            ModelState.AddModelError("", "کد، نوع و مقدار مثبت تخفیف را وارد کنید.");
        if (ModelState.IsValid)
        {
            var updates = new { Input.Title, StartDateUtc = start, EndDateUtc = end, Input.UsageLimit, Input.UsageLimitPerPerson };
            var created = new { Input.Code, Input.Type, Input.Value, Input.MaxDiscountAmount, Input.MinOrderAmount, Input.IsPublic,
                updates.Title, updates.StartDateUtc, updates.EndDateUtc, updates.UsageLimit, updates.UsageLimitPerPerson };
            if (await Request<object>(edit.HasValue ? HttpMethod.Put : HttpMethod.Post,
                edit is { } id ? $"{Endpoint}/{id}" : Endpoint, edit.HasValue ? (object)updates : created, ct) is not null)
            {
                Success = edit.HasValue ? "کوپن ویرایش شد." : "کوپن ثبت شد.";
                return RedirectToPage(new { number });
            }
        }
        await Load(number, ct);
        return Page();
    }

    public Task<IActionResult> OnPostActivateAsync(int number, int id, CancellationToken ct) =>
        SetStatusAsync(number, id, true, ct);

    public Task<IActionResult> OnPostDeactivateAsync(int number, int id, CancellationToken ct) =>
        SetStatusAsync(number, id, false, ct);

    private async Task<IActionResult> SetStatusAsync(int number, int id, bool active, CancellationToken ct)
    {
        var action = active ? "activate" : "deactivate";
        if (await Request<object>(HttpMethod.Patch, $"{Endpoint}/{id}/{action}", null, ct) is not null)
        {
            Success = active ? "کوپن فعال شد." : "کوپن غیرفعال شد.";
            return RedirectToPage(new { number });
        }
        await Load(number, ct);
        return Page();
    }

    private async Task Load(int number, CancellationToken ct)
    {
        Number = Math.Max(number, 1);
        List = await Request<CouponPage>(HttpMethod.Get, $"{Endpoint}?pageNumber={Number}&pageSize=20", null, ct);
    }

    private async Task<T?> Request<T>(HttpMethod method, string path, object? body, CancellationToken ct) where T : class
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var request = new HttpRequestMessage(method, path);
            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return typeof(T) == typeof(object) ? (T)new object() : await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
            var message = response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.NotFound
                && response.Content.Headers.ContentType?.MediaType == "application/json"
                ? (await response.Content.ReadFromJsonAsync<ApiMessage>(cancellationToken: ct))?.Message : null;
            Error ??= message ?? (response.StatusCode == HttpStatusCode.NotFound
                ? "کوپن پیدا نشد یا API در محیط Development اجرا نمی‌شود." : "درخواست کوپن انجام نشد. ورودی‌ها و وضعیت API را بررسی کنید.");
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Coupon request failed: {Method} {Path}", method, path);
            Error ??= method == HttpMethod.Get ? "اطلاعات کوپن از API دریافت نشد." : "نتیجهٔ عملیات مشخص نیست؛ قبل از تکرار، فهرست را بررسی کنید.";
        }
        return null;
    }

    public static string Format(DateTimeOffset date)
    {
        var local = TimeZoneInfo.ConvertTime(date, Tehran).DateTime;
        var calendar = new PersianCalendar();
        return FormattableString.Invariant($"{calendar.GetYear(local):0000}/{calendar.GetMonth(local):00}/{calendar.GetDayOfMonth(local):00} {local:HH:mm}");
    }
    private static bool TryDate(string? text, out DateTimeOffset utc)
    {
        utc = default;
        var normalized = string.Concat((text ?? "").Trim().Select(c => c switch
        { >= '۰' and <= '۹' => (char)('0' + c - '۰'), >= '٠' and <= '٩' => (char)('0' + c - '٠'), _ => c }));
        var parts = normalized.Split(['/', ' ', ':'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || parts.Any(p => !int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out _))) return false;
        try
        {
            var n = parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
            var local = new PersianCalendar().ToDateTime(n[0], n[1], n[2], n[3], n[4], 0, 0);
            if (Tehran.IsInvalidTime(local) || Tehran.IsAmbiguousTime(local)) return false;
            utc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, Tehran));
            return true;
        }
        catch (ArgumentException) { return false; }
    }

    public sealed class CouponInput
    {
        [StringLength(64)] public string? Code { get; set; }
        public string? Title { get; set; }
        public int Type { get; set; } = 1;
        public decimal? Value { get; set; }
        public decimal? MaxDiscountAmount { get; set; }
        public decimal? MinOrderAmount { get; set; }
        public int? UsageLimit { get; set; }
        public int? UsageLimitPerPerson { get; set; }
        public string? Start { get; set; }
        public string? End { get; set; }
        public bool IsPublic { get; set; }
    }
    public sealed record CouponRow(int Id, string Code, string? Title, int Type, decimal Value, int UsageCount,
        int? UsageLimit, int? UsageLimitPerPerson, DateTimeOffset StartDateUtc, DateTimeOffset EndDateUtc, bool IsActive);
    public sealed record CouponPage(IReadOnlyList<CouponRow> Items, int TotalCount, int PageSize);
    private sealed record ApiMessage(string? Message);
}
