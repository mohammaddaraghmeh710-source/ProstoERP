<%@ Page Title="الأكاديمية التعليمية" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" Inherits="CRM.AcademyStructure" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
<link rel="stylesheet" href="/assets/vendor/fonts/fontawesome.css"/>
<link rel="stylesheet" href="/assets/vendor/libs/datatables-bs5/datatables.bootstrap5.css"/>
<script src="/assets/js/crm-list.js?v=20261017e" defer></script>
<link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
<link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/>
<link rel="stylesheet" href="/assets/css/system-guide-content.css?v=1" data-guide-editor-styles />
<link rel="stylesheet" href="/assets/css/system-guide-editor.css?v=13"/>
<link rel="stylesheet" href="/assets/vendor/libs/bs-stepper/bs-stepper.css"/>
<link rel="stylesheet" href="structure.css?v=3"/>
<link rel="stylesheet" href="learning.css?v=9"/>
<script src="/Modules/SystemGuides/guide-office-paste.js?v=10" defer></script>
<script src="/Modules/SystemGuides/guide-paragraph-tools.js?v=4" defer></script>
<script src="/Modules/SystemGuides/guide-editor.js?v=19" defer></script>
<script src="/assets/vendor/dompurify/3.4.18/purify.min.js" defer></script>
<script src="learning.js?v=19" defer></script>
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
<div id="learning" class="container-xxl flex-grow-1 container-p-y crm-shell crm-types" data-token="<%: Token %>">
 <div class="type-page-header type-flex align-items-center justify-content-between flex-wrap gap-2">
 <h1 id="learnTitle" class="h4 mb-0"></h1><nav aria-label="مسار التنقل"><ol class="breadcrumb mb-0"><li class="breadcrumb-item">الأكاديمية التعليمية</li><li id="learnTrail" class="breadcrumb-item active" aria-current="page"></li></ol></nav></div>
 <div class="card mb-4"><div class="card-body row g-3 pt-1 align-items-end" id="learnFilters">
 <div class="col-md-5"><label for="learnBrand" class="form-label">العلامة التجارية</label><select id="learnBrand" class="form-select"></select></div>
 <div class="col-md-7 d-flex flex-wrap gap-2 justify-content-md-end align-items-center" id="learnTools"></div></div></div>
 <div class="modal fade" id="learnDelete" tabindex="-1" aria-labelledby="learnDeleteTitle"><div class="modal-dialog modal-dialog-centered"><div class="modal-content">
 <div class="modal-header"><h2 class="h5 m-0" id="learnDeleteTitle">تأكيد الحذف</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق"></button></div>
 <div class="modal-body"><p id="learnDeleteText"></p></div>
 <div class="modal-footer"><button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إلغاء</button><button type="button" id="learnConfirm" class="btn btn-danger">تأكيد الحذف</button></div>
 </div></div></div>
 <div id="learnNotice" role="alert" tabindex="-1"></div><div id="academy"><div id="learnBody"></div></div>
</div>
</asp:Content>
