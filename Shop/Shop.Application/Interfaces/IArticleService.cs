using Shop.Application.DTOs.Articles;

namespace Shop.Application.Interfaces;

public interface IArticleService
{
    Task<ArticleResult> List(string? category, string? tag, bool? featured, string? search,
        int page = 1, int pageSize = 20,
        CancellationToken ct = default);
    Task<ArticleResult> Detail(string slug, CancellationToken ct);
    Task<ArticleResult> Manage(int page = 1,
        int pageSize = 20, CancellationToken ct = default);
    Task<ArticleResult> ManageDetail(int id, CancellationToken ct);
    Task<ArticleResult> Create(ArticleInput input, CancellationToken ct);
    Task<ArticleResult> Update(int id, ArticleInput input, CancellationToken ct);
    Task<ArticleResult> Delete(int id, CancellationToken ct);
    Task<ArticleResult> Categories(CancellationToken ct);
    Task<ArticleResult> Tags(CancellationToken ct);
    Task<ArticleResult> CreateCategory(CategoryInput input, CancellationToken ct);
    Task<ArticleResult> UpdateCategory(int id, CategoryInput input, CancellationToken ct);
    Task<ArticleResult> DeleteCategory(int id, CancellationToken ct);
    Task<ArticleResult> CreateTag(TagInput input, CancellationToken ct);
    Task<ArticleResult> UpdateTag(int id, TagInput input, CancellationToken ct);
    Task<ArticleResult> DeleteTag(int id, CancellationToken ct);
}
