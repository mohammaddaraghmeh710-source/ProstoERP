using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;

public sealed class JobTitleItemTypeRequestValidator : LookupRequestValidator<JobTitleItemTypeRequest, JobTitleItemTypeDetailRequest>
{
    public JobTitleItemTypeRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
