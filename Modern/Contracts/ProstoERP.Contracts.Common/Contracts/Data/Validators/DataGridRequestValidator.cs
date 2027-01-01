using FluentValidation;

namespace ProstoERP.Contracts.Common.Contracts.Data.Validators;

public class DataGridRequestValidator : AbstractValidator<DataGridRequest>
{
    public DataGridRequestValidator(
        Func<SharedFilterRequest, bool> acceptsFilter,
        Func<string, bool> acceptsSort,
        bool supportsSearch)
    {
        RuleFor(x => x.PageIndex).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.PageIndex)
            .Must((request, index) => ((long)index - 1) * request.PageSize <= int.MaxValue)
            .WithMessage("The requested page exceeds the supported offset.");
        RuleFor(x => x.Search).Empty().When(_ => !supportsSearch);
        RuleFor(x => x.Filter).NotNull();
        RuleFor(x => x.Sort).NotNull();
        RuleForEach(x => x.Filter).Cascade(CascadeMode.Stop).NotNull()
            .Must(filter => !string.IsNullOrWhiteSpace(filter.Field)
                && Enum.IsDefined(filter.Operator) && acceptsFilter(filter))
            .WithMessage("Unsupported filter field, operator or value.");
        RuleForEach(x => x.Sort).Cascade(CascadeMode.Stop).NotNull()
            .Must(sort => !string.IsNullOrWhiteSpace(sort.Field)
                && Enum.IsDefined(sort.Dir) && acceptsSort(sort.Field))
            .WithMessage("Unsupported sort field or direction.");
    }
}
