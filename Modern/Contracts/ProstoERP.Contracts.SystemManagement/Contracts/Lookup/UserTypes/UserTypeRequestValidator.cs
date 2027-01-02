using FluentValidation;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;

public sealed class UserTypeRequestValidator : LookupRequestValidator<UserTypeRequest, UserTypeDetailRequest>
{
    public UserTypeRequestValidator() : base(request => request.Details)
    {
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage(_ => SharedResource.InvalidRequest);
    }
}
