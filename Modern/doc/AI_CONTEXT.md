# ProstoERP project context

Read with [AGENTS.md](../AGENTS.md) and [ARCHITECTURE_RULES.md](ARCHITECTURE_RULES.md). This file describes the project and the migration state. The rules define how to implement changes.

The workspace root is the folder containing `ProstoERP.slnx`. Paths to legacy sources and Phase 0 evidence refer to the parent repository.

## What we are building

ProstoERP is moving from a VB.NET Web Forms portal, C# Web API 2 and a VB LINQ-to-SQL library to a C# .NET 11 modular monolith. Preserve the ERP's behavior, data, authorization, bilingual UI and integrations while replacing one feature at a time. The migration concerns the .NET repository only. Mobile-facing HTTP contracts are part of the backend scope. Flutter is outside it.

| Location | Role |
|---|---|
| [ERP_Prosto.sln](../../ERP_Prosto.sln) | Legacy solution. Portal and API target .NET Framework 4.8. The class library targets 4.7.2. |
| [Portal](../../Portal) and [Portal/AppCode](../../Portal/AppCode) | Web Forms, code-behind, inherited pages, shared helpers, session checks and direct database access. |
| [Prosto_ERP_API](../../Prosto_ERP_API) | Controllers, authentication filters, SQL adapters, integrations and the circular delivery worker. |
| [Prosto_ERP_ClassLibrary](../../Prosto_ERP_ClassLibrary) and [Database](../../Database) | DBML mapping, legacy integration logic, SQL history, retirement scripts and verification assets. |
| [ProstoERP.slnx](../ProstoERP.slnx) | New solution. Open it in Rider and run .NET commands from [Modern](..). |
| [README.md](../README.md) | SDK selection, local Aspire and direct API launch commands, ports and diagnostic routes. |
| [Phase 0 index](../../docs/architecture/phase-0/README.md) | Reproducible inventory of the original source at `70127d5`, branch comparison and outstanding verification. |

The migration branch is `architecture-migrations`. Verify the current checkout before work. The older `api-implement` branch is a source of implementation ideas. Its authentication, feedback and development configuration differ from the main baseline. Compare individual features before reuse. Local `src/`, package caches and build artifacts can contain remnants from other branches.

## Mandatory decisions for every feature

