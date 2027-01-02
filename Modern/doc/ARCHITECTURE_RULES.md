# ProstoERP architecture rules

These rules apply to new and migrated .NET features. Use the [project context](AI_CONTEXT.md) to distinguish existing capabilities from planned infrastructure. Apply the sections relevant to the task. Keep changes within the requested feature and phase.

## 1. Solution and dependencies

Use C# and .NET 11 under [Modern](..). Inherit SDK selection from [global.json](../global.json), compiler settings from [Directory.Build.props](../Directory.Build.props) and versions from [Directory.Packages.props](../Directory.Packages.props). Keep nullable analysis and warnings-as-errors enabled. Resolve warnings at their source. Add packages only where a concrete feature needs them.

[Directory.Build.targets](../Directory.Build.targets) enforces direct project references with **PROSTO001**. The following table describes the permitted project families.

| Consumer | Permitted project references |
|---|---|
| Contracts | Contracts.Common for feature contracts |
| Framework | Contracts and Framework |
| Modules | Contracts and Framework |
| Services | Contracts, Framework, Modules and Orchestration.ServiceDefaults |
| Presentations | Contracts, Framework.ApiClient and Orchestration.ServiceDefaults |
| Orchestration | No direct project references under the current rule. AppHost registers runnable resources by path. |

Project names use `ProstoERP.<Layer>.<Name>`. Keep the folder, project file, assembly and root namespace consistent. Avoid cycles and self-references. Do not bypass isolation through linked source files, DLL references, reflection or direct injection of another module's implementation. A reference permitted by the build still needs a clear purpose.

**Review rules** cover business ownership, database access, authorization and HTTP compatibility. PROSTO001 checks project references and PROSTO009 rejects direct AutoMapper package references. Future database and schema checks remain pending.

## 2. Module structure and registration

Extend an existing owner when possible. Introduce a module for a distinct business responsibility. Create only the files and folders needed by the feature.

| Location | Responsibility |
|---|---|
| `Contracts/ProstoERP.Contracts.<Name>` | Shared requests, responses, DTOs, events, enums, identifiers and FluentValidation validators. Keep persistence and workflow execution outside Contracts. |
| `Modules/ProstoERP.Modules.<Name>/Core` | Domain entities, value types and business invariants. |
| `Endpoints` | Minimal API route declarations, parameter binding, filter and authorization registration, service calls and HTTP response delegation. |
| `Services` | Orchestrate validated operations, mapper calls, repositories, transactions and event publication. Keep module-local service interfaces here. |
| `Core/Mapping/MappingProfile.cs` | One MagicMapper profile per module with mappings. Apply the module’s `IMapTo<T>` registrations under R11. |
| `Persistence` | Repositories, Units of Work and procedure adapters. Entity model configuration belongs to the modular provider under R09. |
| `Handlers` and `Jobs` | Event handling and background work with explicit retry and duplicate processing behavior. |
| `Startup.cs` | Module registrations and optional startup configuration. |
| `Framework` | Reusable technical capabilities. Keep HR, CRM and other ERP policies in their owner modules. |

To add a module, include its project in [ProstoERP.slnx](../ProstoERP.slnx) and reference it from the [API project](../Services/ProstoERP.Services.Api/ProstoERP.Services.Api.csproj). Implement a public parameterless `ProstoERP.Modules.<Name>.Startup` using [IModularStartup](../Contracts/ProstoERP.Contracts.Common/Interfaces/IModularStartup.cs). [Module discovery](../Framework/ProstoERP.Framework.Common/Extensions/ModuleExtensions.cs) loads referenced module projects from the runtime manifest in ordinal order. Register services in `ConfigureServices`. Implement [IModularEndpoint](../Contracts/ProstoERP.Contracts.Common/Interfaces/IModularEndpoint.cs) for each business endpoint group. Discovery registers these as singletons and calls `ConfigureEndpoint` once after module startup. Keep endpoint and startup objects stateless. Resolve scoped dependencies per request. Reserve the optional `Configure` hook for module setup such as development diagnostics. Do not map discovered routes a second time. Avoid registration-order dependencies.

Follow the [Content registration](../Modules/ProstoERP.Modules.Content/Startup.cs) and [Information Page endpoint](../Modules/ProstoERP.Modules.Content/Endpoints/InformationPageEndpoint.cs) examples. The [SystemManagement diagnostic route](../Modules/ProstoERP.Modules.SystemManagement/Startup.cs) is development-only. Business endpoints require their own authorization and service boundaries. Keep [Program.cs](../Services/ProstoERP.Services.Api/Program.cs) focused on host composition and [AppHost.cs](../Orchestration/ProstoERP.Orchestration.AppHost/AppHost.cs) focused on resources.

