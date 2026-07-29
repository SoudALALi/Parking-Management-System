using System.Linq.Expressions;
using ParkingManagement.Domain.Common;

namespace ParkingManagement.Application.Interfaces.Repositories;

/// <summary>
/// Generic data-access abstraction over an entity set.
/// </summary>
public interface IGenericRepository<T> where T : BaseEntity
{
    /// <summary>Composable query root. No-tracking by default for read scenarios.</summary>
    IQueryable<T> Query(bool asNoTracking = true);

    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    void Update(T entity);

    void Remove(T entity);

    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);
}
