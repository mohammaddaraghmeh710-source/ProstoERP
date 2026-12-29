# CRM — إدارة العملاء

النطاق الحالي بعد تحديث 2026-09-13: العملاء وجهات الاتصال والتعريفات الثلاثة وسجل النشاط فقط.

## القائمة والصفحات

- **إدارة النظام:** طرق الدفع، أنواع العقود.
- **إدارة العملاء:** رابط مباشر إلى Overview.aspx دون قائمة فرعية؛ ومنها بطاقات الأعداد وروابط إدارة الأنواع والعملاء وجهات الاتصال. الأنواع متاحة للمدير فقط؛ مسؤول العميل يرى أعداد العملاء وجهات الاتصال المسموحة له. أزيل رابط سجل النشاطات فقط؛ الصفحة والسجل مستمران.
- لكل من التعريفات والعملاء وجهات الاتصال صفحات مستقلة Manage / Add / Edit داخل مجلد يبدأ بـ CRM_.
- أنواع العملاء: بطاقات إجمالي/فعال/موقوف لجميع الأنواع غير المحذوفة مستقلة عن الفلاتر وتتحدث بعد العمليات. البحث بالاسم العربي/الإنجليزي والحالة ضمن حقول تصفية بلا عناوين ظاهرة؛ بحث JavaScript فوري مستقل بجانب زر الإضافة مقابل عدد العناصر فوق الجدول. التصميم والألوان من app-user-list، بخط جدول موحد وإجراءات Font Awesome متقاربة بتلميحات. الإضافة والتعديل من لوحة جانبية داخل ManageCRMAccountTypes؛ الحذف بعد تأكيد Modal من ui-modals مع التحقق من نسخة السجل والصلاحيات والارتباطات. تنبيهات ui-alerts قابلة للإغلاق وبطاقات الصفوف مستمرة على الهاتف. تبقى صفحات Add/Edit القديمة متاحة للرابط المباشر فقط.
- صفحات الإدارة تعرض فلاتر بحث ثم DataTable مع البحث الداخلي والترتيب وعدد الصفوف والترقيم، وبطاقات عند عرض 768px أو أقل.
- جهات الاتصال تدعم البحث بالعميل والاسم والبريد والمسمى الوظيفي والحالة. الحالة في الجدول نص «فعال / موقوف»، والإجراءات: تعديل، تفعيل أو إيقاف، وحذف مع تأكيد. يبقى مربع الحالة في نموذج الإضافة والتعديل.
- نماذج الإدخال مقسمة إلى مجموعات، بعمودين على الشاشات الواسعة وعمود واحد على الهاتف.

## الصلاحيات والسجل

المدير الفعال UsersMembers.Type=1 يدير جميع العملاء والتعريفات. مسؤول العميل يصل إلى العملاء المسندين إليه وجهات اتصالهم فقط. المدير يحدد المسؤول، ولا يوجد بديل مسؤول. الاسم مطلوب، وربط جهة الاتصال بالعميل مطلوب. العلامة التجارية إلزامية عند حفظ العميل، والفرع اختياري ويجب أن يتبع العلامة المختارة؛ بقية الحقول اختيارية. العملاء السابقون بلا علامة يبقون محفوظين ويجب تحديدها عند التعديل. هذا الارتباط لا يغيّر صلاحيات العلامات في بوابة العميل.

تطبق الصلاحيات داخل Stored Procedures أيضًا. يمنع تكرار العميل بالاسم الموحد ورقم التسجيل إذا أدخل، وتمنع Row_Version الكتابة فوق تعديل أحدث. الإضافة والتعديل والتفعيل والإيقاف تسجل قبل/بعد التغيير في نفس المعاملة. تسجل مشاهدة الصفحات والبحث في القوائم. سجل النشاط يدعم المستخدم والعميل والقسم والتاريخ من/إلى، ويحتفظ بالسجل التاريخي السابق.

## قاعدة البيانات والتطبيق

الجداول المتبقية:

- CRM_Account_Types
- CRM_Contract_Types
- CRM_Payment_Methods
- CRM_Accounts
- CRM_Contacts
- CRM_Activity_Logs

```powershell
& .\ERP_Prosto\Database\CRM\Apply-CRM.ps1
```

ينفذ `005_CRM_Retire_Contracts.sql` ثم `001_CRM_Schema.sql` ثم `002_CRM_Procedures.sql` ثم `006_CRM_Delete.sql` ثم `007_CRM_Organization_Overview.sql` داخل معاملة واحدة. **يتضمن حذف جداول العقود والدفعات والفواتير والسداد والمتابعات والمرفقات والإعدادات وطابور البريد وبياناتها وإجراءاتها وعروضها.** أُجري هذا الحذف بناءً على طلب المستخدم؛ لا تعِد هذه الأجزاء عند تطبيق التحديث على قاعدة أخرى.

