using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Common;
using Shop.Domain.Interfaces;
using Shop.Persistence.Context;

namespace Shop.Persistence.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
{
    protected readonly ShopDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ShopDbContext context)
    {
        _context = context;
        _dbSet = _context.Set<T>();
    }

    public async Task<IReadOnlyList<T>> GetAllAsync()
    {
        return await _dbSet.AsNoTracking().ToListAsync();
    }

    public async Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.AsNoTracking().Where(predicate).ToListAsync();
    }

    public async Task<T?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public void Update(T entity)
    {
        _dbSet.Attach(entity);
        _context.Entry(entity).State = EntityState.Modified;
    }

    public void Delete(T entity)
    {
        _dbSet.Remove(entity);
    }
    public async Task<T?> GetFirstOrDefaultAsync(
    Expression<Func<T, bool>> predicate,
    params Expression<Func<T, object>>[] includes)
    {
        IQueryable<T> query = _dbSet;

        foreach (var include in includes)
            query = query.Include(include);

        return await query.FirstOrDefaultAsync(predicate);
    }
    public Task<T?> GetFirstOrDefaultIncludingInactiveAsync(
    Expression<Func<T, bool>> predicate)
    {
        return _dbSet
            .IgnoreQueryFilters()
            .AsTracking()
            .FirstOrDefaultAsync(predicate);
    }
    public async Task<IReadOnlyList<T>> GetPageAsync(
        Expression<Func<T, bool>> predicate,
        int skip,
        int take)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(predicate)
            .OrderByDescending(x => x.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }
    public async Task<(IReadOnlyList<T> Items, int TotalCount)> GetPageIncludingInactiveAsync(
    Expression<Func<T, bool>> predicate,
    int skip,
    int take,
    CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(predicate);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

}
