# Splash screens

Apply `001_Splash.sql` to the shared Portal and API database with a SQL Server client that supports GO before deploying the Portal and API builds. The script can be rerun. No images or live campaigns are seeded during deployment.

System administrators manage screens in `/Modules/Splash/Manage.aspx`. Upload one PNG or JPEG for both languages. Use a file up to 4 MiB and 16 megapixels. Images are decoded and re-encoded on upload. HTTP and HTTPS destinations open in a separate tab.

Enabled schedules use Amman wall time, inclusive start and exclusive end. An enabled screen without dates reserves the whole timeline. Overlap is checked globally under a transaction lock. Disabled records can be saved while another screen is active. Select Employee, Customer, or both and one or more active brands. Employee means a user signing in through the employee portal. System administrators can preview in management and are excluded from automatic delivery. Customer eligibility uses the authenticated customer account, its security stamp and its CRM brand. Legacy numeric roles continue to restrict employee delivery until the audience is saved in the editor. Legacy entries never target customers automatically.

## Mobile client

Call `POST /api/v1/splash` for an employee or `POST /api/v1/customer/splash` for a customer with the corresponding mobile bearer session and an empty body when the authenticated home screen opens. Never pass a user or brand ID. The call consumes the eligible display slot. Skip it during prefetch. On failure continue opening the home screen.

A successful response has `Success: true` and `Data` equal to null or an object with `Id`, `NameAr`, `NameEn`, nullable `Link`, `Mime`, `ImageBase64`, `DurationSeconds` (5) and `CanDismiss` (true). Decode the image, fit it without cropping, use the localized name for accessibility, start the countdown when visible and offer an immediate close button. Open a non-empty link externally. Do not cache this response.

Employee and customer display histories are independent even when account numbers match. Daily and single-display limits are shared across clients for the same user and screen. Login frequency uses one slot per authenticated session. Editing a screen retains its history. Create a new record for a new campaign.
