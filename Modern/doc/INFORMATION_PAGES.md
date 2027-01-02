# Employee Information Pages compatibility checkpoint

Phase 3 remains paused. The existing pilot implements the employee JSON route `GET /api/Get_InfoPages`. It leaves existing traffic on Web API 2. The customer reader and administrator preview have separate authorization paths and remain in the legacy portal.

## Execution path

1. [EmployeeSessionFilter](../Framework/ProstoERP.Framework.Common/Mobile/EmployeeSessionFilter.cs) requires HTTPS by default, checks the canonical bearer token and supplies its 32-byte hash to the [legacy session adapter](../Services/ProstoERP.Services.Api/Persistence/LegacyEmployeeSessionStore.cs). Avoid sending real tokens over the HTTP development profile. The legacy compatibility setting `MobileApi:AllowHttp` defaults to false. The default idle interval is 480 minutes.
2. The write connection executes [dbo.MobileApi_Authenticate](../../Database/Mobile_API/006_DeviceAccess.sql#L212). It refreshes the idle expiry and last-seen timestamp. This GET therefore has a side effect. Do not shadow live requests. The deployed procedure must enforce employee, approved-device, revocation, expiry and password-change checks.
3. [The endpoint](../Modules/ProstoERP.Modules.Content/Endpoints/InformationPageEndpoint.cs) uses [MapEmployeeGet](../Framework/ProstoERP.Framework.Common/Mobile/EmployeeEndpointExtensions.cs) to map the authenticated session to the [Contracts request](../Contracts/ProstoERP.Contracts.Content/Contracts/InformationPage/Request/InformationPagesRequest.cs) via MagicMapper. The request filter runs FluentValidation before resolving the [legacy adapter](../Modules/ProstoERP.Modules.Content/Services/InformationPage/LegacyInformationPageAdapter.cs). Caller-provided identity, brand and paging parameters are ignored.
4. Content uses its read-only Unit of Work and [repository](../Modules/ProstoERP.Modules.Content/Persistence/Repositories/InformationPagesRepository.cs). [dbo.MobileApi_InfoPages](../../Database/Mobile_API/002_Procedures.sql#L69) takes only the authenticated actor ID. The procedure owns brand, active role, deletion, publication and time-window checks. Both connections must see the same current authorization data. Do not route permission-sensitive reads to a lagging replica.
5. The [legacy reader](../Modules/ProstoERP.Modules.Content/Persistence/Legacy/InformationPagesLegacyReader.cs) preserves the first result set's order and associates effective role IDs from the second result by PageID. Missing audience results fail closed. The [mapping profile](../Modules/ProstoERP.Modules.Content/Core/Mapping/MappingProfile.cs) maps persistence rows to response items and combines the list and authenticated session into the public envelope. The response retains Success, Count, Data, Session, bilingual column names, nulls and UTC timestamps.
6. The [employee exception handler](../Services/ProstoERP.Services.Api/Mobile/EmployeeExceptionHandler.cs) preserves the localized error envelope after authentication. The session filter handles authentication failures and applies private, no-store caching to both success and error responses.

The request derives from DataGridRequest. This legacy list returns the full authorized result from SQL, so the generic default page size is never applied. There is no new client-controlled grid or cross-module data replica. The compatibility adapter reuses the existing stored procedure without adding SQL joins. If ownership later splits, use registered events to synchronize shared records under R03 and R04.

## Modern paged query

[InformationPageService.GetAllAsync](../Modules/ProstoERP.Modules.Content/Services/InformationPage/InformationPageService.cs) is internal and has no HTTP route. It uses the generic read-only repository and returns `BaseResponse<PagedResult<InformationPageContentResponse>>`. The [grid request](../Contracts/ProstoERP.Contracts.Content/Contracts/InformationPage/Request/InformationPageGridRequest.cs) derives from `DataGridRequest`. Its [Contracts validator](../Contracts/ProstoERP.Contracts.Content/Contracts/InformationPage/Validators/InformationPageGridRequestValidator.cs) allows sorting by Id, ItemOrder or localized Title and filtering by an exact nonnegative ItemOrder. Search covers the current translation’s title, summary and details. Default order is ItemOrder then Id.

Before exposing this query, validate the request through the shared filter and resolve [EmployeePageAccess](../Modules/ProstoERP.Modules.Content/Services/InformationPage/EmployeePageAccess.cs) from the authenticated employee’s verified active brand and user type. The current mobile session alone does not supply that membership. Never bind these IDs from the grid. Verify revocation freshness, active role and brand state and permission to view the returned assignment lists. The role 1 override affects role filtering only. Publication, schedule, employee audience, brand, locale and soft deletion still apply. The clock is sampled once per query. The start is inclusive and the end exclusive.

The target query must remain disconnected from the mobile route until database, authorization and client-contract checks are complete.

## Target EF model

These mappings describe a proposed `Content` schema. No tables or migrations have been created. Both contexts discover the model through the existing module provider scan. The existing repository still calls `dbo.MobileApi_InfoPages`.

| Entity | Target table and primary key | Responsibility |
|---|---|---|
| [InformationPage](../Modules/ProstoERP.Modules.Content/Core/Entities/InformationPageEntity/InformationPage.cs) | `Content.InformationPages (Id)` | Integer identity, unique object key, ordering, publication window, audience, version, access revision and audit fields |
| [InformationPageDetail](../Modules/ProstoERP.Modules.Content/Core/Entities/InformationPageEntity/InformationPageDetail.cs) | `Content.InformationPageDetails (InformationPageId, Locale)` | Normalized locale, Unicode title up to 250 characters, summary up to 2,000 and full-length details |
| [InformationPageBrand](../Modules/ProstoERP.Modules.Content/Core/Entities/InformationPageEntity/InformationPageBrand.cs) | `Content.InformationPageBrands (InformationPageId, BrandId)` | Explicit brand assignments |
| [InformationPageRole](../Modules/ProstoERP.Modules.Content/Core/Entities/InformationPageEntity/InformationPageRole.cs) | `Content.InformationPageRoles (InformationPageId, UserTypeId)` | Explicit legacy user-type assignments |

All four page entities and all lookup rows use soft-delete filters. Children also exclude deleted parents. Locale filtering applies to translations only. Object keys and assignment soft-delete flags are additions to the legacy design. The common audit fields retain integer actor IDs through conversion. Supply UTC schedule values and preserve UTC audit timestamps at second precision. Future writes must maintain both revision counters and provide the required creation audit values.

The [normalized response](../Contracts/ProstoERP.Contracts.Content/Contracts/InformationPage/Response/InformationPageContentResponse.cs) exposes the loaded translations and assignments. The legacy response keeps both languages and the effective user types computed by SQL. Never use explicit links alone to grant access. Customer assignments, history, access logs and authorization changes remain outside this model update.

### Lookup synchronization

SystemManagement owns the global catalogs below. Content stores a local copy of each ID, object key, activation and deletion flags, event ID and revision. Each snapshot includes Arabic and English details and applicable codes or ordering. Lookup data grants no employee permissions.

| Owner table | Event | Content relationship |
|---|---|---|
| Brands | BrandEvent | InformationPageBrands.BrandId → Brands.Id |
| UserTypes | UserTypeEvent | InformationPageRoles.UserTypeId → UserTypes.Id |
| PublishModes | PublishModeEvent | InformationPages.PublishModeId → PublishModes.Id |
| Audiences | AudienceEvent | InformationPages.AudienceId → Audiences.Id |

The target model assigns immediate = 1, scheduled = 2, employees = 1, customers = 2 and all = 3. Verify these IDs before migration. Keep legacy brand and user-type IDs. Use the owner conversion extensions to backfill legacy strings and restore lowercase response codes. The audience foreign key replaces the list of allowed strings. The order and schedule checks still enforce nonnegative ordering and valid publication windows.

1. After separate schema approval, provision the owner tables and local projections. Load verified owner identities and enum rows. Write through the [SystemManagement Unit of Work](../Modules/ProstoERP.Modules.SystemManagement/Persistence/UnitOfWorks/SystemManagementUnitOfWork.cs). It commits a new revision and event ID with each changed row. Superseded revisions collapse into the latest complete snapshot.
2. In an authorized maintenance scope call `ISystemManagementUnitOfWork.PublishAsync(replay: true)` for initial sync or reconciliation. Compare IDs, keys, revisions and lifecycle flags on both sides before loading assignments. No sync job runs at startup.
3. After commit, the scoped publisher waits for handlers before acknowledging the matching revision. Failed deliveries remain pending. Retry with `PublishAsync()` in a fresh scope or on the next owner commit. Avoid repeating an already committed command. Retain deleted rows as tombstones. Consumers ignore older and duplicate revisions and reject reused identities. Investigate mismatched keys before retrying.
4. Confirm inactive and deleted assignments are excluded. Validate active employee access independently. Reconcile revocations before enabling the new read path.

Before a separately approved transition, reconcile source page IDs, generate stable object keys, and backfill one translation each for `ar` and `en`. Verify both texts, order, schedules, audit fields, version and access revisions, and explicit brand and role links. Compare effective permissions independently. Keep the existing procedure as the read path until parity is established. Preserve the original tables and restore the legacy route on rollback before allowing new writes.

## Verification and cutover gates

- Verified in local API processes that HTTP is rejected by default, malformed credentials return 401 with HTTP explicitly enabled, and OpenAPI includes the route only in Development.
- In-memory checks with synthetic sessions and two result sets covered missing, malformed and invalid tokens, the bearer challenge, no-store headers, attempted actor overrides, 13 rows without truncation, role grouping, bilingual fields, UTC and null values, empty results and incomplete result sets. These checks substituted the database boundary.
- Before routing any traffic, compare the deployed SQL signatures and permissions on an approved restored database. See [database configuration](DATABASE.md). Check the current deployment against the device-access version of authentication and the Information Pages brand and audience upgrades. Do not replay historical scripts.
- Run [IP01–IP07](../../docs/architecture/phase-0/behavior.md) with synthetic users and compare status, payload, expiry updates and access after brand reassignment or revocation. Include admin and customer visibility comparisons. Record the database revision before approving parity. Database execution and portal comparisons are pending.
