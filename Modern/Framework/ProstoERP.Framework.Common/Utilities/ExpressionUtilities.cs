using System.Linq.Expressions;

namespace ProstoERP.Framework.Common.Utilities;

public static class ExpressionUtilities
{
    public static Expression<Func<TEntity, bool>> BuildLambdaForFindByKey<TEntity>(int id)
    {
        var item = Expression.Parameter(typeof(TEntity), "entity");
        var prop = Expression.Property(item, "Id");
        var value = Expression.Constant(id);
        var equal = Expression.Equal(prop, value);
        var lambda = Expression.Lambda<Func<TEntity, bool>>(equal, item);

        return lambda;
    }
}
