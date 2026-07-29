using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.Common.Models;

namespace ParkingManagement.Application.Common.Extensions;

/// <summary>
/// Reusable paging and dynamic sorting for list endpoints.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Sorts by a property name supplied at runtime. Unknown property names fall back
    /// to the provided default ordering so callers can never break a query.
    /// </summary>
    public static IQueryable<T> ApplySorting<T>(
        this IQueryable<T> query,
        string? sortBy,
        string? sortDirection,
        Expression<Func<T, object>> defaultSort)
    {
        var descending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return descending ? query.OrderByDescending(defaultSort) : query.OrderBy(defaultSort);
        }

        var property = typeof(T).GetProperty(
            sortBy,
            BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

        if (property is null || !IsSortableType(property.PropertyType))
        {
            return descending ? query.OrderByDescending(defaultSort) : query.OrderBy(defaultSort);
        }

        var parameter = Expression.Parameter(typeof(T), "x");
        var body = Expression.MakeMemberAccess(parameter, property);
        var lambda = Expression.Lambda(body, parameter);

        var methodName = descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy);
        var call = Expression.Call(
            typeof(Queryable),
            methodName,
            [typeof(T), property.PropertyType],
            query.Expression,
            Expression.Quote(lambda));

        return query.Provider.CreateQuery<T>(call);
    }

    /// <summary>
    /// Materializes one page of a query together with the total count.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    private static bool IsSortableType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive
               || type.IsEnum
               || type == typeof(string)
               || type == typeof(decimal)
               || type == typeof(DateTime)
               || type == typeof(DateOnly);
    }
}