احتفظنا قبل الحذف بنسخة بيانات مع مخطط XML وتعريفات SQL وملفات المشروع القديمة في `C:\Projects\ERPProsto\tmp\crm-retirement-20260913`. النسخة للمراجعة والاسترجاع اليدوي وليست سكربت استعادة تلقائيًا. أزيلت كذلك مهمة Windows المسماة ERPProsto-CRM-Notifications.

للخمسة كيانات القابلة للإدخال إجراءات CRM_Select_<Entity> وCRM_Save_<Entity>، مع CRM_Set_Active وCRM_Delete وCRM_Select_Logs وCRM_Select_Options وCRM_CheckUser وCRM_Log_Read. الحفظ يستعمل @Actor_ID و@ID و@Data xml و@Version binary(8)، ويعيد ID وRow_Version. حقل Is_Active ضمن XML بقيمة 0 أو 1. تعمل الصفحات عبر CRMData بمعاملات معرفة النوع، دون اعتماد على إعادة توليد Prosto_ERP_ClassLibrary.

## البيانات الافتراضية المتبقية

6 عملاء و12 جهة اتصال و4 أنواع عملاء و5 أنواع عقود و5 طرق دفع من المجموعة التجريبية السابقة. الأسماء موسومة [تجريبي]؛ جرى الحفاظ عليها وسجل النشاط. حذفت بيانات العقود والعمليات المرتبطة بها مع الجداول الملغاة.

## التحقق

- نجاح بناء Portal وASP.NET precompile لصفحات CRM المتبقية وSite.Master؛ تحذير ADUsers القديم فقط.
- Test-CRM-Simple.ps1: الإضافة والتعديل وحالة checkbox والسجل ونطاق المسؤول ومنع غير المدير من تعديل التعريفات والتحقق من غياب الأجزاء الملغاة. تتراجع معاملات الاختبار عن جميع بياناتها.
- تشغيل صفحات ASP.NET في تطبيق اختبار محلي مع جلسة اختبار، ثم فحص HTML الناتج بملفات CSS/JS الفعلية في المتصفح، بما يشمل البحث وبطاقات الهاتف ونماذج الإضافة. لا يشمل ذلك جلسة تسجيل دخول تفاعلية أو تعديل بيانات فعلية عبر المتصفح.
## إجراءات الصفوف — تحديث 2026-09-13

طابقت الصفحات الخمس Manage_HR_Vacations_Types في نص الحالة وألوان أزرار تعديل/إيقاف/تفعيل/حذف. الحذف منطقي عبر Is_Deleted ويوقف السجل ويحفظ المستخدم والتاريخ وسجل قبل/بعد. يمنع حذف عميل لديه جهات اتصال غير محذوفة أو نوع عميل مرتبط بعملاء غير محذوفين. يلزم نقل الارتباط أو حذف السجلات التابعة أولًا. يحتفظ السجل المحذوف باسمه ورقم التسجيل لمنع إنشاء عميل مكرر.

Test-CRM-Actions.ps1 يختبر الوحدات الخمس والتفعيل والإيقاف والحذف واختفاء السجل من القوائم واستمرار السجل التاريخي، ويرفض النسخة القديمة والمستخدم غير المخول وحذف السجلات المرتبطة. تتراجع جميع بيانات الاختبار. نجح البناء وتجميع وتشغيل صفحات الإدارة الخمس داخل ASP.NET.

## Organization and overview deployment

For an existing CRM installation, run `Apply-CRM.ps1 -OrganizationOverviewOnly` to apply only the additive 007 migration. It adds brand/branch foreign keys, updates the account view/save procedure, and installs the administrator-only dashboard counts. No existing customer receives an inferred brand. The full installer retains its existing retirement behavior described above. Reapply 007 after older base scripts that redefine the account view/save procedure.

`Test-CRM-Organization.ps1` verifies required brand, optional branch, brand/branch consistency, inactive/malformed references, owner access, optimistic concurrency, audit, and dashboard counts. It rolls back all test writes. Existing CRM tests now supply a valid brand for new customer fixtures.

`Test-CRM-TypePage.ps1` (Windows PowerShell / built Portal) creates an isolated local SQL database, runs actual ASP.NET GET/POST requests for server search, filter-independent summary counts and mutation refresh, validation, create/edit, duplicate/stale rejection, status, delete modal confirmation/concurrency/replay and admin authorization, then drops that database. Rendered synthetic fixtures are saved under `tmp/crm-type-page-results` for desktop/mobile and JavaScript search QA. No application data is modified.

