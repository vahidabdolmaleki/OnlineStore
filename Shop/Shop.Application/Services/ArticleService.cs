using System.Text;
using Shop.Application.DTOs.Articles;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Domain.Enums;

namespace Shop.Application.Services;

public sealed class ArticleService(IArticleStore store) : IArticleService
{
    private IQueryable<Article> PublicArticles(DateTime now) => store.Articles.Where(a => a.IsActive &&
        ((a.Status == ArticleStatus.Published && a.PublishedAtUtc <= now) ||
         (a.Status == ArticleStatus.Scheduled && a.ScheduledAtUtc <= now)));

    public async Task<ArticleResult> List(string? category, string? tag, bool? featured, string? search,
        int page = 1, int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = PublicArticles(DateTime.UtcNow);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(a => a.ArticleCategory != null && a.ArticleCategory.IsActive && a.ArticleCategory.Slug == category);
        if (!string.IsNullOrWhiteSpace(tag)) query = query.Where(a => a.Tags.Any(t => t.IsActive && t.ArticleTag.IsActive && t.ArticleTag.Slug == tag));
        if (featured.HasValue) query = query.Where(a => a.IsFeatured == featured.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(a => a.Title.Contains(search) || (a.Summary != null && a.Summary.Contains(search)));
        var total = await store.CountAsync(query, ct);
        var items = await store.ListAsync(query.OrderByDescending(a => a.Status == ArticleStatus.Scheduled ? a.ScheduledAtUtc : a.PublishedAtUtc).ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).Select(a => new ArticleListItemDto(a.Id, a.Title, a.Slug, a.Summary, a.ReadingTimeMinutes, a.IsFeatured, a.Status == ArticleStatus.Scheduled ? a.ScheduledAtUtc : a.PublishedAtUtc, a.FeaturedImage != null && a.FeaturedImage.IsActive ? a.FeaturedImage.Url : null)), ct);
        return Ok(new ArticlePageDto<ArticleListItemDto>(total, page, pageSize, items));
    }

    public async Task<ArticleResult> Detail(string slug, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var query = PublicArticles(now).Where(a => a.Slug == Normalize(slug));
        var article = await store.LoadDetailsAsync(query, ct);
        if (article is null) return NotFound();
        await store.IncrementViewsAsync(query.Where(a => a.Id == article.Id), ct);
        if (article.ViewCount < int.MaxValue) article.ViewCount++;
        return Ok(Shape(article, false));
    }

    public async Task<ArticleResult> Manage(int page = 1,
        int pageSize = 20, CancellationToken ct = default)
    {
        var q = store.Articles.Where(a => a.IsActive);
        var total = await store.CountAsync(q, ct);
        var items = await store.ListAsync(q.OrderByDescending(a => a.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new ArticleManageItemDto(a.Id, a.Title, a.Slug, a.Status, a.ScheduledAtUtc, a.PublishedAtUtc, a.ViewCount)), ct);
        return Ok(new ArticlePageDto<ArticleManageItemDto>(total, page, pageSize, items));
    }

    public async Task<ArticleResult> ManageDetail(int id, CancellationToken ct)
    {
        var article = await store.LoadDetailsAsync(store.Articles.Where(a => a.Id == id && a.IsActive), ct);
        return article is null ? NotFound() : Ok(Shape(article, true));
    }

    public Task<ArticleResult> Create(ArticleInput input, CancellationToken ct) => Save(null, input, ct);

    public Task<ArticleResult> Update(int id, ArticleInput input, CancellationToken ct) => Save(id, input, ct);

    public async Task<ArticleResult> Delete(int id, CancellationToken ct)
    {
        var count = await store.SoftDeleteArticleAsync(id, DateTime.UtcNow, ct);
        return count == 0 ? NotFound() : NoContent();
    }

