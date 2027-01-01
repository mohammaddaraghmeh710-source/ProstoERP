namespace ProstoERP.Contracts.Common.Contracts.Data;

public sealed record PagedResult<T>(IReadOnlyList<T> Result, int TotalCount);
