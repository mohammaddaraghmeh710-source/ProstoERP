using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace ProstoERP.Framework.Data.Utilities;

public static class ExpressionUtilities
{
    public static Expression<Func<TTarget, bool>> Convert<TSource, TTarget>(
        this Expression<Func<TSource, bool>> root)
    {
        var parameter = Expression.Parameter(typeof(TTarget), root.Parameters[0].Name);
        var body = ReplacingExpressionVisitor.Replace(root.Parameters[0], parameter, root.Body);
        return Expression.Lambda<Func<TTarget, bool>>(body, parameter);
    }
}
