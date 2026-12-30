using Microsoft.AspNetCore.Mvc;

namespace Shop.Admin.Pages.Articles;

public sealed class IndexModel(IHttpClientFactory factory, IWebHostEnvironment environment) : ArticlePage(factory, environment)
{
    public ArticlePageData? Data { get; private set; }
    public async Task OnGetAsync(int? p, CancellationToken ct) =>
        Data = await ReadAsync<ArticlePageData>($"{Api}/manage?page={Math.Clamp(p ?? 1, 1, 100000)}&pageSize=20", ct);

    public async Task<IActionResult> OnPostDeleteAsync(int id, int? p, CancellationToken ct)
    {
        if (await SendAsync(HttpMethod.Delete, $"{Api}/manage/{id}", null, ct))
        { Notice = "مقاله حذف شد."; return RedirectToPage(new { p }); }
        await OnGetAsync(p, ct);
        return Page();
    }
}
