using System.Linq.Expressions;

namespace ProstoERP.Framework.Common.Extensions;

internal sealed class ReplaceParamVisitor : ExpressionVisitor
{
    private readonly ParameterExpression _from, _to;

    public ReplaceParamVisitor(ParameterExpression from, ParameterExpression to)
    {
        (_from, _to) = (from, to);
    }

    protected override Expression VisitParameter(ParameterExpression node)
    {
        return node == _from ? _to : base.VisitParameter(node);
    }
}
