# Phase 0 | ProstoERP migration baseline

**Source baseline captured. Runtime parity remains open.** Scope covers the .NET solution, its Web Forms portal, database dependencies and integration boundaries. No application change or data migration belongs to this phase.

## Starting point

The branch `architecture-migrations` starts at `70127d564d88ad6a0a765fc394f055ae08b5b706`. Local and remote main matched after fetching. Only files tracked at that revision are inputs to the inventory. Untracked local configuration, artifacts and old build directories are excluded.

[ERP_Prosto.sln](../../../ERP_Prosto.sln) builds a VB Web Forms portal and C# Web API 2 application on .NET Framework 4.8, both using the VB 4.7.2 class library. The portal calls the database independently of the API. Migrating controllers alone would leave a second path for writes, approvals and authorization decisions.

### Branch comparison

The merge base with `api-implement` is `78ab8a8`. Main added `c899405` (ERP features and API changes) and `70127d5` (Windows setup). The other tip, `5f70403`, has eight commits outside main. Review `66733b0` (layer separation), `3174f57` (merge) and `5f70403` (authentication and Swagger) per feature.

| Candidate | Decision for the new solution | Evidence required |
|---|---|---|
| Contracts, application interfaces, request adapters | Compare against actual main response bodies, upload handling and error codes | Golden request and response fixtures for each migrated endpoint |
| Infrastructure.Mobile and VB infrastructure | Use as references for the first SQL adapters | Match SQL parameter types, transaction scope, result sets and file access |
| Aspire and development scripts | Review configuration and project discovery before reuse | Isolated startup with synthetic data and disabled outbound delivery |
| Authentication, device APIs and Swagger | Keep separate from the baseline until behavior agrees | Test existing employee, integration and customer identities independently |
| Local replacement Encryptor | Exclude from production compatibility assumptions | The other branch's README explicitly limits it to development |
| Feedback and learning code | Compare against current SupportDesk and Academy implementations | Preserve the verified 410 responses and distinguish current features from retired SQL |

Do not merge the older branch wholesale. Database path casing also differs between trees. Review renames before interpreting file counts.

## Evidence index

| File | Coverage | How to use it |
|---|---:|---|
| [routes.csv](routes.csv) | 39 attribute templates and 9 conventional candidates | Start with controller, action and filter. Each multi-verb template occupies one row. MVC aliases and optional parameters need IIS checks. |
| [portal.csv](portal.csv) | 155 ASPX, 8 ASHX, 10 ASCX and 2 master pages | Follow inherited classes and handlers as well as code-behind. Eleven TestPages entries need a deployment decision. |
| [scripts.csv](scripts.csv) | 172 SQL files | Source and proposed owner. This list does not prescribe execution order. |
| [ddl.csv](ddl.csv) | 1,031 DDL matches | Find declarations, alterations and removals by source line. Repeated definitions, strings and comments may appear. |
| [references.csv](references.csv) | 2,526 file/object pairs | First explicit dbo reference per file, including historical and test scripts. |
| [dbml.csv](dbml.csv) and [dbml-calls.csv](dbml-calls.csv) | 144 function mappings and 175 possible call sites | Trace generated methods back to procedures. Name matches require manual confirmation. |
| [test-assets.csv](test-assets.csv) | 100 test-named assets | Includes scripts, examples and browser harnesses. These are candidates, not passing test results. |
| [Behavior and permissions](behavior.md) | 17 proposed owners | Expected outcomes, exceptions and tests to capture before moving each feature. |

The inventory is a source index. Names and local access terms suggest ownership and controls. Inherited permissions, dynamic SQL, unqualified statements, database-only objects, nested AJAX operations, IIS rewrites and deployed settings need separate verification. The absence of a local access term does not imply anonymous access.

## Reproduction and results

Run from the repository root with Python 3.9+ and Git.

```sh
python3 docs/architecture/phase-0/inventory.py --check
```

The script reads the pinned Git archive, compares every CSV and checks selected source invariants. Use `--write` only to regenerate these eight files from that same revision. It does not measure later implementation parity.

**Legacy build passed with eight warnings.** A clean temporary export of the pinned tree used the existing NuGet packages directory and copies of the six tracked configuration examples described by the [setup guide](../../../README.md). Mono MSBuild 16.10.1 compiled the three Debug assemblies. Four reference warnings concerned PresentationCore, PresentationFramework and System.Web.Entity (twice). The other warnings were BC42104 in ActiveDirectorySearcher, BC42324 in Academy Tracking and two BC42301 comments in EditUsers. No real credentials or database were required. Windows/IIS, a clean package restore and Web Forms rendering remain unverified.

**33 in-memory HTTP checks passed** against that build. [RouteSmoke.cs](RouteSmoke.cs) uses WebApiConfig with HttpServer and no network listener. It exercises five retired paths across five verbs, six unauthenticated requests and two missing-parameter cases. Run only in a disposable baseline build. From its root, with this folder copied into the export, use:

```sh
msbuild ERP_Prosto.sln /t:Build /p:Configuration=Debug /v:minimal
cd Prosto_ERP_API/bin
mcs -r:System.Net.Http -r:System.Web.Http.dll -r:Newtonsoft.Json.dll -r:Prosto_ERP_API.dll ../../docs/architecture/phase-0/RouteSmoke.cs -out:RouteSmoke.exe
mono RouteSmoke.exe
```

## Outstanding Phase 0 gates

1. Build and render on Windows/IIS with isolated configuration. Record actual route aliases, admin and employee menu visibility, direct page requests, handler behavior, Arabic RTL and English LTR.
2. Compare an approved non-production SQL catalog to the index. Inventory tables, views, procedures, triggers, keys, jobs, grants, synonyms and dynamic references. Reconcile the owners of shared dbo objects and record which retirement scripts have actually run.
3. Capture authorized and denied examples with synthetic identities across two brands. Record status, response shape, row changes, audit entries, report totals, files and queued notifications. Keep secrets, tokens, personal data and database backups out of Git.
4. Review each selected legacy harness for writes and external delivery before running it in isolation. Use fake BioTime, mail and storage. Record passing and failing cases separately. Compare the same fixtures on each replacement before switching traffic.
5. Confirm the first Content slice against the matrix. Retain the old route and original SQL for rollback until the results agree. Keep a single writer for each transaction and a single active delivery worker.

No database scripts, existing integration suites, browser scenarios or external integrations were run in this pass.
