using Shop.Domain.Entities;

namespace Shop.Application.Interfaces;

public interface IArticleStore
{
    IQueryable<Article> Articles { get; }
    IQueryable<ArticleCategory> ArticleCategories { get; }
    IQueryable<ArticleTag> ArticleTags { get; }
    IQueryable<Person> People { get; }
    IQueryable<Images> Images { get; }
    Task<List<T>> ListAsync<T>(IQueryable<T> query, CancellationToken ct);
    Task<T?> OneAsync<T>(IQueryable<T> query, CancellationToken ct) where T : class;
    Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken ct);
    Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken ct);
    Task<Article?> LoadDetailsAsync(IQueryable<Article> query, CancellationToken ct);
    Task<Article?> LoadForEditAsync(int id, CancellationToken ct);
    Task<int> IncrementViewsAsync(IQueryable<Article> query, CancellationToken ct);
    Task<int> SoftDeleteArticleAsync(int id, DateTime now, CancellationToken ct);
    Task<int> SoftDeleteTagAsync(int id, DateTime now, CancellationToken ct);
    void Add(Article article);
    void Add(ArticleCategory category);
    void Add(ArticleTag tag);
    void RemoveTagMaps(IEnumerable<ArticleTagMap> maps);
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task<IArticleWriteTransaction> BeginWriteAsync(CancellationToken ct);
}

public interface IArticleWriteTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
