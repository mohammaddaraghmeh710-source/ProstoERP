using ProstoERP.Contracts.Common.Resources.Shared;
using FluentValidation;

namespace ProstoERP.Contracts.Common.Contracts.Data.Validators;

public class DataGridRequestValidator : AbstractValidator<DataGridRequest>
{
    public DataGridRequestValidator(
        Func<SharedFilterRequest, bool> acceptsFilter,
        Func<string, bool> acceptsSort,
        bool supportsSearch)
    {
        RuleFor(x => x.PageIndex).GreaterThan(0).WithMessage(_ => SharedResource.PageIndex);
        RuleFor(x => x.PageSize).InclusiveBetween(1, DataGridRequest.MaxPageSize).WithMessage(_ => SharedResource.PageSize);
        RuleFor(x => x.PageIndex)
            .Must((request, index) => ((long)index - 1) * request.PageSize <= int.MaxValue)
            .WithMessage(_ => SharedResource.PageOffset);
        RuleFor(x => x.Search).Empty().WithMessage(_ => SharedResource.SearchUnsupported).When(_ => !supportsSearch);
        RuleFor(x => x.Filter).NotNull().WithMessage(_ => SharedResource.Required);
        RuleFor(x => x.Sort).NotNull().WithMessage(_ => SharedResource.Required);
        RuleForEach(x => x.Filter).Cascade(CascadeMode.Stop).NotNull().WithMessage(_ => SharedResource.Required)
            .Must(filter => !string.IsNullOrWhiteSpace(filter.Field)
                && Enum.IsDefined(filter.Operator) && acceptsFilter(filter))
            .WithMessage(_ => SharedResource.FilterUnsupported);
        RuleForEach(x => x.Sort).Cascade(CascadeMode.Stop).NotNull().WithMessage(_ => SharedResource.Required)
            .Must(sort => !string.IsNullOrWhiteSpace(sort.Field)
                && Enum.IsDefined(sort.Dir) && acceptsSort(sort.Field))
            .WithMessage(_ => SharedResource.SortUnsupported);
    }
}
