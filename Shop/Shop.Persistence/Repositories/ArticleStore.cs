using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Persistence.Context;

namespace Shop.Persistence.Repositories;

public sealed class ArticleStore(ShopDbContext db) : IArticleStore
{
    public IQueryable<Article> Articles => db.Articles;
    public IQueryable<ArticleCategory> ArticleCategories => db.ArticleCategories;
    public IQueryable<ArticleTag> ArticleTags => db.ArticleTags;
    public IQueryable<Person> People => db.People;
    public IQueryable<Images> Images => db.Images;

    public Task<List<T>> ListAsync<T>(IQueryable<T> query, CancellationToken ct) => query.ToListAsync(ct);
    public Task<T?> OneAsync<T>(IQueryable<T> query, CancellationToken ct) where T : class => query.SingleOrDefaultAsync(ct);
    public Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken ct) => query.CountAsync(ct);
    public Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken ct) => query.AnyAsync(ct);

    public Task<Article?> LoadDetailsAsync(IQueryable<Article> query, CancellationToken ct) => query.AsNoTracking().AsSplitQuery()
        .Include(a => a.FeaturedImage).Include(a => a.ArticleCategory).Include(a => a.Author)
        .Include(a => a.Images.Where(i => i.IsActive)).Include(a => a.Tags.Where(t => t.IsActive && t.ArticleTag.IsActive))
        .ThenInclude(t => t.ArticleTag).SingleOrDefaultAsync(ct);

    public Task<Article?> LoadForEditAsync(int id, CancellationToken ct) => db.Articles.Include(a => a.Images).Include(a => a.Tags)
        .AsSplitQuery().SingleOrDefaultAsync(a => a.Id == id && a.IsActive, ct);

    public Task<int> IncrementViewsAsync(IQueryable<Article> query, CancellationToken ct) => query.Where(a => a.ViewCount < int.MaxValue)
        .ExecuteUpdateAsync(s => s.SetProperty(a => a.ViewCount, a => a.ViewCount + 1), ct);

    public Task<int> SoftDeleteArticleAsync(int id, DateTime now, CancellationToken ct) => db.Articles.Where(a => a.Id == id && a.IsActive)
        .ExecuteUpdateAsync(s => s.SetProperty(a => a.IsActive, false).SetProperty(a => a.EditDateUtc, (DateTime?)now), ct);

    public Task<int> SoftDeleteTagAsync(int id, DateTime now, CancellationToken ct) => db.ArticleTags.Where(t => t.Id == id && t.IsActive)
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsActive, false).SetProperty(t => t.EditDateUtc, (DateTime?)now), ct);

    public void Add(Article article) => db.Articles.Add(article);
    public void Add(ArticleCategory category) => db.ArticleCategories.Add(category);
    public void Add(ArticleTag tag) => db.ArticleTags.Add(tag);
    public void RemoveTagMaps(IEnumerable<ArticleTagMap> maps) => db.ArticleTagMaps.RemoveRange(maps);
    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<IArticleWriteTransaction> BeginWriteAsync(CancellationToken ct) =>
        new WriteTransaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    private sealed class WriteTransaction(IDbContextTransaction transaction) : IArticleWriteTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
