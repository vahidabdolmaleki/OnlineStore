using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Articles;

public abstract class ArticlePage(IHttpClientFactory factory, IWebHostEnvironment environment) : PageModel
{
    protected const string Api = "api/articles";
    public string? Error { get; protected set; }
    [TempData] public string? Notice { get; set; }
    public override async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        if (!Persons.IndexModel.IsAvailable(environment, HttpContext)) { context.Result = NotFound(); return; }
        await next();
    }

    protected async Task<T?> ReadAsync<T>(string path, CancellationToken ct) where T : class
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var response = await client.GetAsync(path, ct);
            if (!response.IsSuccessStatusCode) { await ReportAsync(response, ct); return null; }
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        { Error = "خواندن اطلاعات مقاله از API ممکن نشد."; return null; }
    }

    protected async Task<bool> SendAsync(HttpMethod method, string path, object? payload, CancellationToken ct)
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var request = new HttpRequestMessage(method, path);
            if (payload != null) request.Content = JsonContent.Create(payload);
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return true;
            await ReportAsync(response, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException)
        { Error = "نتیجهٔ عملیات مشخص نیست؛ قبل از تکرار، فهرست را بررسی کنید."; }
        return false;
    }

    private async Task ReportAsync(HttpResponseMessage response, CancellationToken ct)
    {
        Error = response.StatusCode switch
        {
            HttpStatusCode.NotFound => "مورد یا مسیر مدیریت پیدا نشد. برای تست محلی بررسی کنید API مقاله نصب شده و در Development اجرا می‌شود.",
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "دسترسی به این عملیات مجاز نیست.",
            _ => "API عملیات را انجام نداد. اطلاعات فرم و وضعیت API را بررسی کنید."
        };
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            try { Error = (await response.Content.ReadFromJsonAsync<ApiMessage>(cancellationToken: ct))?.Message ?? Error; }
            catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException) { }
        }
    }
    private sealed record ApiMessage(string? Message);
}

public sealed record ArticlePageData(int Total, int Page, int PageSize, List<ArticleRow> Items);
public sealed record ArticleRow(int Id, string Title, string Slug, int Status, DateTimeOffset? ScheduledAtUtc, DateTimeOffset? PublishedAtUtc, int ViewCount);
public sealed record TaxonomyRow(int Id, string Title, string Slug, int? ParentId, string? Description, int SortOrder, string? MetaTitle, string? MetaDescription);
public sealed record ImageRow(string Url, string FileName, string? AltText, string? Caption, int SortOrder);
public class ArticleForm
{
    [Required(ErrorMessage = "عنوان الزامی است."), StringLength(250)] public string Title { get; set; } = "";
    [Required(ErrorMessage = "نامک الزامی است."), StringLength(180)] public string Slug { get; set; } = "";
    [StringLength(2000)] public string? Summary { get; set; }
    [Required(ErrorMessage = "متن مقاله الزامی است."), StringLength(200000)] public string Content { get; set; } = "";
    public int? ArticleCategoryId { get; set; }
    [Range(1, int.MaxValue)] public int? AuthorPersonId { get; set; }
    [Range(1, int.MaxValue)] public int? FeaturedImageId { get; set; }
    [Range(1, 5)] public int Status { get; set; } = 1;
    [Range(0, 1440)] public int ReadingTimeMinutes { get; set; }
    public bool AllowComments { get; set; } = true;
    public bool IsFeatured { get; set; }
    [StringLength(250)] public string? MetaTitle { get; set; }
    [StringLength(500)] public string? MetaDescription { get; set; }
    [StringLength(2048)] public string? CanonicalUrl { get; set; }
    [StringLength(250)] public string? FocusKeyword { get; set; }
    [StringLength(1000)] public string? MetaKeywords { get; set; }
    public int[] TagIds { get; set; } = [];
}

public static class ArticleDisplay
{
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
    public static readonly string[] StatusLabels = ["نامشخص", "پیش‌نویس", "در انتظار بررسی", "منتشرشده", "زمان‌بندی‌شده", "بایگانی"];
    public static string Status(int status) => status >= 1 && status < StatusLabels.Length ? StatusLabels[status] : StatusLabels[0];
    public static string Digits(string value) => string.Concat(value.Select(c => c >= '0' && c <= '9' ? (char)('۰' + c - '0') : c));
    public static string Date(DateTimeOffset? utc)
    {
        if (utc is null) return "";
        var t = TimeZoneInfo.ConvertTime(utc.Value, Tehran);
        var pc = new PersianCalendar();
        return FormattableString.Invariant($"{pc.GetYear(t.DateTime):0000}/{pc.GetMonth(t.DateTime):00}/{pc.GetDayOfMonth(t.DateTime):00} {t:HH:mm}");
    }
    public static bool TryDate(string? value, out DateTimeOffset utc)
    {
        utc = default;
        var ascii = string.Concat((value ?? "").Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'), >= '٠' and <= '٩' => (char)('0' + c - '٠'), _ => c
        }));
        var parts = ascii.Split(['/', ' ', ':'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || parts.Any(p => !int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out _))) return false;
        var n = parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        try
        {
            var local = new PersianCalendar().ToDateTime(n[0], n[1], n[2], n[3], n[4], 0, 0);
            if (Tehran.IsInvalidTime(local) || Tehran.IsAmbiguousTime(local)) return false;
            utc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, Tehran));
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }
}
