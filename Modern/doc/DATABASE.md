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
6. Combine authorization and search in the service predicate. Pass it with the validated request, default ordering, includes and MagicMapper projection to GetByIncludePagedResult or Export. Framework query helpers apply dynamic filters and sorting. Use the typed repositories on the module’s Units of Work under [R14–R18](ARCHITECTURE_RULES.md#mandatory-feature-rules). Use a unique tie-breaker. The shared query counts filtered rows before paging and exports the filtered set without pagination. The current shared page size limit is 200. Preserve existing client contracts when introducing an adapter.
7. Supply MagicMapper profiles from the module and check SQL translation of projections. The separate AutoMapper package is forbidden. No business data crosses a module boundary through these shared contexts. Follow R03 and R04 for new shared data.

## Baseline and verification

The [catalog inspection script](../Databases/InspectLegacyCatalog.sql) contains metadata SELECT statements only. It has not been run. On an approved restored database, compare its results with the [Phase 0 inventories](../../docs/architecture/phase-0/README.md). Reconcile objects, columns, procedure parameters, index order, foreign keys and dependencies. Review dynamic SQL, grants, application locks, external jobs and result-set shapes separately. Metadata visibility depends on the database principal.

Before creating a migration, document the verified database revision, owner of each affected object, compatibility constraints, recovery plan and existing schema differences. Inspect generated SQL before any application. Do not replay historical scripts or create an empty schema from the initial model.

Offline verification covered configuration resolution, model discovery, no-tracking, rejected saves, request validation, mapping and SQL generation with synthetic entities. Actual SQL execution, transaction rollback, stored-procedure result sets, read-only grants and ERP schema parity remain open.

## SystemManagement lookup seeds

The local, Git-ignored `Databases/prosto.bak` was inspected offline. The backup is unnecessary at build time or runtime. The inspection matched the catalog row counts for 119 application tables. It read stored pages directly, without a SQL Server restore or transaction log recovery. Confirm the selection against a recovered copy before applying any schema change.

The [SystemManagement entities](../Modules/ProstoERP.Modules.SystemManagement/Core/Entities) configure the following data with `HasData`. Of 52 source rows in these tables, 40 were selected. Twelve inactive or deleted rows were excluded, including QA records. Each selected ID has an Arabic and an English detail. Labels retain source spelling, with surrounding whitespace trimmed. Missing translations were not invented.

| Legacy source | Owner entity | Included IDs | Count |
|---|---|---|---:|
| Brands | Brand | 29, 113 | 2 |
| Users_Types | UserType | 1–6 | 6 |
| Users_Status | UserStatus | 1–3 | 3 |
| Genders | Gender | 1–2 | 2 |
| Nationalities | Nationality | 1–13 | 13 |
| JobTitle_Items_Types | JobTitleItemType | 4–7 | 4 |
| Shift | Shift | 1–3 | 3 |
| SystemGuideLevels | SystemGuideLevel | 3–7, 58, 59 | 7 |

Preserve source sort orders, regular and Ramadan shift times, and stable generated object keys. Midnight is a valid shift boundary. The guide levels have no lifecycle flags and all seven were included. Level membership and access grants require separate authorization migration. Exclude accounts, audit actors, credentials, attachments and file paths.

Only Brand and UserType currently have Content consumers among these eight catalogs. Seed them at revision 1 with a fixed event ID and published revision 0. Follow [lookup synchronization](INFORMATION_PAGES.md#lookup-synchronization) to populate projections after schema approval. All eight source page-brand links reference included brands. The backup has no explicit page-role links. Keep the legacy access checks.

Branches, branch types and brand restrictions, departments and job titles belong to Organization. Guide category trees depend on brand scope. Leave HR types and workflows, CRM account and contract types and payment methods, support types, correspondence catalogs and learning levels with their respective features. Moving these into a global list could discard scoping or workflow rules.

Before backfill, reconcile existing keys and references to retired IDs. Preserve historical references separately and never enable an inactive assignment to satisfy a foreign key. Review changes to model-managed rows against administrator edits before generating a migration. Keep existing state for rollback. No restore, migration, automatic seeding or replay runs on startup.

### Lookup model review

The eight editable catalogs use generated integer keys with initial values above the observed source IDs, including retired rows. Recheck source identity high-water marks and reseed as needed in a separately approved migration. Preserve imported keys explicitly. PublishMode, Audience, SortDirection and OperatorFilter use fixed enum keys, stable GUIDs and bilingual details. The 14 enum rows and 28 translations are additional to the eight imported catalogs. The technical grid enums stay in Contracts.Common.

The delivery watermark is a persistence-only column with a default of zero. A detail change advances its parent revision. The scoped ESB waits for the consumer Unit of Work before acknowledgment. No database creation, replay or migration occurs at application startup.