    private async Task<ArticleResult> Save(int? id, ArticleInput input, CancellationToken ct)
    {
        var slug = Normalize(input.Slug);
        if (!ValidSlug(slug)) return BadRequest(new ArticleErrorDto("نامک فقط می‌تواند شامل حروف، اعداد و خط تیره باشد."));
        if (!Enum.IsDefined(input.Status)) return BadRequest(new ArticleErrorDto("وضعیت مقاله معتبر نیست."));
        var now = DateTime.UtcNow;
        var scheduled = input.ScheduledAtUtc?.UtcDateTime;
        await using var tx = await store.BeginWriteAsync(ct);
        var article = id.HasValue ? await store.LoadForEditAsync(id.Value, ct) : new Article();
        if (article is null) return NotFound();
        if (input.Status == ArticleStatus.Scheduled && (!scheduled.HasValue ||
            (scheduled.Value <= now && (article.Status != ArticleStatus.Scheduled || article.ScheduledAtUtc != scheduled))))
            return BadRequest(new ArticleErrorDto("برای زمان‌بندی، تاریخ آینده تعیین کنید."));
        if (await store.AnyAsync(store.Articles.Where(a => a.Slug == slug && a.Id != article.Id), ct)) return Conflict(new ArticleErrorDto("نامک تکراری است."));
        if (input.ArticleCategoryId is int category && !await store.AnyAsync(store.ArticleCategories.Where(c => c.Id == category && c.IsActive), ct))
            return BadRequest(new ArticleErrorDto("دسته‌بندی فعال یافت نشد."));
        var author = input.AuthorPersonId is int person ? await store.OneAsync(store.People.Where(p => p.Id == person && p.IsActive), ct) : null;
        if (input.AuthorPersonId.HasValue && author is null) return BadRequest(new ArticleErrorDto("نویسنده فعال یافت نشد."));
        var featured = input.FeaturedGalleryUrl is null ? null : input.Images?.FirstOrDefault(i => i?.Url == input.FeaturedGalleryUrl);
        if (input.FeaturedGalleryUrl is not null && (featured is null || input.FeaturedImageId.HasValue))
            return BadRequest(new ArticleErrorDto("تصویر شاخص را از گالری همین مقاله انتخاب کنید."));
        if (input.FeaturedImageId is int image && !await store.AnyAsync(store.Images.Where(i => i.Id == image && i.IsActive), ct))
            return BadRequest(new ArticleErrorDto("تصویر شاخص فعال یافت نشد."));
        var tagIds = (input.TagIds ?? []).Distinct().ToArray();
        if (await store.CountAsync(store.ArticleTags.Where(t => t.IsActive && tagIds.Contains(t.Id)), ct) != tagIds.Length)
            return BadRequest(new ArticleErrorDto("یک یا چند برچسب معتبر نیست."));
        if (input.Images is not null && input.Images.Any(i => i is null || !WebPath(i.Url)))
            return BadRequest(new ArticleErrorDto("آدرس تصویر باید HTTP(S) یا مسیر محلی معتبر باشد."));
        if (input.CanonicalUrl is not null && !AbsoluteWeb(input.CanonicalUrl))
            return BadRequest(new ArticleErrorDto("آدرس کنونیکال باید HTTP(S) باشد."));
        if (!id.HasValue) store.Add(article);
        article.Title = input.Title.Trim(); article.Slug = slug; article.Summary = input.Summary;
        article.Content = input.Content; article.ArticleCategoryId = input.ArticleCategoryId;
        article.AuthorPersonId = input.AuthorPersonId; article.Author = author; article.FeaturedImageId = input.FeaturedImageId;
        if (featured is not null)
            article.FeaturedImage = new Images { Url = featured.Url.Trim(), FileName = featured.FileName.Trim(), AltText = featured.AltText, FileType = Path.GetExtension(featured.FileName) };
        article.MetaTitle = input.MetaTitle; article.MetaDescription = input.MetaDescription;
        article.CanonicalUrl = input.CanonicalUrl; article.FocusKeyword = input.FocusKeyword; article.MetaKeywords = input.MetaKeywords;
        if (input.Status == ArticleStatus.Published && article.Status != ArticleStatus.Published)
            article.PublishedAtUtc = article.Status == ArticleStatus.Scheduled && article.ScheduledAtUtc <= now ? article.ScheduledAtUtc : now;
        if (input.Status != ArticleStatus.Published) article.PublishedAtUtc = null;
        article.Status = input.Status; article.ScheduledAtUtc = input.Status == ArticleStatus.Scheduled ? scheduled : null;
        article.ReadingTimeMinutes = input.ReadingTimeMinutes; article.AllowComments = input.AllowComments; article.IsFeatured = input.IsFeatured;
        if (id.HasValue) article.EditDateUtc = now;
        if (input.TagIds is not null)
        {
            store.RemoveTagMaps(article.Tags.Where(t => !tagIds.Contains(t.ArticleTagId)).ToArray());
            foreach (var tagId in tagIds)
            {
                var map = article.Tags.FirstOrDefault(t => t.ArticleTagId == tagId);
                if (map is null) article.Tags.Add(new ArticleTagMap { ArticleTagId = tagId });
                else map.IsActive = true;
            }
        }
        if (input.Images is not null)
        {
            foreach (var imageLink in article.Images.Where(i => i.IsActive)) imageLink.IsActive = false;
            foreach (var i in input.Images) article.Images.Add(new ArticleImage { Url = i.Url.Trim(), FileName = i.FileName.Trim(), AltText = i.AltText, Caption = i.Caption, SortOrder = i.SortOrder });
        }
        await store.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return id.HasValue ? NoContent() : Created(new ArticleSavedDto(article.Id, article.Slug));
    }

