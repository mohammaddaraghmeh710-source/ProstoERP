# Phase 2 database foundation

[Framework.Data](../Framework/ProstoERP.Framework.Data) supplies shared persistence for .NET 11. The API can start without SQL Server. Health endpoints currently establish process health only. There is no startup migration, seed, automatic database creation or fallback to a legacy connection.

## Configuration and boundaries

The API [declares both connection keys](../Services/ProstoERP.Services.Api/appsettings.json) with blank values. For approved database checks, use an isolated restored SQL Server database and supply both settings to the **API process** through environment variables or an approved secret provider. In Development, the [local override file](../README.md#api-configuration) also accepts `ConnectionStrings` with keys `ProstoERPDbContext` and `ProstoERPReadOnlyDbContext`. When using Aspire, ensure the API resource receives both values. No credentials belong in source control.

| Environment variable | Scope |
|---|---|
| `ConnectionStrings__ProstoERPDbContext` | Scoped write context. Use a least-privilege identity for approved writes. |
| `ConnectionStrings__ProstoERPReadOnlyDbContext` | Scoped read context. Use a separate identity with read permissions and only explicitly approved read procedures. |

The first access to a missing connection fails with the configuration key. The read context defaults to no tracking and rejects both SaveChanges paths. SQL permissions must also prevent writes through direct commands, bulk updates and mutating procedures. Never grant the read identity write access. Both settings can address the same physical database.

## Adding persistence to an approved module

1. Follow [R09–R12](ARCHITECTURE_RULES.md#mandatory-feature-rules). Implement IModularEntityProvider on each module entity. Both contexts discover these providers, retain existing standalone configurations, and apply independent ISoftDelete and ILocalization filters. Keep locale values normalized to ar or en. Avoid duplicate configurations. Retain existing schema names, keys, types, lengths, concurrency columns and generated values.
2. Derive module-specific repositories and Units of Work from the [shared bases](../Framework/ProstoERP.Framework.Data/Persistence). Expose typed repositories on the module's own interfaces and register scoped implementations in Startup. Keep DbContext and IQueryable inside persistence.
3. Use the write Unit of Work for mutations. ExecuteAsync opens a transaction at the requested isolation level and saves and commits on successful completion. Throw on failure to trigger rollback through disposal. A returned failure object still counts as normal completion. Avoid nested transactions and implicit retries. Preserve legacy application locks and idempotency keys.
4. Wrap stored procedures in module-specific methods with a constant schema-qualified name and typed SqlParameter values. The [adapter](../Framework/ProstoERP.Framework.Data/Persistence/Repositories/StoredProcedure.cs) reuses the current EF transaction. Consume all result sets within the callback using NextResultAsync and the cancellation token. Preserve parameter sizes, null handling and output semantics.
5. For grids, derive the feature request from DataGridRequest. In the feature Contracts validator include DataGridRequestValidator with the permitted field/operator/value combinations, sort names and search policy. Register the concrete IValidator and attach ValidateRequest to the endpoint before dispatch. Preserve established error envelopes when adapting legacy endpoints.
6. Define matching SQL-translatable expressions in GridDefinition. Pass a server-owned predicate to GetByIncludePagedResult or Export. Use the typed repositories on the module’s Units of Work under [R14–R18](ARCHITECTURE_RULES.md#mandatory-feature-rules). Use a unique tie-breaker. The shared query counts filtered rows before paging and exports the filtered set without pagination. The current shared page size limit is 200. Preserve existing client contracts when introducing an adapter.
7. Supply MagicMapper profiles from the module and check SQL translation of projections. The separate AutoMapper package is forbidden. No business data crosses a module boundary through these shared contexts. Follow R03 and R04 for new shared data.

## Baseline and verification

The [catalog inspection script](../Databases/InspectLegacyCatalog.sql) contains metadata SELECT statements only. It has not been run. On an approved restored database, compare its results with the [Phase 0 inventories](../../docs/architecture/phase-0/README.md). Reconcile objects, columns, procedure parameters, index order, foreign keys and dependencies. Review dynamic SQL, grants, application locks, external jobs and result-set shapes separately. Metadata visibility depends on the database principal.

Before creating a migration, document the verified database revision, owner of each affected object, compatibility constraints, recovery plan and existing schema differences. Inspect generated SQL before any application. Do not replay historical scripts or create an empty schema from the initial model.

Offline verification covered configuration resolution, model discovery, no-tracking, rejected saves, request validation, mapping and SQL generation with synthetic entities. Actual SQL execution, transaction rollback, stored-procedure result sets, read-only grants and ERP schema parity remain open.
