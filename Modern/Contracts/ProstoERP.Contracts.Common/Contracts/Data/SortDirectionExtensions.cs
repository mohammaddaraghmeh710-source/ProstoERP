namespace ProstoERP.Contracts.Common.Contracts.Data;

public static class SortDirectionExtensions
{
    public static int ToId(this SortDirection value) =>
        Enum.IsDefined(value) ? (int)value : throw new ArgumentOutOfRangeException(nameof(value));

    public static SortDirection ToSortDirection(this int id) =>
        Enum.IsDefined((SortDirection)id) ? (SortDirection)id : throw new ArgumentOutOfRangeException(nameof(id));

    public static Guid ToGuid(this SortDirection value) => value switch
    {
        SortDirection.Asc => new Guid("996a94a1-3a65-560f-9713-c9a5d5b38477"),
        SortDirection.Desc => new Guid("969227f4-0521-5a2d-b82d-f2a9eaed24da"),
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static SortDirection ToSortDirection(this Guid key) =>
        key.TryToSortDirection(out var value) ? value : throw new ArgumentOutOfRangeException(nameof(key));

    public static bool TryToSortDirection(this Guid key, out SortDirection value)
    {
        foreach (var candidate in Enum.GetValues<SortDirection>())
        {
            if (candidate.ToGuid() != key) continue;
            value = candidate;
            return true;
        }

        value = default;
        return false;
    }
}
