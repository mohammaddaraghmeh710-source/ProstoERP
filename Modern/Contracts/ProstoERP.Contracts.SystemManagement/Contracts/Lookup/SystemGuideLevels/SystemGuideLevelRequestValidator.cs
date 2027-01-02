using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;

public sealed class SystemGuideLevelRequestValidator : LookupRequestValidator<SystemGuideLevelRequest, SystemGuideLevelDetailRequest>
{
    public SystemGuideLevelRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
