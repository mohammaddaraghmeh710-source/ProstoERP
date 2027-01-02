# ProstoERP on .NET 11

Open [ProstoERP.slnx](ProstoERP.slnx) for the new solution. The existing ERP_Prosto.sln remains the legacy entry point. SDK selection, package management and build rules in this directory apply only to the new projects.

## Project guidance

Start with [AGENTS.md](AGENTS.md), then read the [AI context](doc/AI_CONTEXT.md) and [architecture rules](doc/ARCHITECTURE_RULES.md).

## Local development

Run these commands from Modern. Use a stable .NET 11 SDK at least 11.0.101. The SDK resolver checks the repository's ignored tmp/dotnet11 directory first, then the host installation. When using the repository-local SDK on macOS, set these variables in the current shell so Aspire child processes use it too.

```sh
export DOTNET_ROOT="$PWD/../tmp/dotnet11"
export PATH="$DOTNET_ROOT:$PATH"
```

```sh
dotnet --version
dotnet build ProstoERP.slnx -c Release
ASPIRE_SUPPRESS_CLI_RUN_HOOK=true dotnet run --project Orchestration/ProstoERP.Orchestration.AppHost -c Release --no-build
```

The command runs AppHost directly so the Aspire CLI does not substitute a Debug launch for the Release build. The local HTTP profile uses loopback ports 15881–15883 for the Aspire dashboard, telemetry and resource service. Use the authenticated dashboard link printed by the host. Keep this profile local. For the API alone, stop AppHost and run:

```sh
dotnet run --project Services/ProstoERP.Services.Api -c Release --no-build
```

| Path on http://localhost:5181 | Availability |
| --- | --- |
| /alive | Process liveness |
| /health | Readiness, currently the self check only |
| /diagnostics/time | Development only. UTC time from the SystemManagement module |
| /openapi/v1.json | Development only. API description |
| /swagger/index.html | Development only. Interactive documentation |

ServiceDefaults configures logging, service discovery, tracing and metrics. OTLP export starts when an endpoint is configured by Aspire or the environment. The [SQL Server foundation](doc/DATABASE.md) resolves connection strings only when a context is requested. The first business route is [employee Information Pages](doc/INFORMATION_PAGES.md). Its session check refreshes expiry through the write connection. Keep existing ERP traffic on the legacy hosts.

## API configuration

The API loads [appsettings.json](Services/ProstoERP.Services.Api/appsettings.json) from its content root. Run it using the project command above or from its published directory. [appsettings.Development.json](Services/ProstoERP.Services.Api/appsettings.Development.json) adjusts local logging.

For workstation-only overrides, create or edit `Services/ProstoERP.Services.Api/appsettings.Local.json` and restart the API in Development. This file is ignored by Git and excluded from build and publish output. Include only the keys you want to override. The following example changes the session timeout without enabling HTTP.

```json
{
  "MobileApi": {
    "IdleMinutes": 60
  }
}
```

The default timeout is 480 minutes. Valid values range from 1 to 525600. Keep `AllowHttp` false for real sessions. Environment variables such as `MobileApi__IdleMinutes` override JSON. Command-line arguments have the highest priority. Use the [two SQL settings](doc/DATABASE.md#configuration-and-boundaries) only for an approved database. The in-memory bus and reCAPTCHA are not registered by this API.

## Adding a module

1. Create Modules/ProstoERP.Modules.Name and add its project to the solution and the API project references. Put shared requests and responses in Contracts.
2. Implement ProstoERP.Modules.Name.Startup using IModularStartup. ConfigureServices runs before the container is built. Implement IModularEndpoint for business routes. The host discovers and maps each group after the optional Configure hook. The API discovers project dependencies from its runtime manifest in ordinal order.
3. Keep module communication behind contracts. Directory.Build.targets rejects forbidden project references with PROSTO001. Persistence and schema checks belong with database integration.
4. Use the [Phase 0 baseline](../docs/architecture/phase-0/README.md) before porting business behavior. Compare HTTP responses, authorization and side effects on isolated fixtures.
