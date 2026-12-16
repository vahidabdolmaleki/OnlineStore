using System.Linq.Expressions;
using Shop.Domain.Common;

namespace Shop.Domain.Interfaces;

public interface IGenericRepository<T> where T : BaseEntity
{
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate);
    Task<T?> GetByIdAsync(int id);
    Task AddAsync(T entity);
    void Update(T entity);
    void Delete(T entity);



    Task<T?> GetFirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        params Expression<Func<T, object>>[] includes);

    Task<T?> GetFirstOrDefaultIncludingInactiveAsync(
    Expression<Func<T, bool>> predicate);

    Task<IReadOnlyList<T>> GetPageAsync(
    Expression<Func<T, bool>> predicate,
    int skip,
    int take);
    Task<(IReadOnlyList<T> Items, int TotalCount)> GetPageIncludingInactiveAsync(
    Expression<Func<T, bool>> predicate,
    int skip,
    int take,
    CancellationToken cancellationToken = default);


}
