using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Categories;

public sealed class IndexModel(IHttpClientFactory factory, ILogger<IndexModel> logger) : PageModel
{
    private const string Endpoint = "api/Categories";
    [BindProperty] public CategoryInput Input { get; set; } = new();
    [TempData] public string? Success { get; set; }
    public string? Error { get; private set; }
    public bool Loaded { get; private set; }
    public bool EditingForm { get; private set; }
    public int? EditingId { get; private set; }
    public List<(CategoryRow Row, int Depth)> Tree { get; } = [];
    public HashSet<int> ExcludedParents { get; } = [];

    public async Task OnGetAsync(int? edit, int? parent, bool add, CancellationToken ct)
    {
        EditingId = edit;
        EditingForm = edit.HasValue || add;
        await LoadAsync(ct);
        if (!Loaded) return;
        if (edit is { } id)
        {
            var row = Tree.FirstOrDefault(x => x.Row.Id == id).Row;
            if (row is null) { Error = "دسته‌بندی فعال پیدا نشد."; EditingForm = false; return; }
            Input = new() { Title = row.Title, Slug = row.Slug, ParentId = row.ParentId, SortOrder = row.SortOrder,
                Description = row.Description, MetaTitle = row.MetaTitle, MetaDescription = row.MetaDescription };
        }
        else if (Tree.Any(x => x.Row.Id == parent)) Input.ParentId = parent;
    }

    public async Task<IActionResult> OnPostSaveAsync(int? edit, CancellationToken ct)
    {
        EditingId = edit;
        EditingForm = true;
        if (ModelState.IsValid)
        {
            var payload = new { Id = edit, Title = Input.Title.Trim(), Slug = Input.Slug.Trim(), Input.ParentId,
                Input.SortOrder, Input.Description, Input.MetaTitle, Input.MetaDescription, IsActive = true };
            if (await SendAsync(async client => edit is { } id
                ? await client.PutAsJsonAsync($"{Endpoint}/{id}", payload, ct)
                : await client.PostAsJsonAsync(Endpoint, payload, ct), ct))
            {
                Success = edit.HasValue ? "دسته‌بندی ویرایش شد." : "دسته‌بندی ایجاد شد.";
                return RedirectToPage();
            }
        }
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        if (await SendAsync(client => client.DeleteAsync($"{Endpoint}/{id}", ct), ct))
        {
            Success = "دسته‌بندی غیرفعال شد.";
            return RedirectToPage();
        }
        await LoadAsync(ct);
        return Page();
    }

    private async Task<bool> SendAsync(Func<HttpClient, Task<HttpResponseMessage>> send, CancellationToken ct)
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var response = await send(client);
            if (response.IsSuccessStatusCode) return true;
            Error = response.StatusCode switch
            {
                HttpStatusCode.Conflict => (await response.Content.ReadFromJsonAsync<ApiMessage>(cancellationToken: ct))?.Message ?? "عملیات با وضعیت فعلی دسته‌بندی سازگار نیست.",
                HttpStatusCode.NotFound => "دسته‌بندی پیدا نشد.",
                _ => "عملیات انجام نشد. تنظیمات و وضعیت API را بررسی کنید."
            };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Category write failed");
            Error = "نتیجهٔ عملیات مشخص نیست؛ قبل از تکرار، فهرست را بررسی کنید.";
        }
        return false;
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            var rows = await client.GetFromJsonAsync<List<CategoryRow>>(Endpoint, ct) ?? throw new InvalidOperationException();
            var ordered = rows.OrderBy(r => r.SortOrder).ThenBy(r => r.Title).ThenBy(r => r.Id).ToArray();
            var ids = ordered.Select(r => r.Id).ToHashSet();
            var children = ordered.ToLookup(r => r.ParentId.GetValueOrDefault());
            var seen = new HashSet<int>();
            void Walk(CategoryRow start)
            {
                var pending = new Stack<(CategoryRow Row, int Depth)>();
                pending.Push((start, 0));
                while (pending.TryPop(out var item))
                {
                    if (!seen.Add(item.Row.Id)) continue;
                    Tree.Add(item);
                    foreach (var child in children[item.Row.Id].Reverse()) pending.Push((child, item.Depth + 1));
                }
            }
            foreach (var root in ordered.Where(r => r.ParentId is null || !ids.Contains(r.ParentId.Value))) Walk(root);
            foreach (var row in ordered) Walk(row);
            if (EditingId is { } edit)
            {
                var pending = new Stack<int>();
                pending.Push(edit);
                while (pending.TryPop(out var node))
                    if (ExcludedParents.Add(node))
                        foreach (var child in children[node]) pending.Push(child.Id);
            }
            Loaded = true;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Category list failed");
            Error ??= "فهرست دسته‌بندی‌ها دریافت نشد.";
        }
    }

    public sealed class CategoryInput
    {
        [Required(ErrorMessage = "عنوان دسته را وارد کنید.")] public string Title { get; set; } = "";
        [Required(ErrorMessage = "نامک دسته را وارد کنید.")] public string Slug { get; set; } = "";
        public int? ParentId { get; set; }
        public int SortOrder { get; set; }
        public string? Description { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
    }
    public sealed record CategoryRow(int Id, string Title, string Slug, string? Description, int? ParentId,
        int SortOrder, string? MetaTitle, string? MetaDescription, DateTime CreateDateUtc);
    private sealed record ApiMessage(string? Message);
}
