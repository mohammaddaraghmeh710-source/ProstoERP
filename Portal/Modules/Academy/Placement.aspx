<%@ Page Title="تحديد وظائف الموظفين" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" Inherits="CRM.AcademyStructure" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
<link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
<link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/>
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
<div id="placement" data-token="<%: Token %>" class="container-xxl flex-grow-1 container-p-y crm-shell">
 <div class="type-page-header d-flex align-items-center justify-content-between flex-wrap gap-2">
  <h1 class="h4 mb-0">تحديد وظائف الموظفين</h1>
  <nav aria-label="مسار التنقل"><ol class="breadcrumb mb-0"><li class="breadcrumb-item">إدارة النظام</li><li class="breadcrumb-item"><a href="/Modules/Users/ManageUsers.aspx">الموظفون</a></li><li class="breadcrumb-item active" aria-current="page">تحديد وظائف الموظفين</li></ol></nav>
 </div>
 <div id="placementStatus" role="status" tabindex="-1"></div>
 <fieldset id="placementFields" disabled>
 <div class="card card-body mb-4">
  <h2 class="h5">موقع العمل</h2>
  <div class="row g-3">
  <div class="col-md-4"><label for="place0" class="form-label">العلامة التجارية *</label><select id="place0" class="form-select"></select></div>
<div class="col-md-4"><label for="place1" class="form-label">الفرع *</label><select id="place1" class="form-select"></select></div>
<div class="col-md-4"><label for="place2" class="form-label">القسم *</label><select id="place2" class="form-select"></select></div>
  </div>
 </div>
 <div class="row g-4">
  <div class="col-lg-7"><div class="card card-body">
   <h2 class="h5">موظفون لم تُحدّد وظائفهم بعد <span id="placeCount" class="badge bg-label-primary">0</span></h2>
   <input type="search" id="placeSearch" aria-label="بحث بالاسم أو الرقم الوظيفي" placeholder="بحث بالاسم أو الرقم الوظيفي" class="form-control mb-3"/>
   <div id="placeList" class="overflow-auto" style="max-height:28rem" aria-live="polite"></div>
  </div></div>
  <div class="col-lg-5"><div class="card card-body">
   <h2 class="h5">الوظيفة الجديدة</h2>
   <label for="place3" class="form-label">العائلة الوظيفية *</label><select id="place3" class="form-select mb-3"></select>
<label for="place4" class="form-label">المسمى الوظيفي *</label><select id="place4" class="form-select mb-3"></select>
<label for="place5" class="form-label">الدرجة الوظيفية *</label><select id="place5" class="form-select mb-3"></select>
   <label for="placeDate" class="form-label">تاريخ استلام الوظيفة *</label>
   <input class="form-control" id="placeDate" type="date" min="1900-01-01" max="<%= Date.Now.ToString("yyyy-MM-dd") %>"/>
   <button type="button" class="btn btn-primary mt-4" id="reviewPlace">مراجعة الوظيفة والدرجة</button>
  </div></div>
 </div>
 </fieldset>
 <div class="modal fade" id="placementReview" tabindex="-1" aria-labelledby="placementTitle"><div class="modal-dialog modal-dialog-centered modal-dialog-scrollable"><div class="modal-content">
 <div class="modal-header"><h2 class="modal-title fs-5" id="placementTitle">تأكيد تحديد الوظيفة والدرجة</h2></div>
 <div class="modal-body" id="reviewBody"></div>
 <div class="modal-footer"><button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">عودة</button><button type="button" class="btn btn-primary" id="placeSave">تأكيد الحفظ</button></div>
 </div></div></div>
</div><script src="placement.js?v=4"></script>
</asp:Content>
