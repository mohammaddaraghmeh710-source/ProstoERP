using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Metadata;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Framework.Data.Utilities;

internal static class QueryableUtilities
{
    public static IQueryable<TEntity> ApplyFilters<TEntity>(this IQueryable<TEntity> query,
        DataGridRequest request, IEntityType entity)
    {
        foreach (var filter in request.Filter)
            query = query.ApplyFilter(filter, entity);
        return query;
    }

    public static IQueryable<TEntity> ApplyFilter<TEntity>(this IQueryable<TEntity> query,
        SharedFilterRequest filter, IEntityType entity)
    {
        // Contracts validates public fields and operators. Resolve only mapped scalar properties.
        var row = Expression.Parameter(typeof(TEntity), "row");
        var member = ResolveField(row, entity, filter.Field);
        var type = member.Type;

        Expression Value(Type target)
        {
            var value = filter.Value.Deserialize(target);
            if (value is null && filter.Operator is not (OperatorFilter.Equal or OperatorFilter.NotEqual))
                throw new ArgumentException("This operator requires a value.", nameof(filter));

            // Capture the value so EF can parameterize the query across requests.
            Expression<Func<object?>> parameter = () => value;
            return Expression.Convert(parameter.Body, target);
        }

        Expression test = filter.Operator switch
        {
            OperatorFilter.Equal => Expression.Equal(member, Value(type)),
            OperatorFilter.NotEqual => Expression.NotEqual(member, Value(type)),
            OperatorFilter.GreaterThan => Expression.GreaterThan(member, Value(type)),
            OperatorFilter.LessThan => Expression.LessThan(member, Value(type)),
            OperatorFilter.Contains when type == typeof(string) =>
                Expression.Call(member, nameof(string.Contains), null, Value(type)),
            OperatorFilter.In => Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains),
                [type], Value(type.MakeArrayType()), member),
            _ => throw new ArgumentException("Unsupported filter operator.", nameof(filter))
        };

        return query.Where(Expression.Lambda<Func<TEntity, bool>>(test, row));
    }

    public static IOrderedQueryable<TEntity> ApplySorting<TEntity>(this IQueryable<TEntity> query,
        IReadOnlyList<SharedSortRequest> sorts, IEntityType entity,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy)
    {
        if (sorts.Count == 0 && orderBy is not null)
            return orderBy(query);

        IOrderedQueryable<TEntity>? ordered = null;
        var row = Expression.Parameter(typeof(TEntity), "row");
        foreach (var sort in sorts)
        {
            var key = SortKey(sort.Field);
            ordered = sort.Dir switch
            {
                SortDirection.Asc => ordered?.ThenBy(key) ?? query.OrderBy(key),
                SortDirection.Desc => ordered?.ThenByDescending(key) ?? query.OrderByDescending(key),
                _ => throw new ArgumentOutOfRangeException(nameof(sorts))
            };
        }

        // Stabilize client ordering and support composite primary keys.
        var primaryKey = entity.FindPrimaryKey() ?? throw new InvalidOperationException("Paging requires a key.");
        foreach (var property in primaryKey.Properties)
        {
            if (sorts.Any(sort => sort.Field == property.Name)) continue;
            var key = SortKey(property.Name);
            ordered = ordered?.ThenBy(key) ?? query.OrderBy(key);
        }

        return ordered!;

        Expression<Func<TEntity, object>> SortKey(string field) =>
            Expression.Lambda<Func<TEntity, object>>(
                Expression.Convert(ResolveField(row, entity, field), typeof(object)), row);
    }

    private static Expression ResolveField(ParameterExpression row, IEntityType entity, string field)
    {
        if (entity.FindProperty(field)?.PropertyInfo is { } property)
            return Expression.Property(row, property);

        // The locale filter selects a single detail per parent. A public field such as Title
        // can refer to that translation without accepting arbitrary navigation paths.
        var details = entity.GetNavigations().SingleOrDefault(n => n.IsCollection &&
            typeof(ILocalization).IsAssignableFrom(n.TargetEntityType.ClrType) &&
            n.TargetEntityType.FindProperty(field)?.ClrType == typeof(string));
        if (details?.PropertyInfo is null)
            throw new ArgumentException("Unknown field.", nameof(field));

        var detail = Expression.Parameter(details.TargetEntityType.ClrType, "detail");
        var selector = Expression.Lambda(Expression.Property(detail, field), detail);
        var values = Expression.Call(typeof(Enumerable), nameof(Enumerable.Select),
            [detail.Type, typeof(string)], Expression.Property(row, details.PropertyInfo), selector);
        var value = Expression.Call(typeof(Enumerable), nameof(Enumerable.FirstOrDefault), [typeof(string)], values);
        return Expression.Coalesce(value, Expression.Constant(string.Empty));
    }

    public static IQueryable<TEntity> ApplyPaging<TEntity>(this IOrderedQueryable<TEntity> query, DataGridRequest request)
    {
        if (request.PageIndex < 1 || request.PageSize is < 1 or > DataGridRequest.MaxPageSize)
            throw new ArgumentOutOfRangeException(nameof(request));

        return query.Skip(checked((request.PageIndex - 1) * request.PageSize)).Take(request.PageSize);
    }
}
