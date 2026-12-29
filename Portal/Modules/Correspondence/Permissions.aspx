<%@ Page Title="صلاحيات المراسلات" Language="VB" MasterPageFile="~/Site.Master" Inherits="CRM.CorrespondencePolicies" %>
<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
<link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
<link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/>
<style>
#policyApp [hidden]{display:none!important}
#policyApp .cp-flex{display:flex;align-items:center;gap:.75rem;flex-wrap:wrap}
#policyApp .cp-options{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,215px),1fr));gap:.75rem}
#policyApp .cp-toggle{display:flex;align-items:center;gap:.75rem;margin:0;padding:.875rem;border:1px solid var(--bs-border-color,#d4d8dd);border-radius:.5rem;cursor:pointer}
#policyApp .cp-toggle:has(input:checked){border-color:var(--erp-primary);background:rgba(90,141,238,.06)}
#policyApp .form-check-input{float:none;margin:0;flex-shrink:0;cursor:pointer}
#policyApp .nav-link{display:flex;align-items:center;gap:.4rem}
#policyApp .cp-grid{display:grid;grid-template-columns:minmax(145px,1fr) minmax(170px,1.4fr);align-items:center;gap:.65rem;padding:.65rem 0;border-bottom:1px solid var(--bs-border-color,#e7ebef)}
#policyApp .cp-recipient{display:flex;align-items:center;gap:.8rem;cursor:pointer;margin:0;padding:0;min-height:44px}
#policyApp .cp-recipient:has(:disabled){opacity:.65;cursor:default}
#policyApp .cp-recipient input:focus-visible{outline:2px solid var(--erp-primary);outline-offset:3px}
#policyApp .cp-bar{position:sticky;bottom:0;z-index:3;box-shadow:0 -3px 14px #43597112}
#policyApp .cp-side{position:sticky;top:5rem}
#policyApp .cp-list{max-height:24rem;overflow:auto}
#policyApp details summary{cursor:pointer;padding:.8rem 0}
#policyApp .cp-notice{display:grid;grid-template-columns:2fr 1fr 1fr;align-items:center;text-align:center;padding:1rem 0;border-bottom:1px solid var(--bs-border-color,#e7ebef)}
#policyApp .cp-notice>:first-child{text-align:start}
@media(max-width:575px){#policyApp .cp-grid{grid-template-columns:1fr}#policyApp .cp-bar{position:static}#policyApp .nav-link{padding:.65rem}#policyApp .cp-notice{font-size:.88rem}}
</style>
<script defer src="/assets/js/correspondence-permissions.js?v=3"></script>
</asp:Content>
<asp:Content ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
<% If Not Allowed Then %>
<section class="container-xxl container-p-y"><div class="card"><div class="card-body text-center py-5">
<i class="bx bx-lock-alt text-primary fs-1 mb-3" aria-hidden="true"></i>
<h1 class="h4">إدارة الصلاحيات متاحة لمدير النظام فقط</h1>
<a href="ManageCorrespondence.aspx" class="btn btn-primary mt-2">العودة إلى مراسلاتي</a>
</div></div></section>
<% Else %>
<div class="container-xxl flex-grow-1 container-p-y crm-shell crm-types" dir="rtl" id="policyApp" data-token="<%= Session("CorrespondencePolicyToken") %>">
<div class="type-page-header cp-flex justify-content-between"><h1 class="h4 mb-0">صلاحيات المراسلات</h1><nav aria-label="مسار التنقل"><ol class="breadcrumb mb-0"><li class="breadcrumb-item">إدارة النظام</li><li class="breadcrumb-item"><a href="Dashboard.aspx">المراسلات</a></li><li class="breadcrumb-item active">الصلاحيات</li></ol></nav></div>
<div id="cpMessage" role="status" tabindex="-1" class="alert alert-info">جارٍ تحميل الصلاحيات…</div>
<fieldset id="cpForm" disabled>
<section class="card mb-4"><div class="card-body row g-3 align-items-end">
<div class="col-md-5"><label class="form-label" for="cpBrand">العلامة التجارية</label><select id="cpBrand" class="form-select"></select></div>
<div class="col-md-7 cp-flex justify-content-md-end">
<button type="button" id="cpCopy" class="btn btn-label-primary"><i class="bx bx-copy me-2"></i>نسخ من علامة أخرى</button>
<button type="button" id="cpReset" class="btn btn-label-secondary"><i class="bx bx-reset me-2"></i>استعادة الافتراضيات</button></div>
<div class="col-12" hidden id="cpSourceArea"><label for="cpSource" class="form-label">نسخ جميع الأدوار والتنبيهات من</label><div class="cp-flex"><select id="cpSource" class="form-select w-auto"></select><button type="button" id="cpApplyCopy" class="btn btn-primary">تحميل للمعاينة</button></div></div>
</div></section>
<nav class="cp-flex mb-3" aria-label="إعدادات المراسلات" id="cpNav"></nav>
<div id="cpRules" class="row g-4">
<div class="col-lg-8">
<section class="card mb-4"><div class="card-body">
<div class="cp-flex justify-content-between mb-3"><h2 class="h5 mb-0">صلاحيات الدور</h2><span class="badge bg-label-primary" id="cpCount"></span></div>
<div id="cpRoles" class="cp-flex mb-4"></div>
<div class="cp-options" id="cpFlags"></div></div></section>
<section class="card"><div class="card-body"><h2 class="h5">المستلمون المسموحون</h2>
<p class="text-muted mb-2">فعّل الدور ثم اختر نطاق المراسلة. يشترط تطابق الفرع للقسم والوردية، ويشمل خيار مدير النظام جميع مديري النظام النشطين.</p>
<div id="cpScopes"></div><div id="cpHint" role="status" class="mt-3 text-warning"></div></div></section>
</div>
<aside class="col-lg-4"><section class="card cp-side"><div class="card-body">
<h2 class="h5"><i class="bx bx-show text-primary me-2"></i>معاينة المستلمين</h2>
<label for="cpPerson" class="form-label">اختر حسابًا من الدور المحدد</label>
<input id="cpFilter" type="search" class="form-control mb-2" placeholder="بحث بالاسم أو الفرع أو القسم" aria-label="بحث في حسابات الدور"/><select id="cpPerson" class="form-select"></select>
<p id="cpOrg" class="small my-2 text-muted"></p>
<div class="cp-flex justify-content-between my-3"><span id="cpTotal" role="status"></span><span class="badge bg-label-info">قبل الحفظ</span></div>
<input id="cpSearch" type="search" class="form-control mb-2" placeholder="بحث بالاسم أو الدور أو الفرع" aria-label="بحث في المستلمين"/>
<div class="cp-list" id="cpResults"></div>
</div></section><p class="text-muted small mt-3">يبقى إشراف مدير النظام والرد على المحادثات المفتوحة متاحين. لا تتغير أطراف المحادثات السابقة.</p></aside>
</div>
<section class="card" id="cpAlerts" hidden><div class="card-body">
<h2 class="h5">تنبيهات العلامة التجارية</h2><p>لن يتلقى المستخدم تنبيهًا عن إجراء قام به بنفسه. تُفحص مواعيد التكليفات عند تحديث قائمة التنبيهات.</p>
<div class="cp-notice fw-semibold"><span>الحركة</span><span>المنشئ</span><span>المستلم</span></div><div id="cpEvents"></div></div></section>
<section class="card" id="cpAudit" hidden><div class="card-body"><h2 class="h5">سجل التغييرات</h2><p class="text-muted">آخر 100 عملية حسب التوقيت العالمي UTC. اختر العملية لمراجعة التغييرات.</p><div id="cpLog"></div></div></section>
<div class="card mt-4 cp-bar"><div class="cp-flex justify-content-between p-3"><span id="cpState" role="status"></span><div class="cp-flex"><button type="button" id="cpCancel" class="btn btn-label-secondary">تراجع</button><button type="button" id="cpSave" class="btn btn-primary"><i class="bx bx-save me-2"></i>حفظ التغييرات</button></div></div></div>
</fieldset></div>
<% End If %>
</asp:Content>