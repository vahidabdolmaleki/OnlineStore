using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Products;

public class IndexModel(IHttpClientFactory factory) : PageModel
{
    [BindProperty] public ProductInput Input { get; set; } = new();
    public ProductRow[] Products { get; private set; } = [];
    public CategoryRow[] Categories { get; private set; } = [];
    public string? ListError { get; private set; }
    public string? CategoryError { get; private set; }
    public string? CreateError { get; private set; }

    public Task OnGetAsync(CancellationToken ct) => LoadAsync(ct);

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                using var client = factory.CreateClient("ShopApi");
                using var response = await client.PostAsJsonAsync("api/Products", new
                {
                    name = Input.Name.Trim(), code = Input.Code.Trim(), slug = Input.Slug.Trim(),
                    description = Input.Description?.Trim() ?? string.Empty,
                    price = Input.Price!.Value, discountPrice = Input.DiscountPrice ?? 0,
                    categoryId = Input.CategoryId!.Value,
                    hasVariants = Input.HasVariants, isFeatured = Input.IsFeatured
                }, ct);
                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] = "محصول با موفقیت ثبت شد.";
                    return RedirectToPage();
                }
                CreateError = (int)response.StatusCode >= 500
                    ? "نتیجهٔ ثبت مشخص نیست. پیش از تلاش دوباره، فهرست محصولات را بررسی کنید."
                    : $"محصول ثبت نشد (HTTP {(int)response.StatusCode}).";
            }
            catch (HttpRequestException) { CreateError = UnknownResult; }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { CreateError = UnknownResult; }
        }
        await LoadAsync(ct);
        return Page();
    }

    private const string UnknownResult = "پاسخ ثبت محصول دریافت نشد. پیش از تلاش دوباره، فهرست محصولات را بررسی کنید.";

    private async Task LoadAsync(CancellationToken ct)
    {
        using var client = factory.CreateClient("ShopApi");
        var products = GetRowsAsync<ProductRow>(client, "api/Products", ct);
        var categories = GetRowsAsync<CategoryRow>(client, "api/Categories", ct);
        Products = await products ?? [];
        Categories = await categories ?? [];
        if (await products is null)
            ListError = "دریافت فهرست محصولات ممکن نشد. صفحه را دوباره بارگذاری کنید. اگر مشکل ادامه داشت، با پشتیبانی تماس بگیرید.";
        if (await categories is null)
            CategoryError = "دریافت دسته‌بندی‌ها ممکن نشد. صفحه را دوباره بارگذاری کنید.";
    }

    private static async Task<T[]?> GetRowsAsync<T>(HttpClient client, string path, CancellationToken ct)
    {
        try { return await client.GetFromJsonAsync<T[]>(path, ct); }
        catch (HttpRequestException) { return null; }
        catch (JsonException) { return null; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
    }

    public sealed class ProductInput
    {
        [Required(ErrorMessage = "نام محصول را وارد کنید.")] public string Name { get; set; } = "";
        [Required(ErrorMessage = "کد محصول را وارد کنید.")] public string Code { get; set; } = "";
        [Required(ErrorMessage = "نامک را وارد کنید.")] public string Slug { get; set; } = "";
        public string? Description { get; set; }
        [Required(ErrorMessage = "قیمت را وارد کنید.")] public decimal? Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        [Required(ErrorMessage = "دسته‌بندی را انتخاب کنید.")] public int? CategoryId { get; set; }
        public bool HasVariants { get; set; }
        public bool IsFeatured { get; set; }
    }

    public sealed record ProductRow(int Id, string Name, string Code, string? CategoryName,
        decimal Price, decimal DiscountPrice, bool IsFeatured);
    public sealed record CategoryRow(int Id, string Title, string? ParentTitle);
}
