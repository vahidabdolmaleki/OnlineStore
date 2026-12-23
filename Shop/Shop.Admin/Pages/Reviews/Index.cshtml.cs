using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Reviews;

public sealed class IndexModel(IWebHostEnvironment environment, IHttpClientFactory factory) : PageModel
{
    private const string Endpoint = "api/ProductReviews";
    public int? ProductId { get; private set; }
    public int Tab { get; private set; } = 1;
    public List<Review>? Rows { get; private set; }
    public string? Error { get; private set; }
    [TempData] public string? Success { get; set; }
    [TempData] public int? UndoId { get; set; }
    private bool Available() => Persons.IndexModel.IsAvailable(environment, HttpContext);
    public static string Label(int tab) => tab switch { 2 => "تأییدشده", 3 => "ردشده", _ => "در انتظار بررسی" };

    public async Task<IActionResult> OnGetAsync(int? productId, int tab, CancellationToken ct)
    {
        if (!Available()) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Tab = tab is >= 1 and <= 3 ? tab : 1;
        ProductId = productId is > 0 ? productId : null;
        using var client = factory.CreateClient("ShopApi");
        await LoadAsync(client, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostDecideAsync(int id, int? productId, int tab, int target, CancellationToken ct)
    {
        if (!Available()) return NotFound();
        if (id <= 0 || productId is <= 0 || tab is < 1 or > 3 || target is < 1 or > 3 || tab == target || (tab != 1 && target != 1)) return BadRequest();
        Response.Headers.CacheControl = "no-store";
        ProductId = productId;
        Tab = tab;
        using var client = factory.CreateClient("ShopApi");
        try
        {
            using var response = await client.PatchAsJsonAsync($"{Endpoint}/{id}/status", new { Status = target }, ct);
            if (response.IsSuccessStatusCode)
            {
                Success = target switch { 2 => "نظر تأیید شد.", 3 => "نظر رد شد.", _ => "نظر به صف بررسی برگشت." };
                UndoId = target == 3 ? id : null;
                return RedirectToPage(new { productId, tab = target == 1 ? 1 : tab });
            }
            Error = "وضعیت تغییر نکرد. ممکن است نظر قبلاً بررسی شده باشد؛ فهرست به‌روز شده را ببینید.";
        }
        catch (Exception ex) when (IsLoadError(ex, ct))
        { Error = "نتیجهٔ عملیات مشخص نیست. قبل از تکرار، وضعیت نظر را بررسی کنید."; }
        await LoadAsync(client, ct);
        return Page();
    }

    private async Task LoadAsync(HttpClient client, CancellationToken ct)
    {
        try
        {
            var url = $"{Endpoint}/moderation?status={Tab}" + (ProductId is { } id ? $"&productId={id}" : "");
            var rows = await client.GetFromJsonAsync<List<Review>>(url, ct);
            Rows = Tab == 1 ? rows?.OrderBy(r => r.CreateDateUtc).ToList() : rows;
        }
        catch (Exception ex) when (IsLoadError(ex, ct)) { Rows = null; }
    }

    private static bool IsLoadError(Exception ex, CancellationToken ct) => ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested);
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
    public static string PersianDigits(int number) => Digits(number.ToString(CultureInfo.InvariantCulture));
    private static string Digits(string text) => string.Concat(text.Select(c => c is >= '0' and <= '9' ? (char)('۰' + c - '0') : c));
    public static string Format(DateTime time)
    {
        var utc = time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, Tehran);
        var cal = new PersianCalendar();
        return Digits(FormattableString.Invariant($"{cal.GetYear(local):0000}/{cal.GetMonth(local):00}/{cal.GetDayOfMonth(local):00} {local:HH:mm}"));
    }
    public sealed record Review(int Id, int ProductId, string? ReviewerName, int Rating, string? Title,
        string? Comment, bool IsVerifiedPurchase, DateTime CreateDateUtc);
}
