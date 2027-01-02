# Modern Framework

The .NET 11 solution adapts MOE's 17 Framework project areas to ProstoERP. Reuse the shared implementation before adding a helper. See [R01–R27](ARCHITECTURE_RULES.md#mandatory-feature-rules).

| Projects | Responsibility |
| --- | --- |
| Common, Data | API localization, validation filters, module discovery, security helpers, optional rate limiting, EF contexts, grid queries and units of work |
| ApiClient, HttpClient | Typed Refit client for information pages and the outgoing language handler. Register with AddProstoApiClient and supply the trusted API URL and caller authorization explicitly. |
| Communication | MOE-style explicit `SubscribeToEvent<TEvent>()` subscriptions through the host bus builder. The singleton `ScopedEsbClient` awaits all handler scopes for owner-managed snapshots. The existing in-memory queue and optional RabbitMQ are available. In-memory delivery can drop events under load. Configure durable delivery, failure handling and idempotency before using it for business synchronization. |
| Email, Sms, SignalRClients, ReCaptcha | SMTP, SMS abstractions, notifications and optional verification. No SMS gateway is configured. |
| Storage, StringUtils, QrCode | File storage, formatting and QR generation |
| Docs, Pdf, Spreadsheet, Templates | Pandoc, HTML to PDF conversion, spreadsheets, resource-backed templates and layouts |
| DigitalSignature | Local PDF signature integrity and document hashing. Trust, revocation and timestamp checks remain unassessed. |

## Boundaries

Keep government services, Sanad, remote signing, ministry APIs, school workflows, provider credentials and government templates out of this solution. Preserve ProstoERP session handling and database boundaries. Shared code does not authorize database changes or enable external providers.

Native Pandoc and wkhtmltopdf distributions are local tools excluded by [Framework/.gitignore](../Framework/.gitignore). Provision the correct platform binaries and executable permissions in the runtime output before using conversion. They are unnecessary for the API build.

## Language checks

Request GET `/api/Get_InfoPages` over HTTPS without credentials. Expect HTTP 401 and `SESSION_INVALID` with an English message for `Accept-Language: en-US` and an Arabic message for `ar-JO` or a missing header. Check `Content-Language` and `Vary`. Changing the language must preserve the error envelope and the bilingual information-page fields.
