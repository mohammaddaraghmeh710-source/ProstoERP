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
| `Endpoints` | Minimal API routes, binding, authorization requirements, input handling and HTTP responses. |
| `Services` | Orchestrate validated operations, mapper calls, repositories, transactions and event publication. Keep module-local service interfaces here. |
| `Mappings` | MagicMapper profiles for the owning module. |
| `Persistence` | EF configurations, repository interfaces and implementations, unit of work and procedure adapters. |
| `Handlers` and `Jobs` | Event handling and background work with explicit retry and duplicate processing behavior. |
| `Startup.cs` | Module registrations and endpoint mapping. |
| `Framework` | Reusable technical capabilities. Keep HR, CRM and other ERP policies in their owner modules. |

To add a module, include its project in [ProstoERP.slnx](../ProstoERP.slnx) and reference it from the [API project](../Services/ProstoERP.Services.Api/ProstoERP.Services.Api.csproj). Implement a public parameterless `ProstoERP.Modules.<Name>.Startup` using [IModularStartup](../Contracts/ProstoERP.Contracts.Common/Interfaces/IModularStartup.cs). [Module discovery](../Framework/ProstoERP.Framework.Common/Extensions/ModuleExtensions.cs) loads referenced module projects from the runtime manifest in ordinal order. Register services in `ConfigureServices` and map endpoint groups in `Configure`. Keep startup objects stateless. Avoid registration-order dependencies.

Follow the [SystemManagement example](../Modules/ProstoERP.Modules.SystemManagement/Startup.cs) for registration. Its diagnostic route is development-only. Business endpoints require their own authorization and service boundaries. Keep [Program.cs](../Services/ProstoERP.Services.Api/Program.cs) focused on host composition and [AppHost.cs](../Orchestration/ProstoERP.Orchestration.AppHost/AppHost.cs) focused on resources.

Use file-scoped namespaces, PascalCase for public symbols, camelCase for parameters and local variables, and the existing code style around the change. Prefer constructor injection and scoped persistence. Pass cancellation tokens through asynchronous I/O. Avoid blocking async calls and capturing request-scoped services in singletons.

## Mandatory feature rules

Use MOE as the primary reference. Apply R01–R08 in every relevant feature, including changes to existing modules. These are mandatory review checks, including where a build guard exists.

### R01 — MagicMapper

Use the NuGet package [MagicMapper](https://www.nuget.org/packages/MagicMapper/) for every conversion between requests, DTOs, entities, responses and event payloads. Do not reference the separate AutoMapper NuGet package, its extensions or an alternative mapper. MOE's AutoMapper registration is a reference for the registration lifecycle only.

The [NuGet version index](https://api.nuget.org/v3-flatcontainer/magicmapper/index.json) and [14.0.2 manifest](https://api.nuget.org/v3-flatcontainer/magicmapper/14.0.2/magicmapper.nuspec) confirm the package ID and version. The manifest lists a net8.0 dependency group. Phase 2 verified restore, compilation, runtime mapping and SQL projection on net11.0. MagicMapper 14.0.2 supplies AutoMapper.dll, the AutoMapper namespace and AddAutoMapper. These compatibility names belong to the approved package. Verify package identity in the resolved NuGet graph.

Define profiles in the owning module's `Mappings/` directory. Register them through the composition root. Keep entity references out of Contracts. Explicitly configure differing names, nested objects, nullable values and collection behavior. Exclude server-owned identity, tenant scope, permissions and audit fields from client-driven writes.

### R02 — No manual mapping in services

Keep public DTOs distinct from EF entities, DBML rows and internal persistence types. A service invokes configured MagicMapper mappings. Never construct a request, DTO, entity, response or event by copying properties in a service. This includes object initializers, assignment loops, hand-written LINQ projections and private conversion helpers. Place custom conversions in the mapping configuration. Preserve the existing response envelope and field semantics.

Verify configuration coverage and representative create, update, read and event conversions. Check that updates preserve protected fields and that mappings used in database queries translate correctly without loading the whole dataset.

### R03 — Event-driven synchronization

Each module owns its data and writes. Whenever another module needs that data, the owner publishes events through the shared communication infrastructure. Each consumer maintains a local projection containing only the fields it needs. Use those local records for lookups, filters, validation and reporting.

Do not synchronize through cross-module SQL, foreign DbSets, shared repositories, direct service injection or synchronous polling. A command asking an owner to perform an operation must preserve the owner's authorization and transaction boundary. Commands do not replace synchronization events.

Keep one active owner for background side effects. Before replacing a legacy worker, verify delivery records, retry behavior and restart handling. A queued notification alone does not establish delivery.

### R04 — Register every shared data type

1. Identify the owner and every consumer. Define a new named event in the owner's Contracts project for each newly shared business data type. Reuse its registered event when adding a consumer of that same data.
2. Register the event and publisher with Framework communication infrastructure. Register a handler in every consuming module and verify that startup actually wires each subscription. A class declaration alone is insufficient.
3. Cover creation, updates, activation, deactivation and deletion as applicable. Include a stable entity ID, scope, event ID, change kind and revision so consumers can reject stale or duplicate deliveries.
4. Coordinate publication with the owner's transaction. Prevent events for rolled-back writes and provide durable recovery for failed delivery. Make local updates idempotent. Define retry, initial synchronization, replay and reconciliation procedures.
5. Verify delivery to every consumer, including duplicates, out-of-order changes and deletion. Confirm that replay cannot revive deleted records or leak data across brands.

For example, Organization owns Brand. It publishes BrandEvent. Employee and Attendance each register their own BrandEventHandler and update their own local brand records. The names illustrate the intended design. These modules have not been provisioned.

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
| Feature review | Check R01–R08 where applicable. Confirm mapper and validator registrations, event delivery, file boundaries, grid ownership and the portal request path. |
| Existing business behavior | Compare legacy and new responses, denied cases, database side effects, audit history, files and notifications as relevant. Use existing checks and isolated fixtures. Do not create test projects. |
| Database work | Review generated SQL and rollback. Verify on an approved isolated database within the requested scope. Report any unverified database behavior. |
| Portal work | Use the [screen quality gates](../../docs/enterprise-cms/patterns.md) and check the actual affected screens when available. |

Review the final diff and untracked files. Preserve unrelated work. Report implementation, evidence, skipped checks and remaining risks separately. A successful build establishes compilation. Runtime parity requires observed results. Legacy removal requires verified migration and explicit user approval.