    public async Task<ArticleResult> Categories(CancellationToken ct) => Ok(await store.ListAsync(store.ArticleCategories.Where(c => c.IsActive)
        .OrderBy(c => c.SortOrder).ThenBy(c => c.Id).Select(c => new ArticleCategoryDto(c.Id, c.Title, c.Slug, c.Description, c.ParentId, c.MetaTitle, c.MetaDescription, c.SortOrder)), ct));

    public async Task<ArticleResult> Tags(CancellationToken ct) => Ok(await store.ListAsync(store.ArticleTags.Where(t => t.IsActive)
        .OrderBy(t => t.Title).Select(t => new ArticleLinkDto(t.Id, t.Title, t.Slug)), ct));

    public Task<ArticleResult> CreateCategory(CategoryInput input, CancellationToken ct) => SaveCategory(null, input, ct);

    public Task<ArticleResult> UpdateCategory(int id, CategoryInput input, CancellationToken ct) => SaveCategory(id, input, ct);

    private async Task<ArticleResult> SaveCategory(int? id, CategoryInput input, CancellationToken ct)
    {
        var slug = Normalize(input.Slug);
        if (!ValidSlug(slug)) return BadRequest(new ArticleErrorDto("نامک معتبر نیست."));
        await using var tx = await store.BeginWriteAsync(ct);
        var category = id.HasValue ? await store.OneAsync(store.ArticleCategories.Where(c => c.Id == id.Value && c.IsActive), ct) : new ArticleCategory();
        if (category is null) return NotFound();
        if (await store.AnyAsync(store.ArticleCategories.Where(c => c.Slug == slug && c.Id != category.Id), ct)) return Conflict(new ArticleErrorDto("نامک تکراری است."));
        var seen = new HashSet<int> { category.Id };
        var parent = input.ParentId;
        while (parent is int parentId)
        {
            if (!seen.Add(parentId)) return BadRequest(new ArticleErrorDto("حلقه در درخت دسته‌بندی مجاز نیست."));
            var node = await store.OneAsync(store.ArticleCategories.Where(c => c.Id == parentId && c.IsActive).Select(c => new { c.ParentId }), ct);
            if (node is null) return BadRequest(new ArticleErrorDto("دسته‌بندی والد فعال یافت نشد."));
            parent = node.ParentId;
        }
        category.Title = input.Title.Trim(); category.ParentId = input.ParentId; category.Slug = slug;
        category.Description = input.Description; category.MetaTitle = input.MetaTitle; category.MetaDescription = input.MetaDescription; category.SortOrder = input.SortOrder;
        if (!id.HasValue) store.Add(category); else category.EditDateUtc = DateTime.UtcNow;
        await store.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return id.HasValue ? NoContent() : Created(new ArticleSavedDto(category.Id, category.Slug));
    }

