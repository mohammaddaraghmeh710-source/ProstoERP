using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;

public sealed class ShiftRequestValidator : LookupRequestValidator<ShiftRequest, ShiftDetailRequest>
{
    public ShiftRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.EndTime).NotEqual(x => x.StartTime).WithMessage(_ => SharedResource.InvalidRequest);
        RuleFor(x => x.RamadanEndTime).NotEqual(x => x.RamadanStartTime).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