`Test-CRM-TypePage.ps1 -IncludeManagement` also runs `Test-CRM-ManagementFlows.ps1` against the actual customer/contact Manage pages and existing credential procedures: inline forms, brand/branch filters and locally filtered branch options, optional integrated login, atomic rollback on duplicate/stale login, contact counts/moves, confirmation/dependency/version checks and owner permissions. It sends real multipart uploads to verify image decoding, extension/size rejection, atomic logo rollback, preservation on ordinary edits, protected PNG responses and default/unauthorized handling. The three lists share `assets/css/crm-list.css` and `assets/js/crm-list.js`; customer/contact handlers share `CRMInlineManagePage`. Customer login fields appear only for administrators inside the customer editor; blank password preserves it and unchanged login data preserves sessions.

## Optional customer logos and branch filters

For existing combined CRM/CustomerPortal deployments, use the current Apply-SelfService runner described below. Historical 008/010 consolidate the former logo table before the verified FileManager export; final 012/customer 009 store Logo_Url only. Deploy the matching Portal build and ASPX files together. Apply-CRM -AccountLogosOnly includes the export/finalization after CRM 011 is present. Do not apply 008/010 alone, or use the full installer merely to update logos because its older retirement behavior remains.

Customer filters replace phone/email with brand/branch; contact data fields remain. Both filter/editor branch selects are filtered in JavaScript from registered `data-brand-id` options, clearing a branch when brand changes without PostBack. SQL still validates active brand/branch ownership. Organization comes first in the editor, optional logo precedes the name, and active/login-enabled controls are stacked last (login remains administrator-only).

`CRMAccountLogo` accepts real PNG/JPEG/GIF images up to 2 MiB and 4096px per side, strips metadata by reencoding to a maximum-512px PNG, and saves a GUID file under FileManager/CustomerLogos. The profile/login SQL transaction stores only Logo_Url; failure removes the newly staged file. Audits contain logo metadata only. The list loads scoped logo keys in one query, while `Modules/CRM_Accounts/Logo.aspx` serves bytes only to authorized employees with no-store/nosniff headers; missing logos use `assets/img/illustrations/customer-default.svg`. The application pool needs read/write access to FileManager/CustomerLogos; include its web.config to prevent direct serving.

## Bilingual contacts and customer self-service

`009_CRM_Contact_Names.sql` adds nullable legacy `Name_EN`; create/edit require both Arabic and English names through SQL and all portal editors. Do not infer English translations for existing rows. `Apply-CRM.ps1 -ContactsBilingualOnly` applies 009/011, requiring both names and Arabic/English job titles when saving. Job_Title retains its original Arabic value; Job_Title_EN is nullable for unedited legacy rows.

For an existing customer portal, use `../CustomerPortal/Apply-SelfService.ps1` with its verified full backup and atomic migration. Customers edit their own permitted profile fields/logo and contacts in Dashboard offcanvas editors. They cannot change assignment, ownership, account/login state, contact account IDs, internal notes or audit records. New customer contacts have nullable employee AddedUser; Customer_Portal_Activity retains their real CRM actor, changes and session events. CRM_v_Activity/CRM_Select_Logs combine staff/customer records with source labels, and restrict customer authentication events to administrators. Reapply current CustomerPortal 007 after older deployments that replace shared audit/credential procedures. Keep the CRM table free of image blobs in list/export/audit result projections.

## Current file-logo and activity deployment

Run current `../CustomerPortal/Apply-SelfService.ps1` for an existing combined installation. It verifies a full COPY_ONLY/CHECKSUM backup, applies CRM 009/008/010/011 and customer 006/007/008, exports and SHA-256 verifies existing logos, then applies CRM 012/customer 009 in one transaction. New file paths replace Logo_Data; the binary column and old logo table are absent afterward. Failures roll back SQL and remove newly exported files. Do not apply historical 008/010 alone afterward. `Apply-FileLogos.ps1` is the targeted URL-storage runner after CRM 011; it also verifies a full backup. The SQL-only 012 migration deliberately refuses unexported images. Back up/restore `Portal/FileManager/CustomerLogos` together with SQL; grant the application pool read/write access, retain folder web.config, and keep replaced files for recovery.

Overview links to the unified activity browser. Customer, executor, source, section and inclusive date filters retain owner/admin restrictions; employee/customer executor IDs cannot collide. Before/after fields are labeled, HTML-encoded and differences highlighted. Authentication events remain administrator-only. `Test-CRM-TypePage.ps1 -IncludeManagement` includes `Test-CRM-ActivityFlows.ps1` plus actual multipart file/rollback and bilingual field checks.

