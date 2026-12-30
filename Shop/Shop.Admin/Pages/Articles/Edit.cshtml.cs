using Microsoft.AspNetCore.Mvc;

namespace Shop.Admin.Pages.Articles;

public sealed class EditModel(IHttpClientFactory factory, IWebHostEnvironment environment) : ArticlePage(factory, environment)
{
    [BindProperty] public ArticleForm Input { get; set; } = new();
    [BindProperty] public string? Schedule { get; set; }
    [BindProperty] public List<ImageRow> Images { get; set; } = [];
    [BindProperty] public bool Confirmed { get; set; }
    public string? ImageBase { get { using var client = factory.CreateClient("ShopApi"); return client.BaseAddress?.AbsoluteUri; } }
    [BindProperty] public string? FeaturedSelection { get; set; }

    private async Task<UploadedImage?> UploadAsync(IFormFile file, CancellationToken ct)
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var form = new MultipartFormDataContent();
            form.Add(new StreamContent(file.OpenReadStream()), "file", "image");
            using var response = await client.PostAsync($"{Api}/manage/images", form, ct);
            if (response.IsSuccessStatusCode)
            {
                var image = await response.Content.ReadFromJsonAsync<UploadedImage>(cancellationToken: ct);
                if (!string.IsNullOrWhiteSpace(image?.Url) && !string.IsNullOrWhiteSpace(image.FileName)) return image;
                ModelState.AddModelError("", "پاسخ آپلود تصویر معتبر نبود.");
                return null;
            }
            ModelState.AddModelError("", (int)response.StatusCode switch
            {
                404 => "مسیر آپلود تصویر پیدا نشد (۴۰۴). نسخهٔ جدید API را در Development روی localhost اجرا کنید.",
                400 => "API فایل را نپذیرفت. عکس باید JPEG، PNG یا WebP و حداکثر ۵۰۰ کیلوبایت باشد.",
                _ => $"آپلود تصویر انجام نشد (HTTP {(int)response.StatusCode})."
            });
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is (HttpRequestException or OperationCanceledException or System.Text.Json.JsonException))
        { ModelState.AddModelError("", "ارتباط پنل با API آپلود تصویر برقرار نشد."); }
        return null;
    }

    private sealed record UploadedImage(string Url, string FileName);
    public int? Id { get; private set; }
    public bool Ready { get; private set; }
    public List<TaxonomyRow> Categories { get; private set; } = [];
    public List<TaxonomyRow> Tags { get; private set; } = [];

    private async Task LoadOptionsAsync(CancellationToken ct)
    {
        var categories = await ReadAsync<List<TaxonomyRow>>($"{Api}/categories", ct);
        var tags = await ReadAsync<List<TaxonomyRow>>($"{Api}/tags", ct);
        Categories = categories ?? []; Tags = tags ?? [];
        Ready = categories != null && tags != null;
    }

    public async Task OnGetAsync(int? id, CancellationToken ct)
    {
        Id = id;
        if (id.HasValue)
        {
            var row = await ReadAsync<Detail>($"{Api}/manage/{id}", ct);
            if (row is null) return;
            Input = row;
            FeaturedSelection = row.FeaturedImageId.HasValue ? "keep" : null;
            Input.TagIds = row.Tags.Select(t => t.Id).ToArray();
            Images = row.Images;
            Schedule = ArticleDisplay.Digits(ArticleDisplay.Date(row.ScheduledAtUtc));
        }
        await LoadOptionsAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(int? id, CancellationToken ct)
    {
        Id = id;
        if (!Confirmed) ModelState.AddModelError("", "ثبت تغییرات باید تأیید شود.");
        Detail? previous = null;
        if (id.HasValue)
        {
            previous = await ReadAsync<Detail>($"{Api}/manage/{id}", ct);
            if (previous is null) ModelState.AddModelError("", "اطلاعات قبلی مقاله خوانده نشد.");
        }
        DateTimeOffset? scheduledAtUtc = null;
        if (Input.Status == 4)
        {
            if (!ArticleDisplay.TryDate(Schedule, out var utc)) ModelState.AddModelError(nameof(Schedule), "تاریخ و ساعت شمسی معتبر وارد کنید.");
            else scheduledAtUtc = utc;
            // Preserve the exact stored timestamp when the displayed local minute is unchanged.
            if (scheduledAtUtc.HasValue && previous?.ScheduledAtUtc is { } oldDate &&
                ArticleDisplay.Date(oldDate) == ArticleDisplay.Date(scheduledAtUtc)) scheduledAtUtc = oldDate;
        }
        // TODO: بعد از احراز هویت، نویسنده در API از claims توکن معتبر تعیین شود.
        int? featuredId = FeaturedSelection == "keep" ? previous?.FeaturedImageId : null;
        var featuredUrl = FeaturedSelection is not (null or "keep") ? FeaturedSelection : null;
        int? featuredIndex = null;
        var files = (await Request.ReadFormAsync(ct)).Files;
        if (Images.Count > 100) ModelState.AddModelError("", "حداکثر صد تصویر مجاز است.");
        for (var i = 0; i < Math.Min(Images.Count, 100); i++)
        {
            var file = files.GetFile($"Photos[{i}]");
            if (file is not null)
            {
                ModelState.Remove($"Images[{i}].Url");
                ModelState.Remove($"Images[{i}].FileName");
                if (file.Length is < 12 or > 500 * 1024)
                    ModelState.AddModelError("", $"حجم عکس ردیف {i + 1} معتبر نیست؛ سقف ۵۰۰ کیلوبایت است.");
                if (FeaturedSelection == $"new:{i}") featuredIndex = i;
            }
            else if (string.IsNullOrWhiteSpace(Images[i].Url) || string.IsNullOrWhiteSpace(Images[i].FileName))
                ModelState.AddModelError("", $"برای ردیف {i + 1} عکس انتخاب کنید یا ردیف را بردارید.");
        }
        if (featuredIndex.HasValue) featuredUrl = null;
        else if (featuredUrl is not null && !Images.Any(image => image.Url == featuredUrl))
            ModelState.AddModelError("", "تصویر شاخص باید از گالری همین مقاله انتخاب شود.");
        if (ModelState.IsValid)
        {
            for (var i = 0; i < Images.Count; i++)
            {
                var file = files.GetFile($"Photos[{i}]");
                if (file is null) continue;
                var uploaded = await UploadAsync(file, ct);
                if (uploaded is null) break;
                if (featuredIndex == i || (featuredUrl is not null && featuredUrl == Images[i].Url))
                {
                    featuredUrl = FeaturedSelection = uploaded.Url;
                    ModelState.Remove(nameof(FeaturedSelection));
                }
                Images[i] = Images[i] with { Url = uploaded.Url, FileName = uploaded.FileName };
            }
        }
        if (ModelState.IsValid)
        {
            var payload = new { Input.Title, Slug = ArticleSlug.FromInput(Input.Slug), Input.Summary, Input.Content, Input.ArticleCategoryId,
                Input.AuthorPersonId, FeaturedImageId = featuredId, FeaturedGalleryUrl = featuredUrl, Input.Status, Input.ReadingTimeMinutes, Input.AllowComments,
                Input.IsFeatured, Input.MetaTitle, Input.MetaDescription, Input.CanonicalUrl, Input.FocusKeyword,
                Input.MetaKeywords, Input.TagIds, ScheduledAtUtc = scheduledAtUtc,
                Images = featuredUrl is null && previous is not null && previous.Images.SequenceEqual(Images) ? null : Images };
            if (await SendAsync(id.HasValue ? HttpMethod.Put : HttpMethod.Post,
                id.HasValue ? $"{Api}/manage/{id}" : $"{Api}/manage", payload, ct))
            { Notice = "مقاله ذخیره شد."; return RedirectToPage("Index"); }
        }
        if (files.Count > 0)
            ModelState.AddModelError("", "اگر عکسی پس از خطا در پیش‌نمایش نیست، آن را دوباره انتخاب کنید.");
        Input.FeaturedImageId = previous?.FeaturedImageId;
        await LoadOptionsAsync(ct);
        return Page();
    }

    public sealed class Detail : ArticleForm
    {
        public DateTimeOffset? ScheduledAtUtc { get; set; }
        public List<TaxonomyRow> Tags { get; set; } = [];
        public List<ImageRow> Images { get; set; } = [];
    }
}
