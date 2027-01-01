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
| R04 | For every new shared data type, define and register an owner event and register a handler in each consumer. Cover initial sync, changes, deletion and replay. |
| R05 | Use React and TypeScript with MVVM. Route requests through the shared frontend HTTP client, portal controller and typed Framework API client. |
| R06 | Use DataGridRequest for all grid, list, search and export queries. Shared repositories handle query operations via the read-only Unit of Work. Use the write Unit of Work for mutations. |
| R07 | Declare one type per hand-written C# file. Match the file name to the type. |
| R08 | Put FluentValidation validators in the owning Contracts project and run them before the service. Services contain no validation logic. |

## Migration status

| Stage | Evidence and next decision |
|---|---|
| 0 — Baseline | Source inventories and 33 in-memory HTTP checks exist. IIS rendering, the restored SQL catalog and authorized business flows still need comparison. |
| 1 — Foundation | The original foundation comprised six projects. Contracts.Common defines module startup. Framework.Common discovers modules. SystemManagement provides a development diagnostic. Services.Api composes modules. AppHost and ServiceDefaults provide orchestration and observability. Debug, Release and Aspire startup were verified locally. |
| 2 — Database foundation | In progress. [Framework.Data](../Framework/ProstoERP.Framework.Data) adds EF Core SQL Server, read/write and read-only contexts, repository and Unit of Work bases, procedure support and DataGrid processing. See the [database guide](DATABASE.md) for verification and pending catalog work. |
| 3 — First business slice | Proposed pilot is Information Pages. Use IP01–IP07 in the [behavior matrix](../../docs/architecture/phase-0/behavior.md). Confirm the session and brand filters, both result sets, UTC boundaries, role expansion, response ordering and empty result behavior. |
| Later | Migrate remaining domains and portals incrementally. Verify before traffic changes. Complete legacy retirement and move Modern contents to the repository root only after final approval. |

The API registers database access lazily. No database credentials, mapped ERP entities, production authentication, business endpoints or delivery worker are included. Health checks currently cover the process. Keep production traffic on existing hosts. Check current code if this summary and the working tree disagree.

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
