using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Products;

public class EditModel(IHttpClientFactory factory) : PageModel
{
    public int ProductId { get; private set; }
    public string? ProductName { get; private set; }
    public string? ProductCode { get; private set; }
    public RelationInput Relation { get; } = new();
    public RelationRow[]? Relations { get; private set; }
    public int? RelationTypeFilter { get; private set; }
    public static IReadOnlyDictionary<int, string> RelationTypes { get; } = new Dictionary<int, string>
    {
        [1] = "مرتبط (Related)", [2] = "مشابه (Similar)",
        [3] = "مکمل (Complementary)", [4] = "جایگزین (Replacement)"
    };
    public string? Error { get; private set; }
    public List<string> LoadErrors { get; } = [];
    public BaseInput Base { get; private set; } = new();
    public DetailsInput Details { get; private set; } = new();
    public ColorInput Color { get; private set; } = new();
    public VariantInput Variant { get; private set; } = new();
    public IndexModel.CategoryRow[] Categories { get; private set; } = [];
    public ColorRow[] Colors { get; private set; } = [];
    public Dictionary<int, VariantRow[]?> Variants { get; } = new();
    public bool CanSaveDetails { get; private set; }
    public ImageInput Image { get; private set; } = new();
    public ImageRow[]? Images { get; private set; }
    public int? ImageVariantId { get; private set; }
    public Uri? ImageBaseUri { get; private set; }
    public IEnumerable<VariantRow> ImageVariants => Variants.Values.SelectMany(rows => rows ?? []);

    public Task<IActionResult> OnGetAsync(int id, int? imageVariantId, int? relationType, CancellationToken ct) =>
        LoadAsync(id, ct, imageVariantId, relationType);

    public Task<IActionResult> OnPostAddRelationAsync(int id, [Bind(Prefix = "Relation")] RelationInput input, CancellationToken ct)
    {
        if (input.RelatedProductId <= 0 || input.RelatedProductId == id)
            ModelState.AddModelError("Relation.RelatedProductId", "شناسهٔ محصول مقصد باید مثبت و با شناسهٔ محصول فعلی متفاوت باشد.");
        if (!RelationTypes.ContainsKey(input.RelationType))
            ModelState.AddModelError("Relation.RelationType", "نوع رابطه را انتخاب کنید.");
        return SaveAsync(id, HttpMethod.Post, "api/ProductRelations", new
        {
            productId = id, input.RelatedProductId, input.RelationType, input.SortOrder
        }, "رابطه ثبت شد.", ct, fragment: "relations");
    }

    public async Task<IActionResult> OnPostDeleteRelationAsync(int id, int relationId, CancellationToken ct)
    {
        if (id <= 0 || relationId <= 0 || !ModelState.IsValid) return BadRequest();
        using var client = factory.CreateClient("ShopApi");
        var relation = await ReadAsync<RelationRow>(client, $"api/ProductRelations/{relationId}", ct);
        if (relation.Status == HttpStatusCode.NotFound) return NotFound();
        if (relation.Value is null)
        {
            Error = "تعلق رابطه به محصول قابل بررسی نیست؛ حذف انجام نشد.";
            return await LoadAsync(id, ct);
        }
        if (relation.Value.Id != relationId || relation.Value.ProductId != id) return NotFound();
        return await SaveAsync(id, HttpMethod.Delete, $"api/ProductRelations/{relationId}", null, "رابطه حذف شد.", ct, fragment: "relations");
    }

