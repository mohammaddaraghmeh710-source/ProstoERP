using ProstoERP.Contracts.Common.Resources.Shared;
using FluentValidation;
using ProstoERP.Contracts.Common.Contracts.Data.Validators;

namespace ProstoERP.Contracts.Content.InformationPages.Validators;

public sealed class InformationPagesRequestValidator : AbstractValidator<InformationPagesRequest>
{
    public InformationPagesRequestValidator()
    {
        Include(new DataGridRequestValidator(_ => false, _ => false, supportsSearch: false));
        RuleFor(request => request.UserID).GreaterThan(0).WithMessage(_ => SharedResource.UserId);
    }
}
