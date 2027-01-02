using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Framework.Data.Security;

/// <summary>
///     Translates the public, non-enumerable <see cref="IBaseEntity.ObjectKey" /> into the internal
///     sequential id a service works with.
///
///     Public document routes (QR scans, e-mailed links) are anonymous by design, so their
///     identifier must not be guessable — a sequential id turns such a route into a bulk export of
///     the whole table. See Security report case 02.
///
///     One implementation serves every module: the modular DbContext holds all module entities, so
///     <c>Set&lt;TEntity&gt;()</c> resolves any of them. Soft-delete and localization query filters
///     still apply, so a deleted record does not resolve.
/// </summary>
public interface IObjectKeyResolver
{
    Task<long?> ResolveIdAsync<TEntity>(Guid objectKey, CancellationToken cancellationToken = default)
        where TEntity : class, IBaseEntity<long>;

    Task<int?> ResolveIntIdAsync<TEntity>(Guid objectKey, CancellationToken cancellationToken = default)
        where TEntity : class, IBaseEntity<int>;
}