Use file-scoped namespaces, PascalCase for public symbols, camelCase for parameters and local variables, and the existing code style around the change. Prefer constructor injection and scoped persistence. Pass cancellation tokens through asynchronous I/O. Avoid blocking async calls and capturing request-scoped services in singletons.

## Mandatory feature rules

Use MOE as the primary reference. Apply R01–R27 in every relevant feature, including changes to existing modules. These are mandatory review checks, including where a build guard exists.

### R01 — MagicMapper

Use the NuGet package [MagicMapper](https://www.nuget.org/packages/MagicMapper/) for every conversion between requests, DTOs, entities, responses and event payloads. Do not reference the separate AutoMapper NuGet package, its extensions or an alternative mapper. MOE's AutoMapper registration is a reference for the registration lifecycle only.

The [NuGet version index](https://api.nuget.org/v3-flatcontainer/magicmapper/index.json) and [14.0.2 manifest](https://api.nuget.org/v3-flatcontainer/magicmapper/14.0.2/magicmapper.nuspec) confirm the package ID and version. The manifest lists a net8.0 dependency group. Phase 2 verified restore, compilation, runtime mapping and SQL projection on net11.0. MagicMapper 14.0.2 supplies AutoMapper.dll, the AutoMapper namespace and AddAutoMapper. These compatibility names belong to the approved package. Verify package identity in the resolved NuGet graph.

Use the owning module’s `Core/Mapping/MappingProfile.cs` and the assembly discovery process in R11. Keep entity references out of Contracts. Explicitly configure differing names, nested objects, nullable values and collection behavior. Exclude server-owned identity, tenant scope, permissions and audit fields from client-driven writes.

### R02 — No manual mapping in services

Keep public DTOs distinct from EF entities, DBML rows and internal persistence types. A service invokes configured MagicMapper mappings. Never construct a request, DTO, entity, response or event by copying properties in a service. This includes object initializers, assignment loops, hand-written LINQ projections and private conversion helpers. Place custom conversions in the mapping configuration. Preserve the existing response envelope and field semantics.

Verify configuration coverage and representative create, update, read and event conversions. Check that updates preserve protected fields and that mappings used in database queries translate correctly without loading the whole dataset.

### R03 — Event-driven synchronization

Each module owns its data and writes. Whenever another module needs that data, the owner publishes events through the shared communication infrastructure. Each consumer maintains a local projection containing only the fields it needs. Use those local records for lookups, filters, validation and reporting.

Do not synchronize through cross-module SQL, foreign DbSets, shared repositories, direct service injection or synchronous polling. A command asking an owner to perform an operation must preserve the owner's authorization and transaction boundary. Commands do not replace synchronization events.

Keep one active owner for background side effects. Before replacing a legacy worker, verify delivery records, retry behavior and restart handling. A queued notification alone does not establish delivery.

### R04 — Register every shared data type

1. Identify the owner and every consumer. Define a new named event in the owner's Contracts project for each newly shared business data type. Reuse its registered event when adding a consumer of that same data.
2. Register the event and publisher with Framework communication infrastructure. Register a handler in every consuming module and explicitly subscribe to each shared event once in the API host using MOE’s `BusFactory.CreateHostBuilder(builder).CreateBusBuilder().SubscribeToEvent<TEvent>()` chain, followed by `Build()`. Register the singleton ESB in the host. Resolve subscriptions from the live application provider and create a fresh dependency injection scope for each handler invocation. Verify that startup actually wires each subscription. A class declaration alone is insufficient.
3. Cover creation, updates, activation, deactivation and deletion as applicable. Include a stable entity ID, scope, event ID, change kind and revision so consumers can reject stale or duplicate deliveries.
4. Coordinate publication with the owner's transaction. Prevent events for rolled-back writes and provide durable recovery for failed delivery. Make local updates idempotent. Define retry, initial synchronization, replay and reconciliation procedures.
5. Verify delivery to every consumer, including duplicates, out-of-order changes and deletion. Confirm that replay cannot revive deleted records or leak data across brands.

SystemManagement owns Brand, UserType, PublishMode and Audience. Its [startup](../Modules/ProstoERP.Modules.SystemManagement/Startup.cs) registers four typed publishers. [Content](../Modules/ProstoERP.Modules.Content/Startup.cs) registers a handler for each event. It stores its own lookup projections and references them through local foreign keys. The [API host](../Services/ProstoERP.Services.Api/Program.cs) subscribes to all four events. When adding another module that needs an already shared entity, register its local handler in that module and reuse the existing host subscription. Replay the owner snapshots to initialize that consumer.

### R05 — React MVVM and Framework HTTP clients

Use React with TypeScript and separate Model, View and ViewModel responsibilities. Models define typed data. Views render state and forward user actions. ViewModels own UI state, commands, loading, errors and coordination with frontend services.

Follow the MOE portal request path.

```text
React View → ViewModel → frontend service → shared HTTP client
→ same-portal ASP.NET controller → typed Framework.ApiClient (Refit)
→ API endpoint → module service → Unit of Work
```

Keep transport code out of views and ViewModels. Use the shared frontend HTTP client for portal calls and registered Framework clients for backend calls. Centralize headers, authentication, cancellation and error handling. Do not bypass the portal with direct browser calls to ERP services or create ad hoc HttpClient instances in controllers.

### R06 — DataGridRequest and persistence

Use one shared `DataGridRequest` from Contracts.Common for every collection listing, grid, search, filter, sort, paging and export API. Follow MOE's fields `PageIndex` (default 1), `PageSize` (default 10), `Filter`, `Sort`, `Search` and `UiCulture`. Use a shared paged result with rows and the filtered total for paged operations. Single-record lookups and commands retain their own request contracts.

- Each persistent module provides a write Unit of Work and a read-only Unit of Work with their respective repositories and DbContexts. Use the read-only path for queries and exports. Mutations and transactionally consistent checks use the write path.
- Pass the grid request through the service to the shared repository implementation. Apply authorized scope first, then supported filters and search. Count before pagination, sort deterministically with a stable tie-breaker and page in the database. Validate allowed fields and page bounds through Contracts.
- Reuse the same authorization, filter and sort rules for exports. Preserve the operation's export scope and culture. Do not reimplement paging, sorting or filtering in individual services or expose DbContext to them.
- Where a legacy API has a different wire format, adapt it at the HTTP boundary through MagicMapper. Preserve existing query names, defaults and response shape. Do not silently break existing clients.

### R07 — One declared type per file

Declare exactly one type per hand-written C# file that defines a type. This includes classes, records, structs, interfaces, enums, validators, profiles, events and handlers. Use a matching filename such as `CreateEmployeeRequest.cs` and `CreateEmployeeRequestValidator.cs`. Do not nest helper classes or bundle multiple declarations in one source file. Top-level host entry points and generated outputs remain separate.

### R08 — FluentValidation in Contracts

Place each `AbstractValidator<TRequest>` in the owning Contracts project's feature-specific `Validators/` directory. Put required fields, formats, ranges, cross-field rules and request eligibility checks there. Register validators from Contracts assemblies and execute them asynchronously in a shared endpoint filter or pipeline before invoking the service. Return the operation's established validation errors. Do not invoke the service on failure.

Services must not contain manual validation branches, repeat validator rules or invoke validators directly. For checks needing persisted state, supply narrowly scoped read abstractions backed by the owner's persistence layer. Keep Contracts free of DbContext, SQL and module implementation references.

Enforce authenticated identity, authorization and resource scope on the server. Keep concurrency guarantees, uniqueness constraints and transactional invariants in the domain and database. A successful request validation cannot guarantee that persisted state will remain unchanged until commit.

### R09 — Modular entities and soft deletion

Every persisted entity in a module implements the following interfaces, directly or through a base type. MOE calls its modular entity interface `IModularEntityProvider`. Use that name consistently.

| Interface | Required behavior |
|---|---|
| `ISoftDelete` | Expose `bool IsDeleted`. Normal deletes set this flag. Exclude deleted rows from ordinary reads and writes. |
| `IModularEntityProvider` | Implement `Configure(ModelBuilder modelBuilder)` to declare the owning schema, table, keys, indexes, constraints and relationships. Keep database execution in Persistence. |
| `IMapTo<TResponse>` | Supply the entity’s `Mapping(Profile profile)` declarations for its actual contracts. Keep entity references out of Contracts. |

Interface ownership follows both MOE and JordanChangeMakers:

| Namespace | Interfaces |
|---|---|
| `ProstoERP.Framework.Data.Core.Interfaces` | `IBaseEntity`, `IBaseEntity<TKey>`, `ISoftDelete`, `ILocalization`, `IDeleteLocalization` |
| `ProstoERP.Contracts.Common.Interfaces` | `IModularEntityProvider`, `IMapTo<T>`, `IModularStartup`, `IModularEndpoint`, `IEvent`, `IDetails`, `IOrder` |

Import these namespaces explicitly where needed. Keep persistence interfaces in Framework.Data and reuse the Common modular and mapping interfaces. Keep one declaration per file under R07. Follow MOE’s `IDetails` for localized name and locale fields. Use `IOrder` for order contracts with a serial number and process instance ID. Lookup parents declare the standard entity interfaces directly. Shared lookup operations receive the concrete details navigation, search predicate and activation operation.

Use MOE’s `IBaseEntity<TKey>` pattern for primary entities with a single key and common audit fields. Preserve existing key types and audit semantics during migration. A DTO, transport envelope or stored-procedure result alone is not a persisted entity.

Discover concrete providers in each registered module assembly. Apply each provider's `Configure` exactly once during model creation in both `ProstoERPDbContext` and `ProstoERPReadOnlyDbContext`. Do not maintain a separate hand-written list of entity types in the API or register the same configuration twice. Apply global filters after configuring the entities. Compose soft deletion, locale selection and applicable ownership constraints so one filter cannot replace another. Retain read-only protections.

#### Entity structure and EF configuration

- Group each aggregate under `Core/Entities/<Name>Entity/`. Use one public, parameterless, concrete type per file. Keep EF configuration in the entity’s `Configure` method and its MagicMapper definitions in `Mapping`. Register each relationship once. The [Information Page entities](../Modules/ProstoERP.Modules.Content/Core/Entities/InformationPageEntity) are the Modern example.
- Use [ModulesSchemaConstants](../Contracts/ProstoERP.Contracts.Common/Constants/ModulesSchemaConstants.cs) for module schema names. Declare table names, identity strategy, unique object keys, primary and foreign keys, indexes, lengths, nullability, timestamp precision, constraints and concurrency tokens explicitly where relevant. Preserve source IDs, audit actors and UTC semantics across conversions. Document any planned schema differences.
- Apply R09 to persisted association rows too. Key a unique assignment by parent ID and assigned ID. Keep foreign keys and navigations within the owner module. Use stable external IDs as keys of local projections synchronized under R03 and R04. Map foreign keys and navigations to these local records. Stored assignments alone do not determine effective permissions.
- Configure restrictive delete behavior for soft-deleted aggregates. Set `IsDeleted` for normal deletes and restore the existing composite-key row when reassigning it. EF query filters control reads. They do not turn `Remove` into an update. Protect child queries with a separate named parent filter so deleted parents hide their details and assignments even when queried directly.
- A target model may be reviewed offline before tables exist. Keep it separate from active legacy readers and wire contracts. Confirm both context models, mapping configuration, generated query SQL and filter composition without opening a connection. Entity modeling alone does not authorize migrations, database changes or switching a live repository.

### R10 — Localized names and descriptions

Whenever an entity has a name or description string, store that text in the owning module’s separate details table. Treat user-visible titles, summaries and rich text as localized content. Keep language-independent values on the parent. Use one row per locale even when only one translation exists. Avoid language-suffixed columns in new schemas. Preserve legacy response names through mapping.

Follow MOE’s `Area` and `AreaDetail` structure, using the singular interface name `ILocalization`. For example:

| Type and table | Contents |
|---|---|
| `Area` → `Areas` | `Id`, common audit fields, `IsActive`, `IsDeleted` and the `AreaDetails` collection navigation. |
| `AreaDetail` → `AreaDetails` | `AreaId` foreign key, required `Locale`, `Name`, `Description` when used, `IsDeleted` and the parent navigation. |

- The detail entity implements `ILocalization` in addition to R09. MOE’s example uses the parent lifecycle. ProstoERP also requires soft deletion on persisted detail rows.
- Configure the one-to-many relationship and composite key `(AreaId, Locale)`. Trim and lowercase locale codes consistently before comparison and storage. Prevent duplicate locales per parent. Match updates by normalized locale and handle restoration without inserting a duplicate key.
- Apply the request locale to ordinary queries in both contexts. Keep details of deleted parents hidden. For an authorized multilingual editor, synchronization operation or legacy bilingual response, explicitly select the required locales while preserving deletion and access restrictions.
- Use Contracts validators for translation requirements. Include the relevant translations in registered synchronization events when consumers need them. Map detail collections through MagicMapper. Keep one declared type per file.
- For existing bilingual tables, document the translation backfill, reconciliation and rollback plan before changing schema. Preserve existing SQL and external fields until the migration is approved and verified.

For example, `InformationPageDetail` holds `Title`, `Summary` and `Details`, keyed by `(InformationPageId, Locale)`. For an authorized bilingual read, disable only the named `ILocalization` filter when necessary. Retain `ISoftDelete`, `ActiveParent` and all access restrictions. Never infer authorization from the request locale.

### R11 — Module-owned MagicMapper profile

Follow MOE’s `MOE.Modules.SystemManager/Core/Mapping/MappingProfile.cs` pattern with ProstoERP’s MagicMapper package. Keep one public `MappingProfile : Profile` in `Modules/ProstoERP.Modules.<Name>/Core/Mapping/MappingProfile.cs` for each module that owns mappings.

1. The composition root supplies registered module assemblies to MagicMapper. Each module profile calls `ApplyMappingsFromAssembly(typeof(MappingProfile).Assembly)` in its constructor.
2. Scan that module’s assembly for concrete `IMapTo<>` implementations. Ensure participating types are discoverable and constructible. MOE uses exported types and parameterless construction. Invoke each applicable `Mapping(Profile)` once, including default interface mappings when applicable. Surface missing or ambiguous registrations during verification.
3. Declare request, entity, detail, response and event maps with their owning type. Keep any compatibility-only maps in the owning module profile. Do not create one profile per feature, register duplicate maps, scan other modules from a profile or copy properties in services.
4. Use reverse maps only where both directions are intended. Protect IDs, audit fields, deletion state, authorization scope and parent keys from client writes. Verify configuration validity, locale-aware collection updates and database projection translation.

**Verification.** Inspect both EF models for the expected tables, composite keys and filters. Check Arabic and English reads, deleted parents and details, duplicate locales, protected fields and mapping discovery. These are review requirements. The current build guards do not enforce R09–R12. The [database guide](DATABASE.md) describes the earlier foundation. R09–R11 govern entity configuration and profile placement going forward.

### R12 — Resource messages and request language

- Translate every user-facing message, including success, error, authentication, validation, notification, template and UI text. Use matching Arabic and English resource keys with identical format placeholders. Shared messages belong in [SharedResource.resx](../Contracts/ProstoERP.Contracts.Common/Resources/Shared/SharedResource.resx) (English) and [SharedResource.ar.resx](../Contracts/ProstoERP.Contracts.Common/Resources/Shared/SharedResource.ar.resx). Keep feature-specific messages with their owner.
- Resolve text when the operation runs. Use `.WithMessage(_ => SharedResource.Key)` in Contracts validators. Keep literals, language branches and manual header parsing out of services, endpoints and validators. Never return internal logs or exception text. Preserve machine codes, field names, HTTP status and legacy bilingual payloads.
- Follow MOE, SDVM and JordanChangeMakers. Run request localization before exception handling, rate limiting, authentication, validation and endpoints. [The provider](../Framework/ProstoERP.Framework.Common/Api/AcceptedLanguageHeaderRequestCultureProvider.cs) chooses the highest-quality supported language from `Accept-Language`, normalizes regional tags to `ar` or `en`, ignores zero-quality entries and defaults to Arabic. Cookies and query parameters cannot override it. Set both request cultures, return `Content-Language` and vary cached responses by `Accept-Language`.
- Both EF contexts use the selected locale for ordinary detail queries. Preserve access and deletion filters when selecting other locales. The React client sends the selected language and Framework HTTP clients forward it. For background messages use the recipient's locale explicitly. Never set a process-wide culture to serve one request.
- Verify key and placeholder parity, both languages, regional tags, quality weights, unsupported and missing headers, stable codes and concurrent requests. Exclude Sanad, ministry-specific code and government integrations from all Framework imports.

### R13 — Service configuration

- Follow the service-level configuration layout of MOE and JordanChangeMakers. Keep a tracked `appsettings.json` beside each API service’s `Program.cs`. Include logging, allowed hosts and safe defaults for that service. Use `appsettings.Development.json` for shareable development overrides. See the [API defaults](../Services/ProstoERP.Services.Api/appsettings.json).
- Each persistent service declares separate write and read-only keys under `ConnectionStrings`. Leave committed values blank. Resolve through `GetConnectionString` with the correct context name. Keep database configuration lazy so process health and diagnostics work offline. Fail on first use of a missing connection. Never fall back to a legacy connection or apply migrations on startup.
- Keep workstation values in an optional, Git-ignored `appsettings.Local.json` loaded only in Development. Exclude it from build and publish output. Use environment variables or a deployment secret provider for credentials. Never put secrets in tracked files, logs, command lines or examples. Do not copy reference project credentials, service addresses or government integrations.
- For the API, apply base JSON, environment-specific JSON, optional development-local JSON, environment variables and command-line arguments in increasing priority. Use double underscores for nested environment keys. Configure the API process itself when running through Aspire.
- Bind application sections to strongly typed options at the composition root. Inject `IOptions<T>` for startup values. Validate required fields and ranges at startup, with conditional validation for optional providers. Keep configuration validation separate from FluentValidation request rules. Never expose configuration errors as user messages.
- Settings alone do not activate an integration. Register each provider explicitly within its approved scope. Preserve HTTPS and authentication defaults. Verify startup with blank connection strings, invalid options, override precedence, production isolation and exclusion of local settings from publish output.

### R14 — Standard service responses

Return [BaseResponse<T>](../Contracts/ProstoERP.Contracts.Common/Contracts/Base/BaseResponse.cs) from each modern business service operation. Use a Contracts response for the payload. Return a successful empty collection for an authorized query with no matches. Use resources for user-facing failures. Keep HTTP status selection, headers and transport envelopes in the API. Repositories return typed data and propagate exceptions. Throw on transactional failure so the Unit of Work can roll back before an error response is built.

### R15 — Collection requests and results

Modern list operations accept `DataGridRequest` or a derived request with its own Contracts validator. Return `BaseResponse<PagedResult<TResponse>>`. The `Result` contains the requested page and `TotalCount` counts all authorized matches before paging. Validate field names, operators, JSON value types, page bounds and search support before service invocation. Keep actor and access information separate from caller-controlled fields. Follow R06 for unpaged exports and R18 for compatibility routes.

### R16 — Generic repositories and Units of Work

Expose [IReadOnlyRepository<TEntity>](../Framework/ProstoERP.Framework.Data/Persistence/Interfaces/IReadOnlyRepository.cs) on the owning read-only Unit of Work and [IBaseRepository<TEntity>](../Framework/ProstoERP.Framework.Data/Persistence/Interfaces/IBaseRepository.cs) on the write Unit of Work. Share one scoped context per Unit of Work. Use no-tracking reads for lists and exports. Load an authorized tracked entity before changing or soft-deleting it. Preserve original concurrency values. Keep commits and transaction boundaries in the write Unit of Work. Reserve specialized persistence adapters for behavior such as multi-result stored procedures.

### R17 — MOE query composition and execution

1. Follow [InformationPageService](../Modules/ProstoERP.Modules.Content/Services/InformationPage/InformationPageService.cs). In the service method, combine the required authorization predicate with optional search using AND. Search the relevant localized details. Keep verified membership separate from client input and sample the clock once for time-based access.
2. Pass `predicate`, the validated `DataGridRequest` or its feature subtype, `orderBy`, `includes`, `projection` and the cancellation token directly to [GetByIncludePagedResult](../Framework/ProstoERP.Framework.Data/Persistence/Repositories/ReadOnlyBaseRepository.cs). Use a deterministic default order ending in a unique key. Include the navigations required by the projection. Use `projection: entity => mapper.Map<TResponse>(entity)` with MagicMapper. Keep field dictionaries, grid configuration objects and query execution out of services.
3. Contracts validators allow only supported fields, operators, directions and value types. The [Framework query helpers](../Framework/ProstoERP.Framework.Data/Utilities/QueryableUtilities.cs) resolve mapped scalar fields and unambiguous localized text fields. Reject unsupported names and arbitrary navigation paths. When client sorting is present, respect its priority and add missing primary keys for stable paging.
4. Repositories apply the predicate and filters before counting, order and page in SQL, then apply the supplied projection. A MagicMapper method call runs on the selected rows. The repository uses `ProjectTo<TResponse>` when no explicit projection is supplied. Preserve EF deletion and locale filters. Use the same predicate, filters, ordering and projection for unpaged exports. Reserve tracked pages for operations requiring the write transaction. Verify SQL translation, filtered totals, page boundaries, localized search and denied cases.

### R18 — Legacy compatibility adapters

Isolate legacy-only reads in named adapters. Preserve the original route, method, authenticated identity, permission checks, result sets, order, casing, nulls, errors and session behavior. Use MagicMapper for conversions and the shared repository or procedure adapter through the owning Unit of Work. Keep the full authorized list on unpaged legacy routes. Never substitute the first page or expose a target schema before its data and authorization paths have been verified. Document both paths and the outstanding cutover checks in the feature guide.

### R19 — Table-backed enums and conversions

- Define every enum in its owning module’s Contracts project. Use one type per file and assign explicit, permanent integer values. Preserve existing IDs and wire codes. Never renumber or reuse a retired ID.
- Model one lookup table per enum with one stable key per member. Use R09–R11 for modular configuration, mappings, lifecycle and localized display details. Store foreign keys on business entities. Keep order and schedule invariants separate from lookup membership.
- Provide checked extension methods in both directions between the enum and its table ID. Provide both code conversions for existing string contracts. Reject unknown values. Use the extensions in mapping profiles and predicates. Avoid numeric literals, string comparisons and unchecked casts in services.
- Use owner events and consumer-local lookup tables under R03–R04 whenever another module needs these rows. Avoid cross-schema relationships and independent consumer seeds. Verify round trips, row coverage and replay before cutover.
- [PublishMode and Audience](../Contracts/ProstoERP.Contracts.SystemManagement/Enums) belong to SystemManagement. The shared grid contract owns the technical SortDirection and OperatorFilter enums in Contracts.Common. SystemManagement catalogs their existing IDs. Query processing continues to use the shared contract with no runtime database dependency.

### R20 — Explicit lookup entities

Group lookup entities under `Core/Entities/<PluralName>`. Declare `IBaseEntity<TKey>`, `ISoftDelete`, `IModularEntityProvider` and `IMapTo<TResponse>` on each parent. Use an explicit detail type with `IDetails`, `ILocalization`, `ISoftDelete`, a parent key, normalized locale and a unique composite key. Keep EF configuration in each provider. Use restrictive local foreign keys and named soft-delete, parent and locale filters.

Give editable owner rows generated IDs. Reserve all legacy IDs, including retired IDs, before allocating new values. Replicas and fixed catalogs use owner-assigned IDs. Keep publication tracking in Persistence. Do not introduce a common mapped entity hierarchy for unrelated tables.

### R21 — Lookup contracts

Use `Contracts/Lookup/<PluralName>` for each catalog. Define a concrete response containing its key, object key, activation flag, localized display name, details and relevant catalog fields. Editable catalogs also own a request, a detail request and a validator. Validate all translations before invoking services. The current bilingual editors require a single nonblank name of at most 250 characters for each of ar and en.

Use the route object key for mutations. Exclude IDs, actor, audit fields, lifecycle flags, event state and parent keys from request binding. Keep fixed catalogs read-only. Keep message text in bilingual resources.

### R22 — Shared lookup interfaces and results

Use [IReadOnlyLookupService](../Framework/ProstoERP.Framework.Common/Services/Interfaces/IReadOnlyLookupService.cs) for paged lists and object-key reads. Extend [ILookupService](../Framework/ProstoERP.Framework.Common/Services/Interfaces/ILookupService.cs) for create, update, soft delete, activation and deactivation. Return `BaseResponse<T>` and use R15–R17 for paging.

Reuse [LookupItemResult, LookupDetailsResult and LookupTreeResult](../Contracts/ProstoERP.Contracts.Common/Contracts/Results/Lookups) for selections, translations and hierarchies. Keep full management responses specific to each catalog.

### R23 — Enum keys and localization

Apply R19 to both business enums and technical grid catalogs. Use the enum type in the owning entity key, local projections and dependent foreign keys. Persist numeric values with checked conversion extensions. Provide `ToGuid`, throwing and try-style reverse conversions, and preserve all existing wire codes and GUIDs.

Generate the owner rows from enum members. Give every member a unique code and two localized detail rows. Check member coverage, unknown value rejection and round trips. Consumer tables receive events. Never seed them separately.

### R24 — Lookup mapping

Use the module profile and entity mapping discovery under R11. Select the display name using the request UI culture. Include all translations for an authorized editor or synchronization operation. Merge translated changes into tracked rows by normalized locale, including restoration of retired rows. Protect parent identity and audit fields. Do not clear and recreate tracked collections or construct responses in services.

### R25 — Publishing lookup events

Place each event and detail event in its own file under the owner’s `Events/Lookup`. Register each shared catalog and publisher. Include stable identity, scope, activation, deletion, revision, event ID, relevant catalog fields and localized details. Increment the owner revision for translation-only edits too.

Commit the pending revision with the change. Use `IESBClient.ProduceAsync` and acknowledge only after every handler succeeds for that revision. The internal `ScopedEsbClient` uses MOE’s explicit host subscriptions with awaited delivery so handler failures propagate to the pending-revision publisher. The existing in-memory queue is available for workloads with suitable delivery requirements. Preserve pending work on failure. Retry in a fresh scope or on a later owner commit. Follow [lookup synchronization](INFORMATION_PAGES.md#lookup-synchronization) for initial sync and reconciliation. Registration alone must never access the database.

### R26 — Consumer lookup handlers

Use `Handlers/SystemManagement/Lookup` in each consumer. Each handler implements the relevant `IEventHandler<TEvent>` through a typed registration. Use the consumer’s scoped Unit of Work, MagicMapper and local repositories. Never access the owner’s tables. Only the synchronization path may load deleted parent records to match tombstones. Reject identity conflicts and ignore duplicate or older revisions. Load all locales and commit the local aggregate once.

### R27 — Lookup services and endpoints

Keep implementations in `Services/Lookup`, their interfaces in `Services/Lookup/Interfaces` and modular routes in `Endpoints/Lookup`. Use scoped dependencies and stateless endpoints. Endpoint files contain only route registration, binding, filter registration and delegation to a service and HTTP response helper. Put permission evaluation in reusable authorization filters, request validation in Contracts and workflow logic in services. Keep data access in repositories and Units of Work. Separate read-only and write repositories. Validate before calling services and authorize before resolving database-backed services.

[SystemManagement routes](../Modules/ProstoERP.Modules.SystemManagement/Endpoints/Lookup/LookupEndpoints.cs) use `/SystemManagementApi/{catalog}`. Require a server-authenticated Portal identity with a name identifier and the matching global `SystemManagement.{catalog}.Read` or `.Write` permission. Never derive authorization from headers, submitted IDs or mobile sessions. The host has no portal sign-in provider yet. Leave these routes closed until the trusted identity, scope and database rollout are verified. Fixed enum catalogs expose only reads.

## 3. Database and transactions

Follow the [database guide](DATABASE.md) for the current EF Core foundation. Schema mapping and live database verification remain pending.

1. Inventory existing objects, procedure signatures, parameter types, result sets, constraints, locks and callers before changing storage. The same object may serve Web Forms and API traffic.
2. Start with the current SQL Server schema and compatible procedures. Encapsulate shared legacy queries in a named persistence adapter with a recorded owner and scope. Keep existing cross-table transactions intact until equivalent behavior is demonstrated.
3. Restrict DbContext, SQL commands, connection management and procedure execution to Persistence or shared technical data infrastructure. Use parameterized commands. Keep read-only queries separate from writes and use no-tracking reads where appropriate.
4. Preserve isolation levels, application locks, snapshots, audit rows, affected-row checks and retry semantics. HR submission must retain its per-applicant submission key, payload and file checks, routing snapshot and independent final approval.
5. Prepare schema changes separately from applying them. Record prerequisites, data impact, rollback and verification. Never blindly replay historical, retirement, demo or seed scripts. Avoid automatic schema changes on startup. Use synthetic or approved non-production data for verification.
6. Introduce new schema ownership incrementally. Keep one authoritative writer during cutover. Do not run parallel writes or replay real submissions to compare implementations.

## 4. HTTP, identity and permissions

- Preserve existing HTTP methods, routes, parameter sources, required query values, status codes, response envelopes, field casing, ordering, empty values and error codes unless the task explicitly changes the contract. Check JSON defaults before exposing legacy PascalCase payloads through Minimal APIs.
- Keep employee, customer, integration and portal identities separate. Resolve the actor from the authenticated session and validate role, brand, branch, department and resource ownership on the server. Treat client-supplied identity and scope as untrusted.
- Check permissions for reads, mutations, lookups, exports, previews and file downloads. Test allowed and denied cases, including another brand and another account. Preserve file path protection and legacy attachment readability.
- Keep retired feedback routes returning HTTP 410 with `FEEDBACK_MOVED`. For the circular list and correspondence options, preserve the observed distinction between missing employeeNumber and missing credentials. See [observed results](../../docs/architecture/phase-0/behavior.md).
- Log actionable failures without tokens, credentials, personal records, connection strings or attachment contents. Keep Swagger, OpenAPI and development diagnostics inside the development environment. Keep secrets out of source control.
- Preserve Arabic and English content, RTL/LTR behavior and existing permission-aware workflows. Apply the [CMS instructions](../AGENTS.md) when changing UI. New presentation code should use typed API clients and shared contracts.

## 5. Completing a task

| Change | Verification |
|---|---|
| Documentation | Check relative links, examples and consistency with the current implementation. |
| Project, package or C# changes | From Modern, run `dotnet build ProstoERP.slnx -c Release` and inspect warnings. For module changes confirm discovery, DI and route registration. |
| Host or orchestration | Use the [run guide](../README.md). Verify API health through Aspire and the environment restrictions on diagnostics. Shut down verification processes. |
| Feature review | Check R01–R27 where applicable. Confirm modular entity registration in both contexts, localization and deletion behavior, module profile discovery, validators, events, file boundaries, grid ownership and the portal request path. |
| Existing business behavior | Compare legacy and new responses, denied cases, database side effects, audit history, files and notifications as relevant. Use existing checks and isolated fixtures. Do not create test projects. |
| Database work | Review generated SQL and rollback. Verify on an approved isolated database within the requested scope. Report any unverified database behavior. |
| Portal work | Use the [screen quality gates](../../docs/enterprise-cms/patterns.md) and check the actual affected screens when available. |

Review the final diff and untracked files. Preserve unrelated work. Report implementation, evidence, skipped checks and remaining risks separately. A successful build establishes compilation. Runtime parity requires observed results. Legacy removal requires verified migration and explicit user approval.
