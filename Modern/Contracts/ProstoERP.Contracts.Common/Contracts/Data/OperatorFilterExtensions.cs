namespace ProstoERP.Contracts.Common.Contracts.Data;

public static class OperatorFilterExtensions
{
    public static int ToId(this OperatorFilter value) =>
        Enum.IsDefined(value) ? (int)value : throw new ArgumentOutOfRangeException(nameof(value));

    public static OperatorFilter ToOperatorFilter(this int id) =>
        Enum.IsDefined((OperatorFilter)id) ? (OperatorFilter)id : throw new ArgumentOutOfRangeException(nameof(id));

    public static Guid ToGuid(this OperatorFilter value) => value switch
    {
        OperatorFilter.Equal => new Guid("6eaff5ca-b7dc-5886-bd0c-c40107fc021e"),
        OperatorFilter.Contains => new Guid("82284c42-9bc4-538e-aef8-2bcd590af051"),
        OperatorFilter.GreaterThan => new Guid("70b401db-d3de-521d-891f-b383315bdd36"),
        OperatorFilter.LessThan => new Guid("dacf3845-3ad7-5f47-ae20-59e92ff14128"),
        OperatorFilter.NotEqual => new Guid("3cff1f70-41ea-5232-9322-b64fc5a82b87"),
        OperatorFilter.Custom => new Guid("d591b82c-2890-5bf7-a591-4c56b534c09f"),
        OperatorFilter.In => new Guid("e60c787a-dc35-5b62-9814-889902f64a5e"),
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static OperatorFilter ToOperatorFilter(this Guid key) =>
        key.TryToOperatorFilter(out var value) ? value : throw new ArgumentOutOfRangeException(nameof(key));

    public static bool TryToOperatorFilter(this Guid key, out OperatorFilter value)
    {
        foreach (var candidate in Enum.GetValues<OperatorFilter>())
        {
            if (candidate.ToGuid() != key) continue;
            value = candidate;
            return true;
        }

        value = default;
        return false;
    }
}
