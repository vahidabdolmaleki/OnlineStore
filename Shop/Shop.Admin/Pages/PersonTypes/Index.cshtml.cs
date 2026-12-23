using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.PersonTypes;

public sealed class IndexModel(IWebHostEnvironment environment, IHttpClientFactory factory) : PageModel
{
    private const string Endpoint = "api/PersonTypes";
    [BindProperty] public FormInput Input { get; set; } = new();
    [TempData] public string? Success { get; set; }
    public string? Error { get; private set; }
    public string? ListError { get; private set; }
    public List<Row> Rows { get; private set; } = [];
    public bool ShowForm { get; private set; }
    public int? EditId { get; private set; }

    private bool Available() => Persons.IndexModel.IsAvailable(environment, HttpContext);

    public async Task<IActionResult> OnGetAsync(int? edit, bool add, CancellationToken ct)
    {
        if (!Available()) return NotFound();
        using var client = factory.CreateClient("ShopApi");
        await LoadAsync(client, ct);
        var row = Rows.Find(r => r.Id == edit);
        if (edit.HasValue && ListError is null && row is null) return NotFound();
        if (row is not null)
        {
            EditId = row.Id;
            Input = new() { Title = row.Title, Code = row.Code, Description = row.Description };
        }
        ShowForm = ListError is null && (add || row is not null);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? edit, CancellationToken ct)
    {
        if (!Available() || edit is <= 0) return NotFound();
        EditId = edit;
        ShowForm = true;
        using var client = factory.CreateClient("ShopApi");
        if (ModelState.IsValid)
        {
            var data = new { Title = Input.Title?.Trim(), Code = Input.Code?.Trim(), Description = Input.Description?.Trim() };
            using var request = new HttpRequestMessage(edit.HasValue ? HttpMethod.Put : HttpMethod.Post,
                edit.HasValue ? $"{Endpoint}/{edit}" : Endpoint) { Content = JsonContent.Create(data) };
            if (await SendAsync(client, request, ct))
            {
                Success = edit.HasValue ? "نوع فرد ویرایش شد." : "نوع فرد ثبت شد.";
                return RedirectToPage();
            }
        }
        await LoadAsync(client, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        if (!Available() || id <= 0) return NotFound();
        using var client = factory.CreateClient("ShopApi");
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"{Endpoint}/{id}");
        if (await SendAsync(client, request, ct))
        {
            Success = "نوع فرد حذف شد.";
            return RedirectToPage();
        }
        await LoadAsync(client, ct);
        return Page();
    }

    private async Task<bool> SendAsync(HttpClient client, HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return true;
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.NotFound &&
                response.Content.Headers.ContentType?.MediaType == "application/json")
                Error = (await response.Content.ReadFromJsonAsync<ApiError>(cancellationToken: ct))?.Message;
            Error ??= "عملیات انجام نشد. وضعیت API را بررسی کنید.";
        }
        catch (Exception ex) when (IsLoadError(ex, ct))
        {
            Error = "نتیجهٔ عملیات مشخص نیست. پیش از تکرار، فهرست را بررسی کنید.";
        }
        return false;
    }

    private async Task LoadAsync(HttpClient client, CancellationToken ct)
    {
        try
        {
            var rows = await client.GetFromJsonAsync<List<Row>>(Endpoint, ct);
            if (rows is null) ListError = "پاسخ فهرست نوع افراد معتبر نیست.";
            else Rows = rows;
        }
        catch (Exception ex) when (IsLoadError(ex, ct)) { ListError = "فهرست نوع افراد دریافت نشد."; }
    }

    private static bool IsLoadError(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested);
    public sealed record Row(int Id, string Title, string Code, string? Description);
    private sealed record ApiError(string? Message);
    public sealed class FormInput
    {
        [Required(ErrorMessage = "عنوان را وارد کنید.")] public string? Title { get; set; }
        [Required(ErrorMessage = "کد را وارد کنید.")] public string? Code { get; set; }
        public string? Description { get; set; }
    }
}
