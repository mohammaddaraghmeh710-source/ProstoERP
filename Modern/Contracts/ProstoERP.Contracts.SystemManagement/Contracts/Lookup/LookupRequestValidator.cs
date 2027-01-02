using System.Linq.Expressions;
using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup;

public abstract class LookupRequestValidator<TRequest, TDetail> : AbstractValidator<TRequest>
    where TDetail : class, ILookupDetailRequest
{
    protected LookupRequestValidator(Expression<Func<TRequest, IReadOnlyList<TDetail>>> details)
    {
        RuleFor(details).Must(rows => rows is { Count: 2 } &&
            rows.All(row => row != null && !string.IsNullOrWhiteSpace(row.Name) &&
                row.Name.Length <= 250 && !string.IsNullOrWhiteSpace(row.Locale)) &&
            rows.Select(row => row.Locale.Trim().ToLowerInvariant()).ToHashSet().SetEquals(["ar", "en"]))
            .WithMessage(_ => SharedResource.LookupTranslations);
    }
}