## System work-guide deployment

Run `Apply-CRM.ps1 -SystemGuidesOnly` in Windows PowerShell against the configured local database. It verifies a full backup and applies the guide migrations through `035_CRM_SystemGuideReaderStatistics.sql`, then `039_CRM_RetireSystemGuidePermissions.sql` through `041_CRM_SystemGuideLevels.sql`, in a transaction. Existing guides are assigned to General if they have no category. The migration removes CRM guide tables, grants, and guide-specific activity while preserving the Overview catalog counts. For a rollback-only SQL check, run `Apply-PortalFollowup.ps1 -Test` against a database with an active administrator and brand. The checks cover category counts, root brand inheritance, level assignments, scoped guide and media access, and removal of legacy roles and grants. They exercise customer access when an active customer login exists.

Deploy the matching Portal DLL, Site.Master, Customer.Master, CRM pages and `Modules/SystemGuides`. Remove the retired `Modules/CRM_WorkGuide` directory, `CustomerPortal/WorkGuide*.aspx` pages and guide scripts/styles from the published application. Archive the protected `FileManager/CRMWorkGuide` directory with the database backup before removing it from the deployed application. New attachments are stored in the database.

Customer types, contract types and payment methods continue to use the shared catalog editor. Contract types and payment methods are reached from CRM Overview.


## Supplier accounts and tool migration

Deploy the matching Portal/ClassLibrary binaries, CRM account/editor markup and supplier scripts, then run `Apply-Suppliers.ps1` locally. It takes and verifies a full copy-only backup and applies 017–019 in one CRM-write transaction. It creates or designates the exact `موردين` type with stable `System_Code=SUPPLIER`, migrates legacy supplier identities conservatively, checks every tool link and removes only the retired supplier table/column and six supplier-only procedures after all shared tool readers/writers use CRM accounts. Ambiguous existing names cause a full rollback. Every migrated supplier keeps an audit snapshot of its old row; no login or password is provisioned. Archive the reported backup path with deployment records. General CRM and self-service upgrades preserve the installed supplier contracts.

`CRM_Account_Brands` now supplies canonical membership for suppliers and ordinary customers. `CRM_Supplier_Brands` is maintained only as a compatibility projection; scalar principal fields no longer authorize portal content. Current supplier/type activation is required for new assignments; existing paused links are retained. Removing coverage used by an existing tool, retyping a referenced supplier and deleting it are rejected. Brand coverage does not automatically include all brands or grant portal content permissions. Migration infers coverage only from existing tool organization links. A legacy supplier with no tools remains unassigned until an administrator explicitly selects its assigned brands.

Run `Test-Suppliers.ps1` for synthetic migration/rollback/idempotence, multi-brand eligibility, historical links, role/version/audit and shared-reader checks; `Test-CRM-TypePage.ps1 -IncludeManagement` exercises actual inline supplier saves and ordinary account/contact regressions. `Database/SystemAdministration/Test.ps1` validates the retired menu and typed tool editors against the same new contracts. These tests copy schema definitions only and insert generated fixtures; optional retained test databases must be cleaned after browser QA.

## Multiple customer brands and branches

Run `Apply-AccountOrganization.ps1` after CRM 017–019 and the current customer/content migrations. It takes and verifies a full COPY_ONLY backup, then applies 020–022 under the shared write lock in one transaction. Existing scalar brand/branch assignments and former supplier coverage become canonical memberships; missing assignments remain unassigned. No login, category grant or inferred branch is created. `AccountOrganizationMigration.ps1` reasserts current contracts after older feature deployment runners, without reseeding removed membership. Deploy matching Portal DLL, account forms, and customer content pages together.

`CRM_Save_Accounts` accepts `<Account_Brands><Brand ID="1"/></Account_Brands>` and `<Account_Branches><Branch ID="10"/></Account_Branches>`. At least one brand is required; branches are optional. Server checks active new assignments, branch hierarchy, account version, owner/admin scope and tools that still reference supplier brands. Profile/login/logo saves remain atomic. Customers see all eligible assigned-brand news, information pages and circulars together; news and circular filters run locally. Brand removal revokes direct links/files immediately and does not duplicate notifications or mail recipients.

Checks: `Test-CRM-TypePage.ps1 -IncludeManagement -MultiBrandOnly` and `../CustomerPortal/Test-CustomerPortal.ps1 -MultiBrandOnly` use schema-only synthetic SQL databases and real ASP.NET hosts. Use Windows PowerShell 5.1 for the .NET Framework hosts. SQL checks include hierarchy FKs, many-brand/many-branch saves, optional branches, concurrency/audit, inactive/membership revocation, information grants and circular notice/mail eligibility.

