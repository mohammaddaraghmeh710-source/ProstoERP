using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;

public sealed class NationalityRequestValidator : LookupRequestValidator<NationalityRequest, NationalityDetailRequest>
{
    public NationalityRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
