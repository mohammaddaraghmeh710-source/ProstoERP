<%@ Page Title="ربط الموظفين بالمسارات" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" Inherits="CRM.AcademyStructure" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
 <link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
 <link rel="stylesheet" href="/Modules/Academy/training.css?v=1"/>
</asp:Content>
<asp:Content ID="Body" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
 <main id="enrollment" dir="rtl" class="container-xxl container-p-y crm-shell" data-token="<%: Token %>">
  <h1 class="h4">ربط الموظفين بالمسارات</h1>
  <div id="assessmentArea"></div>
  <section class="card mt-3">
   <div class="card-body">
    <div class="row g-3 align-items-end">
     <div class="col-md-4"><label for="trainBrand" class="form-label">العلامة التجارية</label><select id="trainBrand" class="form-select"></select></div>
     <div class="col-md-4"><label for="trainSearch" class="form-label">البحث عن موظف</label><input type="search" class="form-control" id="trainSearch" placeholder="الاسم أو الرقم الوظيفي أو الفرع"/></div>
     <div class="col-md-4"><button type="button" class="btn btn-outline-primary" aria-pressed="false" id="trainFilter">بحاجة إلى ربط أو مراجعة</button></div>
    </div>
    <div class="mt-3" id="trainNotice" role="status"></div>
   </div>
   <div id="trainRoster"></div>
  </section>
  <dialog class="training-dialog" id="trainDialog" aria-labelledby="trainTitle">
   <h2 class="h5" id="trainTitle"></h2><p id="trainContext"></p>
   <div id="pathOptions"><label for="trainPath" class="form-label">المسار المنشور</label><select class="form-select" id="trainPath"></select></div>
   <div role="alert" id="trainError" class="text-danger my-2"></div>
   <div class="d-flex gap-2 mt-3"><button type="button" id="trainConfirm" class="btn btn-primary">تأكيد</button><button type="button" id="trainCancel" class="btn btn-label-secondary">إلغاء</button></div>
  </dialog>
 </main>
 <script src="/Modules/Academy/enrollment.js?v=8" defer></script>
</asp:Content>
