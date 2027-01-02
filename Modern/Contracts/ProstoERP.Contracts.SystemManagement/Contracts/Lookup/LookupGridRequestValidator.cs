using System.Text.Json;
using FluentValidation;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Contracts.Data.Validators;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup;

public sealed class LookupGridRequestValidator : AbstractValidator<LookupGridRequest>
{
    public LookupGridRequestValidator()
    {
        Include(new DataGridRequestValidator(
            filter => filter.Field == "IsActive" && filter.Operator == OperatorFilter.Equal
                && filter.Value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            field => field is "Id" or "Name" or "IsActive", supportsSearch: true));
    }
}
