using System.Text.Json;
using FluentValidation;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Contracts.Data.Validators;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Validators;

public sealed class InformationPageGridRequestValidator : AbstractValidator<InformationPageGridRequest>
{
    public InformationPageGridRequestValidator()
    {
        Include(new DataGridRequestValidator(
            filter => filter.Field == nameof(InformationPageContentResponse.ItemOrder)
                && filter.Operator == OperatorFilter.Equal
                && filter.Value.ValueKind == JsonValueKind.Number
                && filter.Value.TryGetInt32(out var order) && order >= 0,
            field => field is nameof(InformationPageContentResponse.ItemOrder)
                or nameof(InformationPageContentResponse.Id) or nameof(InformationPageDetailResponse.Title),
            supportsSearch: true));
    }
}
