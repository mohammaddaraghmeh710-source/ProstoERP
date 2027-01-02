using System.Linq.Expressions;

namespace ProstoERP.Framework.Common.Extensions;

public static class PredicateExtensions
{
    // AND-combine; treats null as identity (true)
    public static Expression<Func<T, bool>>? And<T>(
        this Expression<Func<T, bool>>? left,
        Expression<Func<T, bool>> right)
    {
        if (right is null) return left;
        if (left is null) return right;

        var param = left.Parameters[0];
        var rightBody = right.Body.Replace(right.Parameters[0], param);
        return Expression.Lambda<Func<T, bool>>(
            Expression.AndAlso(left.Body, rightBody), param);
    }

    // OR-combine; treats null as identity (false)
    public static Expression<Func<T, bool>>? Or<T>(
        this Expression<Func<T, bool>>? left,
        Expression<Func<T, bool>> right)
    {
        if (right is null) return left;
        if (left is null) return right;

        var param = left.Parameters[0];
        var rightBody = right.Body.Replace(right.Parameters[0], param);
        return Expression.Lambda<Func<T, bool>>(
            Expression.OrElse(left.Body, rightBody), param);
    }

    // Helper to replace parameters without Expression.Invoke (EF-safe)
    private static Expression Replace(this Expression expr,
        ParameterExpression from,
        ParameterExpression to)
    {
        return new ReplaceParamVisitor(from, to).Visit(expr)!;
    }
}
