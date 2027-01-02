using FluentValidation;
using ProstoERP.Contracts.Common.Contracts.Data.Validators;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;

namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Validators;

public sealed class InformationPagesRequestValidator : AbstractValidator<InformationPagesRequest>
{
    public InformationPagesRequestValidator()
    {
        Include(new DataGridRequestValidator(_ => false, _ => false, supportsSearch: false));
        RuleFor(request => request.UserID).GreaterThan(0).WithMessage(_ => SharedResource.UserId);
    }
}
