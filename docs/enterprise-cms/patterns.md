# CMS screen patterns

Use this table to write screen briefs and choose review scenarios. Existing routes, roles and workflows determine which patterns apply.

| Screen | Pattern and evidence |
|---|---|
| Login | Label account type and credentials. Announce errors without disclosing account existence. |
| Dashboard | Show role-relevant tasks and real KPIs with period, source and freshness. |
| Sidebar and top navigation | Expose a labeled mobile drawer, active route and breadcrumb. |
| Content listing | Keep search and paging state on return. Distinguish empty, loading and failure. |
| Content creation | Start with required fields and an explicit draft action. |
| Content editing | Handle unsaved changes, revision conflicts and return to list. |
| Rich text editor | Expose accessible toolbar labels and preview sanitized output. |
| Media library | Show file metadata and a keyboard-accessible selection and preview path. |
| Categories and taxonomies | Show hierarchy and validate moves against cycles. |
| Menu management | Preview order and provide keyboard alternatives to drag. |
| Users | Show status, role and scoped actions with recoverable validation. |
| Roles and permissions | Explain effective scope and validate server-side permission checks. |
| Approvals | Show owner, pending time, next action and review comments. |
| Notifications | Group by task and distinguish unread from actionable. |
| Activity logs | Filter actor, event and time with localized formatting. |
| Audit trails | Preserve immutable event identity and restrict detail access. |
| Reports and analytics | Show source, period and accessible data alternatives. |
| General settings | Group changes by impact and confirm save state. |
| User profile | Separate personal preferences from access settings. |
| Language and theme | Apply direction and locale formatting and persist supported preferences. |
| Search and filtering | Authorize counts and snippets and provide clear reset and no-result paths. |
| File uploads | State accepted formats and limits, then show progress and retry. |
| Error and empty states | Give a next step and preserve recoverable input. |
| Mobile administration | Prioritize touch actions, responsive dialogs and intentional table overflow. |

## Screen review template

Record route, role, locale, theme, viewport, synthetic fixture and evidence. Mark each gate pass, fail or not run with reason.

- [ ] First-use comprehension
- [ ] Visible primary action
- [ ] Efficient high-frequency task
- [ ] No unnecessary steps
- [ ] Predictable navigation
- [ ] Recoverable errors
- [ ] Arabic and English parity
- [ ] Responsive reflow
- [ ] Keyboard operation
- [ ] Server-enforced permissions
- [ ] Loading and empty states
- [ ] Protected destructive actions
- [ ] Design system consistency
- [ ] Measured performance
- [ ] Accessibility evidence
