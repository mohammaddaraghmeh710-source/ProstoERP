# Behavior and permission baseline

Use synthetic accounts for two brands, two branches, an administrator, an employee, a manager, an independent HR reviewer and a customer. Include inactive accounts and a user with no assigned brand. Test each authorized operation through the UI and by direct request. A hidden button alone cannot demonstrate denied access.

**Evidence levels** — The HTTP cases below were executed locally. The remaining cases are source-derived expectations or proposed comparisons. Confirm actual status codes, permissions and side effects on an isolated legacy installation before making them acceptance criteria.

## Observed Web API behavior

| Request | Expected result from the compiled legacy API |
|---|---|
| GET, POST, PUT, PATCH and DELETE on each of `/api/v1/feedback`, `/api/v1/feedback/details`, `/api/v1/customer-feedback`, `/api/v1/customer-feedback/options`, `/api/v1/customer/feedback/details` | 410, Success false, Error.Code FEEDBACK_MOVED |
| GET `/api/Get_InfoPages` and `/api/v1/customer/me` without credentials | 401 |
| POST `/api/Logout` and `/api/v1/customer/logout` without credentials | 401 |
| GET `/api/v1/circulars` and `/api/v1/correspondence/options` | 404 without employeeNumber, 401 with employeeNumber=1 and no session |

The missing query parameter changes Web API action selection. Keep the two cases separate in future parity tests. The old Mobile_API feedback documents conflict with the [retirement controller](../../../Prosto_ERP_API/Controllers/RetiredFeedbackController.cs). Use the controller and observed responses for this baseline.

## First slice — Information Pages