MOE is the primary architecture reference. The ProstoERP decisions below take precedence where MOE differs. See the [implementation rules](ARCHITECTURE_RULES.md#mandatory-feature-rules) for placement and verification. These decisions describe required behavior for future work. They do not indicate that the infrastructure is installed.

| Rule | Decision |
|---|---|
| R01 | Use [MagicMapper](https://www.nuget.org/packages/MagicMapper/) for all conversions between DTOs, entities, requests, responses and events. The separate AutoMapper NuGet package is prohibited. MagicMapper itself supplies the AutoMapper namespace. |
| R02 | Keep mapping definitions outside services. Services invoke the mapper and never copy fields manually. |
| R03 | Synchronize shared business data between modules through events. Consumers read their own local projections. |
| R04 | For every new shared data type, define and register an owner event, register a handler in each consumer, and subscribe once in the API host with `SubscribeToEvent<TEvent>()`. Cover initial sync, changes, deletion and replay. |
| R05 | Use React and TypeScript with MVVM. Route requests through the shared frontend HTTP client, portal controller and typed Framework API client. |
| R06 | Use DataGridRequest for all grid, list, search and export queries. Shared repositories handle query operations via the read-only Unit of Work. Use the write Unit of Work for mutations. |
| R07 | Declare one type per hand-written C# file. Match the file name to the type. |
| R08 | Put FluentValidation validators in the owning Contracts project and run them before the service. Services contain no validation logic. |
| R09 | Every persisted entity implements `ISoftDelete`, `IModularEntityProvider` and `IMapTo<TResponse>`. Use `Framework.Data.Core.Interfaces` for `IBaseEntity<TKey>`, `ISoftDelete` and `ILocalization`. Use `Contracts.Common.Interfaces` for `IModularEntityProvider` and `IMapTo<T>`, matching MOE and JordanChangeMakers. Both EF contexts must discover and apply the module's entity providers and soft-delete filters. |
| R10 | Store localized names and descriptions in a separate `<Entity>Details` table. The `<Entity>Detail` type also implements `ILocalization`. Key each translation by parent ID and normalized locale. |
| R11 | Each module with mappings owns a single `Core/Mapping/MappingProfile.cs`. Discover and apply its `IMapTo<T>` mappings from the module assembly using MagicMapper. |
| R12 | Translate all user-facing messages through Arabic and English resources. Use the request culture chosen by middleware from `Accept-Language`. The fallback is Arabic. |
| R13 | Keep safe defaults in each service’s `appsettings.json`. Bind typed options, validate settings and keep credentials outside Git. |
| R14 | Return `BaseResponse<T>` from modern business services. Keep HTTP formatting and localized transport errors at the API boundary. |
| R15 | Accept `DataGridRequest` or a feature-specific derived request for modern lists. Return `BaseResponse<PagedResult<TResponse>>` with a filtered total. |
| R16 | Expose typed generic repositories through each module’s read-only and write Units of Work. Only the write Unit of Work commits. |
| R17 | Follow MOE’s `GetByIncludePagedResult(predicate, request, orderBy, includes, projection)` pattern. Services combine trusted access and search, supply default order, includes and a MagicMapper projection. Contracts validate grid fields. Framework repositories apply filters, sorting, counting and paging. Keep grid configuration objects and field dictionaries out of services. |
| R18 | Keep incompatible legacy routes behind explicit adapters. Preserve their authorization, full result scope, response shape and side effects until verified cutover. |
| R19 | Define every enum in its owner's Contracts project. Give it a lookup table, stable explicit IDs and checked conversion extensions in both directions. Synchronize shared lookup rows through R03–R04 and use local foreign keys. |
| R20 | Use explicit modular parent and detail entities in the owner. Configure local relationships, stable keys and audit fields. Use Common `IDetails` for named translations and Framework.Data standard persistence interfaces. Reuse Common `IOrder` for order contracts. |
| R21 | Place requests, responses, details and FluentValidation validators in the owning Contracts lookup folder. |
| R22 | Use the Framework lookup service interfaces, shared selection results and a validated DataGridRequest. |
| R23 | Use typed enum keys, checked ID and GUID conversions, stable codes and bilingual owner seeds. |
| R24 | Map requests, entity responses, localized selections and events with MagicMapper. Merge details by locale. |
| R25 | Publish typed bilingual snapshots through IESBClient after commit. Track revisions, acknowledgements and replay. |
| R26 | Register named handlers and use consumer-local repositories and Units of Work for event updates. |
| R27 | Register per-catalog services, validators and modular endpoints with explicit read and write permissions. Endpoints only register routes, bind parameters, attach filters and delegate to services and response helpers. Keep permission evaluation in filters, validation in Contracts and business logic in services. |

MOE's SystemManager `Area`, `AreaDetail` and `MappingProfile` are the reference examples. Follow R09–R11 in [the architecture rules](ARCHITECTURE_RULES.md#mandatory-feature-rules) for new or migrated entities. These rules take precedence over older examples using standalone EF configurations or feature-specific mapper profiles.

## Migration status

| Stage | Evidence and next decision |
|---|---|
| 0 — Baseline | Source inventories and 33 in-memory HTTP checks exist. IIS rendering, the restored SQL catalog and authorized business flows still need comparison. |
| 1 — Foundation | The original foundation comprised six projects. Contracts.Common defines module startup. Framework.Common discovers modules. SystemManagement provides a development diagnostic. Services.Api composes modules. AppHost and ServiceDefaults provide orchestration and observability. Debug, Release and Aspire startup were verified locally. |
| 2 — Database foundation | In progress. [Framework.Data](../Framework/ProstoERP.Framework.Data) adds EF Core SQL Server, read/write and read-only contexts, repository and Unit of Work bases, procedure support and DataGrid processing. See the [database guide](DATABASE.md) for verification and pending catalog work. |
| 3 — First business slice | Paused. The existing [employee Information Pages pilot](INFORMATION_PAGES.md) is a compatibility checkpoint only. Synthetic HTTP and reader checks passed. Database and portal comparisons remain pending. Use IP01–IP07 in the [behavior matrix](../../docs/architecture/phase-0/behavior.md). Confirm the session and brand filters, both result sets, UTC boundaries, role expansion, response ordering and empty result behavior. |
| Later | Migrate remaining domains and portals incrementally. Verify before traffic changes. Complete legacy retirement and move Modern contents to the repository root only after final approval. |

**Configuration.** Start with the API’s [appsettings.json](../Services/ProstoERP.Services.Api/appsettings.json) and [development overrides](../Services/ProstoERP.Services.Api/appsettings.Development.json). For workstation values use the optional ignored `appsettings.Local.json` in Development. Environment variables and command-line arguments take precedence. See [local setup](../README.md#api-configuration) and [database configuration](DATABASE.md#configuration-and-boundaries). The API binds `MobileApiOptions` at startup. HTTPS is required by default and the idle timeout is 480 minutes. The host registers the internal ESB. Queue, external bus and reCAPTCHA settings require their respective providers.

The API registers database access lazily. The Content module uses the legacy employee authentication procedure and read-only page procedure. No database credentials, new ERP tables or delivery worker are included. Health checks currently cover the process. Keep production traffic on existing hosts. Check current code if this summary and the working tree disagree.

**Lookup API.** [SystemManagement](../Modules/ProstoERP.Modules.SystemManagement/Startup.cs) registers eight editable catalogs and four read-only enum catalogs. See [R20–R27](ARCHITECTURE_RULES.md#r20--explicit-lookup-entities) for contracts, routes and permissions. Requests require a trusted Portal principal and a catalog grant. There is no portal sign-in provider in this host yet. The API builds through MOE’s `BusFactory.CreateHostBuilder(builder).CreateBusBuilder()` and subscribes to BrandEvent, UserTypeEvent, PublishModeEvent and AudienceEvent with `SubscribeToEvent<TEvent>()`. The singleton scoped ESB delivers to all registered subscribers in fresh scopes and awaits their completion before the owner acknowledges delivery. External bus settings remain inactive.

**Framework.** The [Framework guide](FRAMEWORK.md) covers the 17 adapted projects and excluded integrations. Keep Sanad and government integrations out of ProstoERP. [Program.cs](../Services/ProstoERP.Services.Api/Program.cs) selects the request language before endpoint filters. Use [SharedResource](../Contracts/ProstoERP.Contracts.Common/Resources/Shared) or the owning project's resources. Keep error codes stable.

SystemManagement owns [eight seeded lookup catalogs](DATABASE.md#systemmanagement-lookup-seeds) with 40 source IDs and 80 localized details. Keep stable IDs and object keys, seed only the owner, and use registered events for consumer projections. The local backup must remain outside version control. The lookup data is model metadata pending schema approval.

Both EF contexts [discover module entity providers](../Framework/ProstoERP.Framework.Data/Contexts/ModelBuilderExtensions.cs) and apply separate soft-delete and locale filters. The [Content profile](../Modules/ProstoERP.Modules.Content/Core/Mapping/MappingProfile.cs) discovers module-local `IMapTo<T>` implementations and owns the compatibility mappings. [InformationPageRow](../Modules/ProstoERP.Modules.Content/Persistence/Legacy/InformationPageRow.cs) represents stored-procedure output. The [Content target model](INFORMATION_PAGES.md#target-ef-model) includes four page entities and four local lookup projections with localized details. SystemManagement owns Brand, UserType, PublishMode and Audience. Its [contracts](../Contracts/ProstoERP.Contracts.SystemManagement) define the business enums and snapshot events. Use the owning Unit of Work for writes and post-commit delivery. See [lookup replay](INFORMATION_PAGES.md#lookup-synchronization) before backfill. Both contexts discover them. The target schema is undeployed and the employee API still uses the existing procedure and bilingual response. Keep Phase 3 paused.

[Module discovery](../Framework/ProstoERP.Framework.Common/Extensions/ModuleExtensions.cs) registers stateless `IModularEndpoint` implementations from referenced modules. See [InformationPageEndpoint](../Modules/ProstoERP.Modules.Content/Endpoints/InformationPageEndpoint.cs) for a session-only employee GET. The [employee exception handler](../Services/ProstoERP.Services.Api/Mobile/EmployeeExceptionHandler.cs) translates failures after authentication into localized mobile responses.

**Information Page queries.** [InformationPageService.GetAllAsync](../Modules/ProstoERP.Modules.Content/Services/InformationPage/InformationPageService.cs) is an internal paged query against the proposed Content model. Its employee scope must come from verified server-side membership. No route exposes it. The existing mobile endpoint uses [LegacyInformationPageAdapter](../Modules/ProstoERP.Modules.Content/Services/InformationPage/LegacyInformationPageAdapter.cs) with the original stored procedure. See [the two query paths](INFORMATION_PAGES.md#modern-paged-query).

## Finding the source of behavior

- For an API operation, start with [routes.csv](../../docs/architecture/phase-0/routes.csv). Inspect routing, filters, required query parameters, action code, SQL and response serialization.
- For portal work, use [portal.csv](../../docs/architecture/phase-0/portal.csv). Trace master pages, inherited rules, AJAX operations, WebMethods, handlers and direct SQL. A portal action may bypass Web API completely.
- For data changes, follow [DBML calls](../../docs/architecture/phase-0/dbml-calls.csv), [SQL references](../../docs/architecture/phase-0/references.csv) and [DDL history](../../docs/architecture/phase-0/ddl.csv). Confirm current definitions against an approved database before relying on historical scripts.
- For verification, use [test assets](../../docs/architecture/phase-0/test-assets.csv) to find existing checks. Review side effects and prerequisites first. Some scripts describe retired functionality.

The [behavior matrix](../../docs/architecture/phase-0/behavior.md) maps 17 proposed owners. Confirm the appropriate owner before adding a project. A folder name alone can mislead. The QR reader resolves CRM records, and current customer guide pages use System Guides despite the older WorkGuide retirement.

## Reference projects

Use MOE first for module isolation, event synchronization, persistence, validation and React portal structure. Consult SDVM and JordanChangeMakers as secondary examples for organization, registration, identity and notifications. ProstoERP owns its business rules, framework version, configuration and public contracts. Do not copy credentials, environment identifiers, connection strings or unrelated dependencies from a reference project.

## Maintaining this context

When a phase lands, update its status and evidence here. Keep startup commands in Modern/README.md, implementation decisions in ARCHITECTURE_RULES.md and the historical snapshot pinned to its original revision. Record later behavior changes separately so future comparisons still have an original baseline.
