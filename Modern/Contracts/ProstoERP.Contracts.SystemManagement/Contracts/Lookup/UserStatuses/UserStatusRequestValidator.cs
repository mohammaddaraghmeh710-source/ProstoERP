using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;

public sealed class UserStatusRequestValidator : LookupRequestValidator<UserStatusRequest, UserStatusDetailRequest>
{
    public UserStatusRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
