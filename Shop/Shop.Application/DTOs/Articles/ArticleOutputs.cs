using Shop.Domain.Enums;

namespace Shop.Application.DTOs.Articles;

public sealed record ArticlePageDto<T>(int Total, int Page, int PageSize, IReadOnlyList<T> Items);
public sealed record ArticleListItemDto(int Id, string Title, string Slug, string? Summary,
    int ReadingTimeMinutes, bool IsFeatured, DateTime? PublishedAtUtc, string? FeaturedImageUrl);
public sealed record ArticleManageItemDto(int Id, string Title, string Slug, ArticleStatus Status,
    DateTime? ScheduledAtUtc, DateTime? PublishedAtUtc, int ViewCount);
public sealed record ArticleCategoryDto(int Id, string Title, string Slug, string? Description, int? ParentId,
    string? MetaTitle, string? MetaDescription, int SortOrder);
public sealed record ArticleLinkDto(int Id, string Title, string Slug);
public sealed record ArticleFeaturedImageDto(int Id, string Url);
public sealed record ArticleAuthorDto(int Id, string FirstName, string LastName);
public sealed record ArticleImageDto(int Id, string Url, string FileName, string? AltText, string? Caption, int SortOrder);
public sealed record ArticleSavedDto(int Id, string Slug);
public sealed record ArticleErrorDto(string Message);

public sealed record ArticleDetailDto(int Id, string Title, string Slug, string? Summary, string Content,
    int? FeaturedImageId, int? ArticleCategoryId, int? AuthorPersonId, string? MetaTitle, string? MetaDescription,
    string? CanonicalUrl, string? FocusKeyword, string? MetaKeywords, ArticleStatus Status,
    DateTime? PublishedAtUtc, DateTime? ScheduledAtUtc, int ViewCount, int ReadingTimeMinutes,
    bool AllowComments, bool IsFeatured, ArticleFeaturedImageDto? FeaturedImage, ArticleLinkDto? Category,
    ArticleAuthorDto? Author, IReadOnlyList<ArticleImageDto> Images, IReadOnlyList<ArticleLinkDto> Tags);

public enum ArticleOutcome { Success, Created, NoContent, NotFound, Invalid, Conflict }
public sealed record ArticleResult(ArticleOutcome Outcome, object? Value = null);
