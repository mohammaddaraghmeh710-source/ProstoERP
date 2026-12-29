<%@ Page Title="إدارة النظام" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Structure.aspx.vb" Inherits="CRM.AcademyStructure" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
<link rel="stylesheet" href="/assets/vendor/fonts/fontawesome.css"/>
<link rel="stylesheet" href="/assets/vendor/libs/datatables-bs5/datatables.bootstrap5.css"/>
<link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
<link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/>
<link rel="stylesheet" href="structure.css?v=3"/>
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
<div id="academy" class="container-xxl flex-grow-1 container-p-y crm-shell crm-types" data-token="<%: Token %>">
 <div class="type-page-header type-flex align-items-center justify-content-between flex-wrap gap-2">
  <h1 class="h4 mb-0" id="heading">إدارة النظام</h1>
  <nav aria-label="مسار التنقل"><ol class="breadcrumb mb-0"><li class="breadcrumb-item"><a id="areaLink" href="/Modules/Users/ManageUsers.aspx">إدارة النظام</a></li><li class="breadcrumb-item active" id="trail"></li></ol></nav>
 </div>
 <div id="status" role="status" aria-live="polite"></div>
 <div id="gradeHint" class="alert alert-info mb-3" hidden>
  <i class="bx bx-info-circle me-1" aria-hidden="true"></i>
  اختر العلامة التجارية، ثم العائلة الوظيفية، ثم المسمى الوظيفي لعرض درجاته وتعديلها والتحكم في ترتيبها.
 </div>
 <div class="card mb-4"><div class="card-body row g-3 pt-1">
  <div class="col-md-9"><label for="brand" class="form-label">العلامة التجارية</label><select id="brand" class="form-select"></select></div>
  <div class="col-md-5" hidden id="typeNameBox"><label for="typeSearch" class="form-label">اسم نوع الفرع</label><input class="form-control" type="search" id="typeSearch" placeholder="ابحث بالاسم العربي أو الإنجليزي" /></div>
  <div class="col-md-3 d-flex align-items-end"><button type="button" class="btn btn-primary w-100" id="create" disabled></button></div>
 </div></div>
 <div id="stats" class="row g-3 mb-4"></div>
 <section class="card mb-4" id="gradePanel" hidden>
  <div class="card-body row g-3 pt-1">
   <div class="col-md-6"><label for="gradeFamily" class="form-label">العائلة الوظيفية</label><select class="form-select" id="gradeFamily"></select></div>
   <div class="col-md-6"><label for="gradeJob" class="form-label">المسمى الوظيفي</label><select class="form-select" id="gradeJob"></select></div>
   <p id="gradeHelp" class="text-muted mb-0" role="status"></p>
  </div>
  <ol class="list-group list-group-flush" id="gradeRows"></ol>
 </section>
 <section id="listing" hidden><div class="card"><div class="card-header"><p class="mb-0" id="guide"></p></div>
  <div class="table-responsive"><table id="ERPTable" data-enhanced="1" data-number-visible-rows="1" class="table type-table w-100">
   <thead><tr><th class="admin-serial">#</th><th>الاسم</th><th id="associationLabel">الارتباط</th><th>الترتيب</th><th>الحالة</th><th>الإجراءات</th></tr></thead><tbody></tbody>
  </table></div>
 </div></section>
 <div class="offcanvas offcanvas-end type-editor crm-editor-wide" tabindex="-1" id="editor" aria-labelledby="editorTitle">
  <div class="offcanvas-header border-bottom"><h2 class="h5 mb-0" id="editorTitle"></h2><button type="button" class="btn-close" data-bs-dismiss="offcanvas" aria-label="إغلاق"></button></div>
  <div class="offcanvas-body"><div id="validation" role="alert"></div>
   <div class="mb-3 text-muted" id="context"></div>
   <div class="row g-3">
    <div class="col-12" hidden><label class="form-label" for="acFamily">العائلة الوظيفية *</label><select class="form-select" id="acFamily" aria-required="true" disabled></select></div>
    <div class="col-12" hidden><label class="form-label" for="acParent"></label><select class="form-select" id="acParent"></select></div>
    <div class="col-12" hidden id="gradePreview">
     <div class="form-label">درجات المسمى الوظيفي</div>
     <ol id="editorGrades" class="list-group"></ol>
     <small id="editorGradeHelp" class="d-block mt-2 text-muted" role="status"></small>
    </div>