    public async Task<IActionResult> OnPostUploadImageAsync(int id, [Bind(Prefix = "Image")] ImageInput input, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        if (input.File is not { Length: > 0 })
            ModelState.AddModelError("Image.File", "یک فایل تصویر انتخاب کنید.");
        else if (Path.GetExtension(input.File.FileName).ToLowerInvariant() is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            ModelState.AddModelError("Image.File", "فرمت تصویر باید JPG، PNG یا WEBP باشد.");
        if (ModelState.IsValid && input.ProductVariantId is int variantId && !await OwnsImageVariantAsync(id, variantId, ct))
            ModelState.AddModelError("Image.ProductVariantId", "تعلق واریانت به این محصول تأیید نشد.");
        if (!ModelState.IsValid || input.File is null) return await LoadAsync(id, ct);

        using var multipart = new MultipartFormDataContent();
        var file = new StreamContent(input.File.OpenReadStream());
        if (MediaTypeHeaderValue.TryParse(input.File.ContentType, out var mediaType)) file.Headers.ContentType = mediaType;
        multipart.Add(file, "File", Path.GetFileName(input.File.FileName.Replace('\\', '/')));
        multipart.Add(new StringContent(id.ToString(CultureInfo.InvariantCulture)), "ProductId");
        if (input.ProductVariantId is int selected) multipart.Add(new StringContent(selected.ToString(CultureInfo.InvariantCulture)), "ProductVariantId");
        if (!string.IsNullOrWhiteSpace(input.AltText)) multipart.Add(new StringContent(input.AltText.Trim()), "AltText");
        multipart.Add(new StringContent(input.SortOrder.ToString(CultureInfo.InvariantCulture)), "SortOrder");
        multipart.Add(new StringContent(input.IsMain ? "true" : "false"), "IsMain");
        return await SaveAsync(id, HttpMethod.Post, "api/ProductImages/upload", multipart, "تصویر ثبت شد.", ct, fragment: "images");
    }

    public Task<IActionResult> OnPostSetMainImageAsync(int id, int imageId, CancellationToken ct) =>
        ChangeImageAsync(id, imageId, HttpMethod.Patch, "/set-main", "تصویر اصلی تنظیم شد.", ct);

    public Task<IActionResult> OnPostDeleteImageAsync(int id, int imageId, CancellationToken ct) =>
        ChangeImageAsync(id, imageId, HttpMethod.Delete, "", "تصویر حذف شد.", ct);

    private async Task<IActionResult> ChangeImageAsync(int id, int imageId, HttpMethod method, string suffix, string message, CancellationToken ct)
    {
        if (id <= 0 || imageId <= 0) return NotFound();
        using var client = factory.CreateClient("ShopApi");
        var images = await ReadAsync<ImageRow[]>(client, $"api/ProductImages/product/{id}", ct);
        if (images.Value is null)
        {
            Error = "تعلق تصویر به محصول قابل بررسی نیست؛ عملیات انجام نشد.";
            return await LoadAsync(id, ct);
        }
        if (!images.Value.Any(image => image.Id == imageId && image.ProductId == id)) return NotFound();
        return await SaveAsync(id, method, $"api/ProductImages/{imageId}{suffix}", null, message, ct, fragment: "images");
    }

    private async Task<bool> OwnsImageVariantAsync(int id, int variantId, CancellationToken ct)
    {
        if (variantId <= 0) return false;
        using var client = factory.CreateClient("ShopApi");
        var colors = await ReadAsync<ColorRow[]>(client, $"api/Products/{id}/colors", ct);
        foreach (var color in (colors.Value ?? []).Where(c => c.ProductId == id))
        {
            var variants = await ReadAsync<VariantRow[]>(client, $"api/Products/colors/{color.Id}/variants", ct);
            if (variants.Value?.Any(v => v.Id == variantId && v.ProductColorId == color.Id) == true) return true;
        }
        return false;
    }

    public string? GetImageUrl(string? path) =>
        ImageBaseUri is not null && path is not null && path.StartsWith("/uploads/products/", StringComparison.Ordinal) &&
        Uri.TryCreate(ImageBaseUri, path, out var url) && ImageBaseUri.IsBaseOf(new Uri(url, "/")) &&
        url.AbsolutePath.StartsWith("/uploads/products/", StringComparison.Ordinal) ? url.AbsoluteUri : null;

    public async Task<IActionResult> OnPostBaseAsync(int id, [Bind(Prefix = "Base")] BaseInput input, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        if (!ModelState.IsValid) return await LoadAsync(id, ct);
        using var client = factory.CreateClient("ShopApi");
        var current = await ReadAsync<ProductSnapshot>(client, $"api/Products/{id}", ct);
        if (current.Status == HttpStatusCode.NotFound) return NotFound();
        if (current.Value is null || current.Value.IsActive == false)
        {
            Error = "محصول برای ویرایش در دسترس نیست؛ اطلاعات پایه ذخیره نشد.";
            return await LoadAsync(id, ct);
        }
        // GET exposes active products only; PUT still maps IsActive from its DTO.
        return await SaveAsync(id, HttpMethod.Put, $"api/Products/{id}", new
        {
            id, input.Name, input.Code, input.Slug, description = input.Description ?? "",
            input.Price, discountPrice = input.DiscountPrice ?? 0, input.CategoryId,
            input.HasVariants, input.IsFeatured, isActive = true
        }, "اطلاعات پایه ذخیره شد.", ct);
    }

    public Task<IActionResult> OnPostDetailsAsync(int id, [Bind(Prefix = "Details")] DetailsInput input, CancellationToken ct)
    {
        if (!TryParsePersianDate(input.ProductionDatePersian, out var productionDate))
            ModelState.AddModelError("Details.ProductionDatePersian", "تاریخ تولید شمسی معتبر نیست. قالب: سال/ماه/روز.");
        if (!TryParsePersianDate(input.ExpireDatePersian, out var expireDate))
            ModelState.AddModelError("Details.ExpireDatePersian", "تاریخ انقضای شمسی معتبر نیست. قالب: سال/ماه/روز.");
        return SaveAsync(id, HttpMethod.Post, "api/Products/details", new
        {
            productId = id, input.Brand, productionDate, input.BatchNumber, expireDate,
            input.ReturnConditions, input.WashingConditions, input.Height, input.Length, input.Width,
            input.Radius, input.Weight, input.Material, input.CountryOfOrigin
        }, "مشخصات محصول ذخیره شد.", ct);
    }

    internal static bool TryParsePersianDate(string? text, out DateTime? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        text = new string(text.Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'),
            >= '٠' and <= '٩' => (char)('0' + c - '٠'),
            _ => c
        }).ToArray());
        var parts = text.Split('/');
        if (parts.Length != 3 || parts[0].Length != 4 || parts[1].Length is < 1 or > 2 || parts[2].Length is < 1 or > 2 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day)) return false;
        try
        {
            date = new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0);
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    internal static string? FormatPersianDate(DateTime? date)
    {
        if (date is not { } value) return null;
        var calendar = new PersianCalendar();
        if (value < calendar.MinSupportedDateTime) return null;
        return FormattableString.Invariant($"{calendar.GetYear(value):0000}/{calendar.GetMonth(value):00}/{calendar.GetDayOfMonth(value):00}");
    }

    public Task<IActionResult> OnPostColorAsync(int id, [Bind(Prefix = "Color")] ColorInput input, CancellationToken ct) =>
        SaveAsync(id, HttpMethod.Post, "api/Products/colors", new { id = 0, productId = id, input.ColorName, input.ColorCode }, "رنگ ثبت شد.", ct);

    public async Task<IActionResult> OnPostVariantAsync(int id, [Bind(Prefix = "Variant")] VariantInput input, CancellationToken ct)
    {
        if (ModelState.IsValid && !await OwnsColorAsync(id, input.ProductColorId.GetValueOrDefault(), ct))
            ModelState.AddModelError("Variant.ProductColorId", "رنگ انتخاب‌شده برای این محصول تأیید نشد.");
        return await SaveAsync(id, HttpMethod.Post, "api/Products/variants", new
        {
            id = 0, productId = id, input.ProductColorId, input.Sku, input.Barcode, input.VariantName,
            input.Size, input.PriceOverride, input.Weight, input.IsDefault
        }, "واریانت ثبت شد.", ct);
    }

    public Task<IActionResult> OnPostDeleteProductAsync(int id, CancellationToken ct) =>
        SaveAsync(id, HttpMethod.Delete, $"api/Products/{id}", null, "محصول حذف شد.", ct, toList: true);

    public async Task<IActionResult> OnPostDeleteColorAsync(int id, int colorId, CancellationToken ct)
    {
        if (!await OwnsColorAsync(id, colorId, ct)) return NotFound();
        return await SaveAsync(id, HttpMethod.Delete, $"api/Products/colors/{colorId}", null, "رنگ حذف شد.", ct);
    }

    public async Task<IActionResult> OnPostDeleteVariantAsync(int id, int colorId, int variantId, CancellationToken ct)
    {
        if (variantId <= 0 || !await OwnsColorAsync(id, colorId, ct)) return NotFound();
        using var client = factory.CreateClient("ShopApi");
        var variants = await ReadAsync<VariantRow[]>(client, $"api/Products/colors/{colorId}/variants", ct);
        if (variants.Value is null) { Error = "فهرست واریانت‌ها قابل بررسی نیست؛ حذف انجام نشد."; return await LoadAsync(id, ct); }
        if (!variants.Value.Any(v => v.Id == variantId && v.ProductColorId == colorId)) return NotFound();
        return await SaveAsync(id, HttpMethod.Delete, $"api/Products/variants/{variantId}", null, "واریانت حذف شد.", ct);
    }

    private async Task<bool> OwnsColorAsync(int id, int colorId, CancellationToken ct)
    {
        if (id <= 0 || colorId <= 0) return false;
        using var client = factory.CreateClient("ShopApi");
        var colors = await ReadAsync<ColorRow[]>(client, $"api/Products/{id}/colors", ct);
        return colors.Value?.Any(c => c.Id == colorId && c.ProductId == id) == true;
    }

    private async Task<IActionResult> SaveAsync(int id, HttpMethod method, string path, object? body, string success, CancellationToken ct, bool toList = false, string? fragment = null)
    {
        if (id <= 0) return NotFound();
        if (!ModelState.IsValid) return await LoadAsync(id, ct);
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var request = new HttpRequestMessage(method, path);
            if (body is not null) request.Content = body as HttpContent ?? JsonContent.Create(body);
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = success;
                return toList ? RedirectToPage("./Index") : RedirectToPage("./Edit", pageHandler: null, routeValues: new { id }, fragment: fragment);
            }
            Error = (int)response.StatusCode >= 500 ? UnknownResult : $"عملیات انجام نشد (HTTP {(int)response.StatusCode}).";
            if ((int)response.StatusCode is 400 or 409 or 422)
            {
                try
                {
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                    if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("message", out var msg) &&
                        msg.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(msg.GetString())) Error = msg.GetString();
                }
                catch (JsonException) { }
            }
        }
        catch (HttpRequestException) { Error = UnknownResult; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { Error = UnknownResult; }
        return await LoadAsync(id, ct);
    }

    private const string UnknownResult = "نتیجهٔ عملیات مشخص نیست. پیش از تلاش دوباره، صفحه را تازه‌سازی و وضعیت را بررسی کنید.";

    private async Task<IActionResult> LoadAsync(int id, CancellationToken ct, int? imageVariantId = null, int? relationType = null)
    {
        if (id <= 0) return NotFound();
        ProductId = id;
        using var client = factory.CreateClient("ShopApi");
        var basic = await ReadAsync<BaseInput>(client, $"api/Products/{id}", ct);
        if (basic.Status == HttpStatusCode.NotFound) return NotFound();
        if (basic.Value is null) { LoadErrors.Add("دریافت اطلاعات محصول ممکن نشد."); return Page(); }
        Base = basic.Value;
        ProductName = Base.Name;
        ProductCode = Base.Code;
        var categories = await ReadAsync<IndexModel.CategoryRow[]>(client, "api/Categories", ct);
        Categories = categories.Value ?? [];
        if (categories.Value is null) LoadErrors.Add("دریافت دسته‌بندی‌ها ممکن نشد.");
        var details = await ReadAsync<DetailsInput>(client, $"api/Products/{id}/details", ct);
        Details = details.Value ?? new();
        Details.ProductionDatePersian = FormatPersianDate(Details.ProductionDate);
        Details.ExpireDatePersian = FormatPersianDate(Details.ExpireDate);
        CanSaveDetails = details.Value is not null || details.Status == HttpStatusCode.NotFound;
        if ((Details.ProductionDate.HasValue && Details.ProductionDatePersian is null) ||
            (Details.ExpireDate.HasValue && Details.ExpireDatePersian is null))
        {
            CanSaveDetails = false;
            LoadErrors.Add("یکی از تاریخ‌های ذخیره‌شده خارج از محدودهٔ تقویم شمسی است؛ برای جلوگیری از پاک شدن تاریخ، ذخیرهٔ مشخصات غیرفعال شد.");
        }
        else if (!CanSaveDetails) LoadErrors.Add("دریافت مشخصات محصول ممکن نشد.");
        var colors = await ReadAsync<ColorRow[]>(client, $"api/Products/{id}/colors", ct);
        Colors = colors.Value ?? [];
        if (colors.Value is null) LoadErrors.Add("دریافت رنگ‌ها ممکن نشد.");
        foreach (var color in Colors)
            Variants[color.Id] = (await ReadAsync<VariantRow[]>(client, $"api/Products/colors/{color.Id}/variants", ct)).Value;
        if (client.BaseAddress is { } baseUri) ImageBaseUri = new Uri(baseUri, "/");
        if (imageVariantId.HasValue && (!ModelState.IsValid || !ImageVariants.Any(v => v.Id == imageVariantId)))
        {
            LoadErrors.Add("واریانت انتخاب‌شده برای این محصول قابل تأیید نیست.");
        }
        else
        {
            ImageVariantId = imageVariantId;
            var path = imageVariantId is int variantId ? $"api/ProductImages/variant/{variantId}" : $"api/ProductImages/product/{id}";
            var images = await ReadAsync<ImageRow[]>(client, path, ct);
            Images = images.Value?.Where(row => row.ProductId == id && (!imageVariantId.HasValue || row.ProductVariantId == imageVariantId))
                .OrderByDescending(row => row.IsMain).ThenBy(row => row.SortOrder).ToArray();
            if (Images is null) LoadErrors.Add("دریافت فهرست تصاویر ممکن نشد.");
        }
        if (relationType is int type && !RelationTypes.ContainsKey(type))
        {
            LoadErrors.Add("نوع رابطه معتبر نیست.");
        }
        else
        {
            RelationTypeFilter = relationType;
            var suffix = relationType is int filter ? $"?relationType={filter}" : "";
            var relations = await ReadAsync<RelationRow[]>(client, $"api/ProductRelations/product/{id}{suffix}", ct);
            Relations = relations.Value?.Where(row => row.ProductId == id && (!relationType.HasValue || row.RelationType == relationType))
                .OrderBy(row => row.SortOrder).ThenBy(row => row.Id).ToArray();
            if (Relations is null) LoadErrors.Add("دریافت فهرست روابط محصول ممکن نشد.");
        }
        return Page();
    }

    internal static async Task<(T? Value, HttpStatusCode? Status)> ReadAsync<T>(HttpClient client, string path, CancellationToken ct) where T : class
    {
        try
        {
            using var response = await client.GetAsync(path, ct);
            if (!response.IsSuccessStatusCode) return (null, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct), response.StatusCode);
        }
        catch (HttpRequestException) { return (null, null); }
        catch (JsonException) { return (null, null); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return (null, null); }
    }

    public sealed class BaseInput
    {
        [Required(ErrorMessage="نام محصول را وارد کنید.")] public string Name { get; set; } = "";
        [Required(ErrorMessage="کد محصول را وارد کنید.")] public string Code { get; set; } = "";
        [Required(ErrorMessage="نامک را وارد کنید.")] public string Slug { get; set; } = "";
        public string? Description { get; set; }
        [Required(ErrorMessage="قیمت را وارد کنید.")] public decimal? Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        [Required(ErrorMessage="دسته‌بندی را انتخاب کنید.")] public int? CategoryId { get; set; }
        public bool HasVariants { get; set; }
        public bool IsFeatured { get; set; }
    }
    private sealed record ProductSnapshot(bool? IsActive);
    public sealed class RelationInput
    {
        public int RelatedProductId { get; set; }
        public int RelationType { get; set; }
        public int SortOrder { get; set; } = 1;
    }
    public sealed record RelationRow(int Id, int ProductId, int RelatedProductId, string RelatedProductName,
        string? RelatedProductSlug, decimal RelatedProductPrice, decimal? RelatedProductDiscountPrice,
        string? RelatedProductMainImageUrl, int RelationType, int SortOrder, bool IsActive);
    public sealed class DetailsInput
    {
        public string? Brand { get; set; }
        [BindNever] public DateTime? ProductionDate { get; set; }
        public string? ProductionDatePersian { get; set; }
        public string? BatchNumber { get; set; }
        [BindNever] public DateTime? ExpireDate { get; set; }
        public string? ExpireDatePersian { get; set; }
        public string? ReturnConditions { get; set; }
        public string? WashingConditions { get; set; }
        public decimal? Height { get; set; }
        public decimal? Length { get; set; }
        public decimal? Width { get; set; }
        public decimal? Radius { get; set; }
        public decimal? Weight { get; set; }
        public string? Material { get; set; }
        public string? CountryOfOrigin { get; set; }
    }
    public sealed class ColorInput
    {
        [Required(ErrorMessage="نام رنگ را وارد کنید.")] public string ColorName { get; set; } = "";
        [Required(ErrorMessage="کد رنگ را وارد کنید.")]
        [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage="کد رنگ باید مثل ‎#B76E79 باشد.")]
        public string ColorCode { get; set; } = "";
    }
    public sealed class VariantInput
    {
        [Required(ErrorMessage="رنگ را انتخاب کنید.")] public int? ProductColorId { get; set; }
        [Required(ErrorMessage="SKU را وارد کنید.")] public string Sku { get; set; } = "";
        public string? Barcode { get; set; }
        public string? VariantName { get; set; }
        public string? Size { get; set; }
        public decimal? PriceOverride { get; set; }
        public decimal? Weight { get; set; }
        public bool IsDefault { get; set; }
    }
    public sealed class ImageInput
    {
        public IFormFile? File { get; set; }
        public int? ProductVariantId { get; set; }
        public string? AltText { get; set; }
        public int SortOrder { get; set; }
        public bool IsMain { get; set; }
    }
    public sealed record ImageRow(int Id, int? ProductId, int? ProductVariantId, string Url, string? AltText, int SortOrder, bool IsMain);
    public sealed record ColorRow(int Id, int ProductId, string ColorName, string ColorCode);
    public sealed record VariantRow(int Id, int ProductColorId, decimal Price, int StockQuantity, string Sku);
}
