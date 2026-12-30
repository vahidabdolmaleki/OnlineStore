using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Admin.Pages.Articles;

public sealed class TaxonomyModel(IHttpClientFactory factory, IWebHostEnvironment environment) : ArticlePage(factory, environment)
{
    [BindProperty] public TaxonomyInput Input { get; set; } = new();
    public bool Tags { get; private set; }
    public bool Editing { get; private set; }
    public int? EditId { get; private set; }
    public List<TaxonomyRow>? Rows { get; private set; }
    private string Endpoint => Tags ? "tags" : "categories";
    private async Task LoadAsync(CancellationToken ct) => Rows = await ReadAsync<List<TaxonomyRow>>($"{Api}/{Endpoint}", ct);

    public async Task OnGetAsync(bool tags, int? edit, bool add, CancellationToken ct)
    {
        Tags = tags; EditId = edit; Editing = add || edit.HasValue;
        await LoadAsync(ct);
        if (edit is null || Rows is null) return;
        var row = Rows.FirstOrDefault(r => r.Id == edit);
        if (row is null) { Editing = false; Error = "مورد انتخابی پیدا نشد."; return; }
        Input = new() { Title = row.Title, Slug = row.Slug, ParentId = row.ParentId,
            Description = row.Description, SortOrder = row.SortOrder, MetaTitle = row.MetaTitle, MetaDescription = row.MetaDescription };
    }

    public async Task<IActionResult> OnPostSaveAsync(bool tags, int? edit, CancellationToken ct)
    {
        Tags = tags; EditId = edit; Editing = true;
        if (ModelState.IsValid) Input.Slug = ArticleSlug.FromInput(Input.Slug);
        object payload = tags ? new { Input.Title, Input.Slug } : Input;
        var endpoint = $"{Api}/manage/{Endpoint}";
        if (ModelState.IsValid && await SendAsync(edit.HasValue ? HttpMethod.Put : HttpMethod.Post,
            edit.HasValue ? $"{endpoint}/{edit}" : endpoint, payload, ct))
        { Notice = "تغییرات ذخیره شد."; return RedirectToPage(new { tags }); }
        await LoadAsync(ct); return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(bool tags, int id, CancellationToken ct)
    {
        Tags = tags;
        if (await SendAsync(HttpMethod.Delete, $"{Api}/manage/{Endpoint}/{id}", null, ct))
        { Notice = tags ? "برچسب حذف شد." : "دسته‌بندی حذف شد."; return RedirectToPage(new { tags }); }
        await LoadAsync(ct); return Page();
    }

    public sealed class TaxonomyInput
    {
        [Required(ErrorMessage = "عنوان الزامی است."), StringLength(250)] public string Title { get; set; } = "";
        [Required(ErrorMessage = "نامک الزامی است."), StringLength(180)] public string Slug { get; set; } = "";
        public int? ParentId { get; set; }
        [StringLength(2000)] public string? Description { get; set; }
        [Range(0, int.MaxValue)] public int SortOrder { get; set; }
        [StringLength(250)] public string? MetaTitle { get; set; }
        [StringLength(500)] public string? MetaDescription { get; set; }
    }
}
