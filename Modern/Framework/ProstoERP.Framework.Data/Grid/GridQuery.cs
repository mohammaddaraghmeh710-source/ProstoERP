using ProstoERP.Contracts.Common.Contracts.Data;

namespace ProstoERP.Framework.Data.Grid;

public static class GridQuery
{
    public static IOrderedQueryable<TEntity> ApplyGrid<TEntity>(this IQueryable<TEntity> scopedQuery,
        DataGridRequest request, GridDefinition<TEntity> definition)
    {
        var query = scopedQuery;
        foreach (var filter in request.Filter)
        {
            if (!definition.Filters.TryGetValue((filter.Field, filter.Operator), out var predicate))
                throw new ArgumentException("The requested filter is not configured.", nameof(request));
            query = query.Where(predicate(filter.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = definition.Search ?? throw new ArgumentException("Search is not configured.", nameof(request));
            query = query.Where(search(request.Search));
        }

        IOrderedQueryable<TEntity>? ordered = null;
        foreach (var sort in request.Sort)
        {
            if (!definition.Sorts.TryGetValue(sort.Field, out var key))
                throw new ArgumentException("The requested sort is not configured.", nameof(request));
            ordered = sort.Dir switch
            {
                SortDirection.Asc => ordered?.ThenBy(key) ?? query.OrderBy(key),
                SortDirection.Desc => ordered?.ThenByDescending(key) ?? query.OrderByDescending(key),
                _ => throw new ArgumentOutOfRangeException(nameof(request))
            };
        }

        ordered ??= definition.OrderBy?.Invoke(query);
        return ordered?.ThenBy(definition.UniqueKey) ?? query.OrderBy(definition.UniqueKey);
    }

    public static IQueryable<TEntity> Page<TEntity>(this IOrderedQueryable<TEntity> query, DataGridRequest request)
    {
        if (request.PageIndex < 1 || request.PageSize is < 1 or > DataGridRequest.MaxPageSize)
            throw new ArgumentOutOfRangeException(nameof(request));

        return query.Skip(checked((request.PageIndex - 1) * request.PageSize)).Take(request.PageSize);
    }
}
