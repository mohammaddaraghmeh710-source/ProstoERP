# HR vacation and leave types

The global `HR_Vacations_Types` and `HR_Leaves_Types` catalogs retain distinct local identity IDs and unique upstream `Core_ID`. `Max_Value` is nullable: blank means unspecified, supplied values must be positive (whole vacation days; leave hours with at most two decimals). Nonnegative `Sort_Order` appears in add/edit/list pages and controls All/Filter/ForDDL ordering with ID as tie-breaker.

## Deployment and authorized replacement

`004_Order_Optional_Max.sql` is transactional-callable and repeatable; it adds `Sort_Order`, makes limits nullable and updates the existing 16 procedures. Save procedures accept an optional final `@Sort_Order=0`. DBML result mappings include order/nullable limits; regenerate via SQLMetal and preserve the configured DataContext connection constructor. Deploy Portal and shared library together. No mobile/HR write endpoint is added.

`Apply.ps1 -Actor <active-admin-id> -BrandID <source-brand-id>` previews the current database counts and freshly retrieved API data without writes. `-Apply` explicitly replaces **both global catalogs**, including logically deleted rows. It requires a local SQL connection, current active administrator/brand, complete validated GetVacations IDs 1–19 and unchanged HR connection version. It refuses foreign keys, unexpected consumers or active table triggers, creates and verifies a full COPY_ONLY/CHECKSUM backup, then locks the tables and replaces data atomically. It never resets identities. Core_ID and initial Sort_Order equal VacationNo; names match the API, limits are NULL and records are active. The verified leave IDs are 3,4,5,17 and their Arabic names must still begin with مغادرة; classification changes abort before deletion. Other verified types become vacations (15 vacations, 4 leaves). This is a deliberate one-time import, not a background sync or API-page side effect. Failed fetches/verification roll back or stop before writes. Retain the reported backup path for operator-controlled recovery; backups/credentials/API raw responses are not added to Git.

`001_Create_HR_Types.sql` and `003_Rename_Tables_Recreate_Procedures.sql` are historical baseline scripts and must not be rerun on the live database. `002_Verify_HR_Types.sql` is read-only and checks the current order/nullable-limit schema plus all procedure result metadata.

## Validation

Run `Test.ps1` with Windows PowerShell against local SQL. It creates and removes a uniquely named synthetic database, applies the baseline and new migration, and checks nullable saves, update persistence, All/Filter/ForDDL order and invalid limit/order constraints. Compile/run `Validation.Tests.cs` against the newly built Portal assembly for normalized UI inputs. Inspect the six affected pages and the existing shared system-administration offcanvas after deployment. No test records are inserted into the live catalogs.
