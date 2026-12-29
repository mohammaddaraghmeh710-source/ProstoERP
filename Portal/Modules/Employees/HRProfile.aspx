<%@ Page Title="ملف الموظف" Language="vb" AutoEventWireup="false" Async="true" AsyncTimeout="150" MasterPageFile="~/Site.Master" CodeBehind="HRProfile.aspx.vb" Inherits="CRM.HRProfile" %>
<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
 <link rel="stylesheet" href="/Modules/Employees/hr-profile.css?v=2" />
 <script src="/Modules/Employees/hr-profile.js?v=1" defer></script>
</asp:Content>
<asp:Content ID="Body" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
 <div class="container-xxl flex-grow-1 container-p-y hr-profile" dir="rtl">
  <asp:UpdatePanel ID="updHR" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true"><ContentTemplate>
  <asp:Panel ID="pnlHR" runat="server" EnableViewState="false">
   <section class="card mb-4 hr-profile-header" aria-label="ملف الموظف">
    <div class="card-body hr-hero">
     <asp:Image ID="employeePhoto" runat="server" EnableViewState="false" CssClass="hr-profile-photo rounded-3" AlternateText="صورة الموظف" ImageUrl="/assets/img/Prosto/avatar-male.png" />
     <div class="hr-identity"><p class="hr-eyebrow">ملف الموظف</p><asp:Literal ID="litIdentity" runat="server" /></div>
     <div class="d-flex flex-wrap gap-2"><asp:HyperLink ID="lnkLearning" runat="server" CssClass="btn btn-label-primary"><i class="bx bx-book-reader" aria-hidden="true"></i> الملف التعليمي</asp:HyperLink><asp:HyperLink ID="lnkProfile" runat="server" CssClass="btn btn-label-primary"><i class="bx bx-home-alt" aria-hidden="true"></i> الصفحة الرئيسية</asp:HyperLink><asp:Button ID="btnRefresh" runat="server" Visible="false" CssClass="btn btn-primary" Text="تحديث البيانات" OnClick="RefreshData" CausesValidation="false" /></div>
    </div>
   </section>
   <asp:Literal ID="litMessage" runat="server" />
   <div class="hr-layout">
    <nav class="card hr-nav" aria-label="أقسام ملف الموظف">
     <button type="button" class="hr-menu-button" aria-expanded="false" aria-controls="hr-links" hidden><i class="bx bx-grid-alt" aria-hidden="true"></i><span>أقسام الملف</span><i class="bx bx-chevron-down" aria-hidden="true"></i></button>
     <div id="hr-links">
      <div class="hr-group"><h2>الملف الشخصي</h2>
       <a href="#hr-personal" data-sections="hr-personal"><i class="bx bx-user" aria-hidden="true"></i>بيانات الموظف</a>
       <a href="#hr-salary" data-sections="hr-salary"><i class="bx bx-receipt" aria-hidden="true"></i>كشف الراتب</a>
       <a href="#hr-attendance" data-sections="hr-attendance"><i class="bx bx-calendar-check" aria-hidden="true"></i>كشف الدوام</a>
      </div>
      <div class="hr-group"><h2>العمل والمال</h2>
       <a href="#hr-shift" data-sections="hr-shift"><i class="bx bx-time-five" aria-hidden="true"></i>الوردية</a>
       <a href="#hr-offdates" data-sections="hr-offdates"><i class="bx bx-calendar" aria-hidden="true"></i>العطل</a>
       <a href="#hr-finance" data-sections="hr-finance"><i class="bx bx-wallet" aria-hidden="true"></i>البيانات المالية</a>
       <a href="#hr-custody" data-sections="hr-custody"><i class="bx bx-package" aria-hidden="true"></i>العهد</a>
       <a href="#hr-penalties" data-sections="hr-penalties"><i class="bx bx-error-circle" aria-hidden="true"></i>الجزاءات والإنذارات</a>
      </div>
      <div class="hr-group"><h2>بيانات إضافية</h2>
       <a href="#hr-qualification" data-sections="hr-qualification hr-education hr-specialization hr-experience"><i class="bx bx-book-open" aria-hidden="true"></i>المؤهلات والخبرات</a>
       <a href="#hr-children" data-sections="hr-children hr-wives hr-references"><i class="bx bx-group" aria-hidden="true"></i>العائلة والمعرّفون</a>
       <a href="#hr-files" data-sections="hr-files"><i class="bx bx-folder-open" aria-hidden="true"></i>ملفات الموظف</a>
      </div>
     </div>
    </nav>
    <div class="hr-panels">
     <div class="card mb-4" id="hr-personal"><h2 class="card-header" tabindex="-1"><i class="bx bx-user" aria-hidden="true"></i>بيانات الموظف</h2><div class="card-body"><asp:Literal ID="litPersonal" runat="server" /></div></div>
     <div class="card mb-4" id="hr-finance"><h2 class="card-header" tabindex="-1"><i class="bx bx-wallet" aria-hidden="true"></i>بيانات الموظف المالية</h2><div class="card-body"><asp:Literal ID="litFinance" runat="server" /></div></div>
     <div class="card mb-4" id="hr-shift"><h2 class="card-header" tabindex="-1"><i class="bx bx-time" aria-hidden="true"></i>الوردية</h2><div class="card-body"><asp:Literal ID="litShift" runat="server" /></div></div>
   <div class="card mb-4" id="hr-salary"><h2 class="card-header" tabindex="-1"><i class="bx bx-receipt" aria-hidden="true"></i>كشف الراتب الشهري</h2><div class="card-body">
    <div class="row g-3 align-items-end mb-3"><div class="col-sm-6 col-lg-5"><asp:Label runat="server" AssociatedControlID="txtSalaryMonth" CssClass="form-label" Text="الشهر والسنة" /><asp:TextBox ID="txtSalaryMonth" runat="server" TextMode="Month" CssClass="form-control" /></div><div class="col-sm-auto"><asp:Button ID="btnSalary" runat="server" Text="عرض قسيمة الراتب" CssClass="btn btn-primary" OnClick="ShowSalary" CausesValidation="false" /></div></div>
    <asp:Literal ID="litSalary" runat="server" />
   </div></div>
    <div class="card mb-4" id="hr-qualification"><h2 class="card-header" tabindex="-1"><i class="bx bx-graduation" aria-hidden="true"></i>المؤهلات العلمية</h2><div class="card-body"><asp:Literal ID="litQualification" runat="server" /></div></div>
    <div class="card mb-4" id="hr-specialization"><h2 class="card-header" tabindex="-1"><i class="bx bx-book" aria-hidden="true"></i>التخصصات</h2><div class="card-body"><asp:Literal ID="litSpecialization" runat="server" /></div></div>
    <div class="card mb-4" id="hr-children"><h2 class="card-header" tabindex="-1"><i class="bx bx-group" aria-hidden="true"></i>الأولاد</h2><div class="card-body"><asp:Literal ID="litChildren" runat="server" /></div></div>
    <div class="card mb-4" id="hr-wives"><h2 class="card-header" tabindex="-1"><i class="bx bx-heart" aria-hidden="true"></i>الزوجات</h2><div class="card-body"><asp:Literal ID="litWives" runat="server" /></div></div>
    <div class="card mb-4" id="hr-references"><h2 class="card-header" tabindex="-1"><i class="bx bx-user-voice" aria-hidden="true"></i>المعرّفون</h2><div class="card-body"><asp:Literal ID="litReferences" runat="server" /></div></div>
    <div class="card mb-4" id="hr-education"><h2 class="card-header" tabindex="-1"><i class="bx bx-book-open" aria-hidden="true"></i>التعليم</h2><div class="card-body"><asp:Literal ID="litEducation" runat="server" /></div></div>
    <div class="card mb-4" id="hr-experience"><h2 class="card-header" tabindex="-1"><i class="bx bx-briefcase" aria-hidden="true"></i>الخبرات</h2><div class="card-body"><asp:Literal ID="litExperience" runat="server" /></div></div>
   <div class="card mb-4" id="hr-attendance"><h2 class="card-header" tabindex="-1"><i class="bx bx-calendar-check" aria-hidden="true"></i>كشف الدوام</h2><div class="card-body">
    <asp:Panel ID="pnlAttendanceFilters" runat="server" CssClass="mb-3"><div class="row g-3">
     <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtAttendanceFrom" CssClass="form-label" Text="الدوام من تاريخ" /><asp:TextBox ID="txtAttendanceFrom" runat="server" TextMode="Date" CssClass="form-control" /></div>
     <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtAttendanceTo" CssClass="form-label" Text="الدوام إلى تاريخ" /><asp:TextBox ID="txtAttendanceTo" runat="server" TextMode="Date" CssClass="form-control" /></div>
    </div></asp:Panel>
    <asp:Button ID="btnAttendance" runat="server" CssClass="btn btn-primary mb-3" Text="عرض كشف الدوام" OnClick="ShowAttendance" CausesValidation="false" />
    <asp:Literal ID="litAttendance" runat="server" />
   </div></div>
   <div class="card mb-4" id="hr-offdates"><h2 class="card-header" tabindex="-1"><i class="bx bx-calendar" aria-hidden="true"></i>عطل الموظف</h2><div class="card-body">
    <asp:Panel ID="pnlOffFilters" runat="server" CssClass="mb-3"><p class="text-muted small">خدمة العطل تتطلب التسلسل والشهر وتاريخ العطلة وتاريخ البداية للاستعلام.</p><div class="row g-3">
     <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtOffSerial" CssClass="form-label" Text="تسلسل العطلة" /><asp:TextBox ID="txtOffSerial" runat="server" TextMode="Number" CssClass="form-control" /></div>
     <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtOffMonth" CssClass="form-label" Text="شهر العطلة" /><asp:TextBox ID="txtOffMonth" runat="server" TextMode="Month" CssClass="form-control" /></div>
     <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtOffDate" CssClass="form-label" Text="تاريخ العطلة" /><asp:TextBox ID="txtOffDate" runat="server" TextMode="Date" CssClass="form-control" /></div>
     <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtOffStart" CssClass="form-label" Text="تاريخ البداية" /><asp:TextBox ID="txtOffStart" runat="server" TextMode="Date" CssClass="form-control" /></div>
    </div></asp:Panel>
    <asp:Button ID="btnOffDates" runat="server" CssClass="btn btn-primary mb-3" Text="عرض العطلة" OnClick="ShowOffDates" CausesValidation="false" />
    <asp:Literal ID="litOffDates" runat="server" />
   </div></div>
   <div class="card mb-4" id="hr-penalties"><h2 class="card-header" tabindex="-1"><i class="bx bx-error-circle" aria-hidden="true"></i>الجزاءات والإنذارات</h2><div class="card-body">
    <asp:Panel ID="pnlPenaltyFilters" runat="server" CssClass="mb-3"><p class="text-muted small">خدمة الجزاءات تستعلم برقم الجزاء أو الإنذار.</p><asp:Label runat="server" AssociatedControlID="txtPenaltyNo" CssClass="form-label" Text="رقم الجزاء أو الإنذار" /><asp:TextBox ID="txtPenaltyNo" runat="server" TextMode="Number" CssClass="form-control" /></asp:Panel>
    <asp:Button ID="btnPenalties" runat="server" CssClass="btn btn-primary mb-3" Text="عرض الجزاء أو الإنذار" OnClick="ShowPenalties" CausesValidation="false" />
    <asp:Literal ID="litPenalties" runat="server" />
   </div></div>
   <div class="card mb-4" id="hr-custody"><h2 class="card-header" tabindex="-1"><i class="bx bx-package" aria-hidden="true"></i>عهد الموظف</h2><div class="card-body"><asp:Literal ID="litCustody" runat="server" /></div></div>
   <div class="card mb-4" id="hr-files"><h2 class="card-header" tabindex="-1"><i class="bx bx-folder-open" aria-hidden="true"></i>ملفات الموظف</h2><div class="card-body">
    <asp:Literal ID="litFilesMessage" runat="server" />
    <div class="table-responsive"><table class="table table-bordered card-list-table mb-0"><thead><tr><th>اسم الملف</th><th>تاريخ الإضافة</th><th>تاريخ الانتهاء</th><th>عرض</th></tr></thead><tbody>
     <asp:Repeater ID="rptFiles" runat="server"><ItemTemplate><tr>
      <td data-title="اسم الملف"><%#: Eval("Name") %></td><td data-title="تاريخ الإضافة"><%#: Eval("EntryDate") %></td><td data-title="تاريخ الانتهاء"><%#: Eval("ExpiryDate") %></td>
      <td data-title="عرض"><asp:HyperLink runat="server" NavigateUrl='<%# Eval("Url") %>' Visible='<%# CStr(Eval("Url")).Length > 0 %>' Target="_blank" rel="noopener noreferrer" referrerpolicy="no-referrer" CssClass="btn btn-sm btn-outline-primary" Text="فتح الملف" /><asp:Label runat="server" Visible='<%# CStr(Eval("Url")).Length = 0 %>' Text="رابط غير متاح" CssClass="text-muted" /></td>
     </tr></ItemTemplate></asp:Repeater>
    </tbody></table></div>
   </div></div>
    </div>
   </div>
  </asp:Panel>
  </ContentTemplate></asp:UpdatePanel>
  <asp:UpdateProgress runat="server" AssociatedUpdatePanelID="updHR" DisplayAfter="150"><ProgressTemplate><div class="alert alert-info" role="status">جارٍ تحميل بيانات الموارد البشرية…</div></ProgressTemplate></asp:UpdateProgress>
 </div>
</asp:Content>
