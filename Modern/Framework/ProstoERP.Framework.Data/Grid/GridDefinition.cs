using System.Linq.Expressions;
using System.Text.Json;
using ProstoERP.Contracts.Common.Contracts.Data;

namespace ProstoERP.Framework.Data.Grid;

// The owner binds public field names to SQL-translatable expressions.
public sealed class GridDefinition<TEntity>
{
    public Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy { get; init; }
    public required Expression<Func<TEntity, object>> UniqueKey { get; init; }
    public IReadOnlyDictionary<string, Expression<Func<TEntity, object>>> Sorts { get; init; }
        = new Dictionary<string, Expression<Func<TEntity, object>>>();

    public IReadOnlyDictionary<(string Field, OperatorFilter Operator),
        Func<JsonElement, Expression<Func<TEntity, bool>>>> Filters { get; init; }
        = new Dictionary<(string, OperatorFilter), Func<JsonElement, Expression<Func<TEntity, bool>>>>();

    public Func<string, Expression<Func<TEntity, bool>>>? Search { get; init; }
}