Trace [MobileController.Get_InfoPages](../../../Prosto_ERP_API/Controllers/MobileController.cs#L101) through [MobileSession](../../../Prosto_ERP_API/Mobile/MobileApi.cs#L143) to [dbo.MobileApi_InfoPages](../../../Database/Mobile_API/002_Procedures.sql#L69). Review the [Information Pages scripts](../../../Database/Information_Pages) for later definitions and compare with the restored database.

| Case | Fixture | Expected outcome from source |
|---|---|---|
| IP01 | Valid employee, pages for brands A and B, actor assigned A | Actor comes from the session. Only brand A pages are eligible even with a different requested brand. |
| IP02 | Role 1, wrong brand or unpublished or deleted page | Role override does not bypass brand, publication or deletion filters. |
| IP03 | Same brand, explicit allowed role, other role, all types | Include only eligible pages. Active nondeleted role mappings and the administrator override determine UserTypeIDs. |
| IP04 | Immediate, scheduled before start, at start, before end and at end | Immediate pages qualify. Scheduled interval includes StartUtc and excludes EndUtc using server UTC. |
| IP05 | Duplicate Item_Order and multiple effective roles | Sort pages by Item_Order then ID. Match roles by PageID and preserve ascending type IDs. |
| IP06 | No matching rows | Success true, Count 0, empty Data and session metadata. Redact sensitive session values from fixtures. |
| IP07 | Same content viewed through management, employee and customer routes | Compare independent access decisions and bilingual fields. Never infer customer access from employee permissions. |

The procedure returns two result sets within one transaction. Keep both behind one Content repository call initially. Identity supplies the authenticated actor. Organization owns brand membership. A future schema split must preserve a consistent view of those inputs during the read.

## Module map and remaining comparisons

Paths below are relative to the solution root. Use the corresponding [test inventory](test-assets.csv) to locate legacy checks. Each row describes a proposed destination and a comparison to perform before ownership changes.

| Destination | Source evidence | Comparison to capture |
|---|---|---|
| Identity | Portal/Login.aspx.vb, UsersController, UsersPasswordReset, Mobile/MobileApi.cs | Separate portal sessions, employee bearer, customer session and integration credentials. Compare first device, pending device, revoked device, inactive account, OTP expiry, logout and replay. |
| SystemManagement | Portal/AppCode/AdminRecords.vb, Modules/SystemGuides, Database/CRM/052_CRM_SystemGuideNotes.sql | Compare admin changes with ordinary user denial. Verify guide visibility, notes and media per audience. Current guide readers still serve CustomerPortal/WorkGuides.aspx. |
| Organization | Portal/AppCode/AdminScope.vb, Modules/Brands, Branches, Departments, JobTitles | Vary active brand, branch and department and attempt mismatched parent IDs. Compare permitted lists and saved relationships. QR viewers need a separate scope check. |
| Employee | Portal/Modules/Employees, AppCode/EmployeeHRData.vb | Compare self, another employee, manager and disabled-account access. Preserve read-only HR integration fields and verify the employee dashboard independently. |
| Attendance | AttendanceController, Attendance/BioTimeAttendanceService.cs, Database/BioTime | Verify credential-selected brand and upstream URL using a fake server. Compare date validation, pagination, timeouts, retry, schedule boundaries and failure responses. |
| HumanResources | Portal/AppCode/HRRequestData.vb, Modules/Employees/Requests/Data.aspx.vb, Database/HR_Requests | Compare submit, list, detail and decide. Reuse a submission GUID with identical and changed inputs. Verify one committed request, snapshots, file hashes, policy and balance effects. |
| Workflow | Portal/AppCode/HRWorkflowData.vb, Database/HR_Workflows, Database/HR_Requests | Preserve branch, kind, local type and applicant role routing. Race two decisions. Require independent final HR review. Retry of a held step must never approve it. Compare skipped stages and history. |
| CRM | Portal/AppCode/CRMData.vb, Modules/CRM_Accounts, Modules/QRCode/QRCode_Reader.aspx.vb | Compare brand-scoped contacts, account edits and QR resolution. Exercise ResolveCrmQr directly as a WebMethod as well as from the page. Review retired contracts and suppliers before porting older tests. |
| Customer | CustomerPortalController, Portal/AppCode/CustomerPortalData.vb | Attempt cross-use of employee and customer sessions. Compare account ownership, disabled access, logo, dashboard and linked content. |
| Content | Portal/Modules/ContentManagementAjax.aspx.vb, MobileController, ERPController | Compare pages and news list/editor/save/delete, news history/preview/restore, bilingual results, publication schedules and splash claim side effects. Do not shadow a claim against live data. |
| Circulars | Database/Circulars, Portal/Controls/CircularReader.ascx, CircularsController | Check active administrator, brand and audience combinations. Open the PDF, verify unread status per version, edit, then compare visibility and notifications. Include old database PDFs and newer files. |
| Correspondence | Database/Correspondence, CorrespondenceController, Portal/AppCode/CorrespondencePolicies.vb | Compare recipient selection, employee identity binding, supervised access, open, reply, close, read and archive. Include catalog-driven priorities, attachments and notification counts. |
| Academy | Portal/Modules/Academy/Tracking.vb, LearningRules.vb, Database/Academy | Compare role 1, role 2, self-profile and cross-brand behavior. Check enrollment and evidence. Distinguish current learning from the older assessment and policy execution retirements. |
| SupportDesk | Database/SupportDesk, Portal/AppCode/SupportDeskData.vb | Compare employee and customer submission, owner-only attachment access, separate admin views by source, reply and closure. Confirm old feedback routes stay retired. |
| Notification | Prosto_ERP_API/Global.asax.cs, Notifications/CircularNotificationWorker.cs | Test concurrent ticks and restart using a fake mail sink. Compare delivery state and duplicate handling. Disable the legacy timer before enabling a replacement worker. |
| FileManagement | Portal/AppCode/FileManagerStorage.vb, SupportAttachment.ashx, Mobile/CorrespondenceFiles.cs | Compare authorization on upload, retrieval and preview with valid, missing and unauthorized files. Verify existing relative paths and legacy storage remain readable. |
| Reporting | Portal/AppCode/HRRequestReports.vb, Modules/HR_Workflows/ReportOutput.aspx | Compare permitted scope, date boundaries, filters, pagination, row counts, exported totals and file permissions against the same database snapshot. |

## Decisions before splitting writes

- Keep HR submission, workflow snapshots, routing and decision effects inside the existing transaction boundary until a concurrency test proves equivalent behavior. Preserve the HR_Workflows_Write application lock. Approved vacations cover both Jordan calendar dates. Hourly leave excludes the return time.
- Keep shared SQL objects accessible through explicit legacy adapters during transition. Record their owner and actual callers before enforcing MOE-style schema isolation. Use the SDVM module shape and JordanChangeMakers registration pattern when the first module is implemented.
- Treat retirement and demo scripts as historical evidence. The presence of SQL, a DBML mapping or an old test cannot confirm that an object exists in the restored database. The SupportDesk retirement path can delete historical data and files.
- Record fixture ID, account scope, source revision, database snapshot identifier, request, sanitized response, before/after state and side effects for each comparison. Investigate unexpected access separately before deciding whether to preserve it.