    public async Task<ArticleResult> DeleteCategory(int id, CancellationToken ct)
    {
        await using var tx = await store.BeginWriteAsync(ct);
        var category = await store.OneAsync(store.ArticleCategories.Where(c => c.Id == id && c.IsActive), ct);
        if (category is null) return NotFound();
        if (await store.AnyAsync(store.ArticleCategories.Where(c => c.ParentId == id && c.IsActive), ct) || await store.AnyAsync(store.Articles.Where(a => a.ArticleCategoryId == id && a.IsActive), ct))
            return Conflict(new ArticleErrorDto("ابتدا مقاله‌ها و زیردسته‌های فعال را منتقل کنید."));
        category.IsActive = false; category.EditDateUtc = DateTime.UtcNow;
        await store.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    public Task<ArticleResult> CreateTag(TagInput input, CancellationToken ct) => SaveTag(null, input, ct);

    public Task<ArticleResult> UpdateTag(int id, TagInput input, CancellationToken ct) => SaveTag(id, input, ct);

    private async Task<ArticleResult> SaveTag(int? id, TagInput input, CancellationToken ct)
    {
        var slug = Normalize(input.Slug);
        if (!ValidSlug(slug)) return BadRequest(new ArticleErrorDto("نامک معتبر نیست."));
        await using var tx = await store.BeginWriteAsync(ct);
        var tag = id.HasValue ? await store.OneAsync(store.ArticleTags.Where(t => t.Id == id.Value && t.IsActive), ct) : new ArticleTag();
        if (tag is null) return NotFound();
        if (await store.AnyAsync(store.ArticleTags.Where(t => t.Slug == slug && t.Id != tag.Id), ct)) return Conflict(new ArticleErrorDto("نامک تکراری است."));
        tag.Title = input.Title.Trim(); tag.Slug = slug;
        if (!id.HasValue) store.Add(tag); else tag.EditDateUtc = DateTime.UtcNow;
        await store.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return id.HasValue ? NoContent() : Created(new ArticleSavedDto(tag.Id, tag.Slug));
    }

    public async Task<ArticleResult> DeleteTag(int id, CancellationToken ct)
    {
        var count = await store.SoftDeleteTagAsync(id, DateTime.UtcNow, ct);
        return count == 0 ? NotFound() : NoContent();
    }

    private static ArticleDetailDto Shape(Article a, bool manage) => new(
        a.Id, a.Title, a.Slug, a.Summary, a.Content, a.FeaturedImageId, a.ArticleCategoryId, a.AuthorPersonId,
        a.MetaTitle, a.MetaDescription, a.CanonicalUrl, a.FocusKeyword, a.MetaKeywords,
        manage ? a.Status : ArticleStatus.Published,
        !manage && a.Status == ArticleStatus.Scheduled ? a.ScheduledAtUtc : a.PublishedAtUtc,
        manage ? a.ScheduledAtUtc : null, a.ViewCount, a.ReadingTimeMinutes, a.AllowComments, a.IsFeatured,
        a.FeaturedImage is { IsActive: true } image ? new(image.Id, image.Url) : null,
        a.ArticleCategory is { IsActive: true } category ? new(category.Id, category.Title, category.Slug) : null,
        a.Author is { IsActive: true } author ? new(author.Id, author.FirstName, author.LastName) : null,
        a.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => new ArticleImageDto(i.Id, i.Url, i.FileName, i.AltText, i.Caption, i.SortOrder)).ToArray(),
        a.Tags.OrderBy(t => t.ArticleTagId).Select(t => new ArticleLinkDto(t.ArticleTagId, t.ArticleTag.Title, t.ArticleTag.Slug)).ToArray());

    private static string Normalize(string slug) => slug.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک');
    private static bool ValidSlug(string slug) => slug.Length is > 0 and <= 180 && slug.Split('-').All(s => s.Length > 0 && s.All(char.IsLetterOrDigit));
    private static bool AbsoluteWeb(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.Host.Length > 0;
    private static bool WebPath(string url) => !string.IsNullOrWhiteSpace(url) && !url.Contains('\\') && !url.Any(char.IsControl) &&
        (AbsoluteWeb(url) || (url.StartsWith('/') && !url.StartsWith("//")));

    private static ArticleResult Ok(object value) => new(ArticleOutcome.Success, value);
    private static ArticleResult NoContent() => new(ArticleOutcome.NoContent);
    private static ArticleResult NotFound() => new(ArticleOutcome.NotFound);
    private static ArticleResult BadRequest(ArticleErrorDto value) => new(ArticleOutcome.Invalid, value);
    private static ArticleResult Conflict(ArticleErrorDto value) => new(ArticleOutcome.Conflict, value);
    private static ArticleResult Created(ArticleSavedDto value) => new(ArticleOutcome.Created, value);
}
