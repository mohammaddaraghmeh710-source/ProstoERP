using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;

public sealed class GenderRequestValidator : LookupRequestValidator<GenderRequest, GenderDetailRequest>
{
    public GenderRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