<div class="col-12" hidden><label class="form-label" for="acBranch"></label><select class="form-select" id="acBranch"></select></div>
    <div class="col-md-6"><label class="form-label" for="acAr">الاسم بالعربية *</label><input id="acAr" class="form-control" dir="rtl" maxlength="150" aria-required="true"></div>
<div class="col-md-6"><label class="form-label" for="acEn">الاسم بالإنجليزية *</label><input id="acEn" class="form-control" dir="ltr" maxlength="150" aria-required="true"></div>
<div class="col-md-6"><label class="form-label" for="acDescAr">الوصف بالعربية *</label><textarea rows="5" id="acDescAr" class="form-control" dir="rtl" maxlength="2000" aria-required="true"></textarea></div>
<div class="col-md-6"><label class="form-label" for="acDescEn">الوصف بالإنجليزية *</label><textarea rows="5" id="acDescEn" class="form-control" dir="ltr" maxlength="2000" aria-required="true"></textarea></div>
    <div class="col-md-6" hidden><label for="acCategory" class="form-label">التصنيف التنظيمي *</label>
     <select class="form-select" id="acCategory" aria-required="true"><option value="0">اختر التصنيف</option><option value="1">تشغيلي</option><option value="2">إداري</option></select></div>
    <div class="col-md-6"><label for="acSort" class="form-label">الترتيب *</label><input type="number" min="0" max="2147483647" step="1" id="acSort" class="form-control" aria-required="true"/></div>
    <div class="col-md-6 d-flex align-items-end pb-2"><label class="switch switch-primary"><input type="checkbox" id="acActive" class="switch-input"/><span class="switch-toggle-slider"><span class="switch-on"></span><span class="switch-off"></span></span><span class="switch-label">فعّال</span></label></div>
    <fieldset class="col-12" id="typeScope" hidden>
     <legend class="form-label">الإتاحة للعلامات التجارية *</legend>
     <div class="d-flex flex-wrap gap-3">
      <label class="form-check mb-0"><input type="radio" name="typeAccess" class="form-check-input" id="acAll" value="all" checked /><span class="form-check-label">جميع العلامات التجارية</span></label>
      <label class="form-check mb-0"><input type="radio" name="typeAccess" class="form-check-input" id="acSelected" value="selected" /><span class="form-check-label">علامات محددة</span></label>
     </div>
     <div id="typeBrands" class="border rounded p-3 mt-3 d-flex gap-3 flex-wrap" hidden></div>
    </fieldset>
   </div>
  </div>
  <div class="border-top p-3 d-flex gap-2"><button type="button" id="acSave" class="btn btn-primary">حفظ</button><button type="button" data-bs-dismiss="offcanvas" class="btn btn-label-secondary">إلغاء</button></div>
 </div>
 <div class="modal fade" id="confirmArchive" tabindex="-1" aria-labelledby="delTitle"><div class="modal-dialog modal-dialog-centered"><div class="modal-content">
 <div class="modal-header"><h2 class="h5 m-0" id="delTitle">تأكيد الحذف</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق"></button></div>
 <div class="modal-body"><div role="alert" id="delError"></div><p id="delText"></p></div>
 <div class="modal-footer"><button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إلغاء</button><button type="button" id="acDelete" class="btn btn-danger">تأكيد الحذف</button></div>
 </div></div></div>
</div>
<script src="/assets/js/crm-list.js?v=20261017e"></script>
<script src="structure.js?v=18"></script>
</asp:Content>
