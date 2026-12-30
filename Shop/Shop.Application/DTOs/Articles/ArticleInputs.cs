using System.ComponentModel.DataAnnotations;
using Shop.Domain.Enums;

namespace Shop.Application.DTOs.Articles;

public sealed record ArticleInput(
    [Required, StringLength(250)] string Title, [Required, StringLength(180)] string Slug,
    [Required, StringLength(200000)] string Content, [StringLength(2000)] string? Summary,
    int? FeaturedImageId, int? ArticleCategoryId, int? AuthorPersonId,
    [StringLength(250)] string? MetaTitle, [StringLength(500)] string? MetaDescription,
    [StringLength(2048)] string? CanonicalUrl, [StringLength(250)] string? FocusKeyword,
    [StringLength(1000)] string? MetaKeywords, DateTimeOffset? ScheduledAtUtc,
    [MaxLength(100)] int[]? TagIds, [MaxLength(100)] ImageInput[]? Images,
    ArticleStatus Status = ArticleStatus.Draft, [Range(0, 1440)] int ReadingTimeMinutes = 0,
    bool AllowComments = true, bool IsFeatured = false, [StringLength(2048)] string? FeaturedGalleryUrl = null);

public sealed record ImageInput([Required, StringLength(2048)] string Url, [Required, StringLength(255)] string FileName,
    [StringLength(300)] string? AltText, [StringLength(500)] string? Caption, [Range(0, int.MaxValue)] int SortOrder = 0);

public sealed record CategoryInput([Required, StringLength(250)] string Title, [Required, StringLength(180)] string Slug,
    [StringLength(2000)] string? Description, int? ParentId, [StringLength(250)] string? MetaTitle,
    [StringLength(500)] string? MetaDescription, [Range(0, int.MaxValue)] int SortOrder = 0);

public sealed record TagInput([Required, StringLength(250)] string Title, [Required, StringLength(180)] string Slug);
