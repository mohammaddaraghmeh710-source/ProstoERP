<%@ Page Title="الصفحة الرئيسية" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Dashboard.aspx.vb" Inherits="CRM.EmployeeDashboard" %>
<%@ Register Src="~/Controls/PortalNews.ascx" TagPrefix="uc" TagName="PortalNews" %>
<%@ Register Src="~/Controls/CircularReader.ascx" TagPrefix="uc" TagName="CircularReader" %>
<asp:Content ID="head" ContentPlaceHolderID="HeadContent" runat="server">
 <link rel="stylesheet" href="/assets/css/portal-news.css?v=20261024a" />
 <link rel="stylesheet" href="/Modules/Employees/dashboard.css?v=6" />
 <link rel="stylesheet" href="/Modules/Splash/splash.css?v=1" />
 <script src="/Modules/Splash/view.js?v=5" defer></script>
 <script src="/Modules/Employees/dashboard.js?v=4" defer></script>
</asp:Content>
<asp:Content ID="body" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
 <span hidden id="splashLaunch" data-login="<%: Session("SplashLogin") %>"></span>
 <asp:Panel ID="employeeHomeContent" runat="server" CssClass="container-xxl container-p-y employee-home" dir="rtl">
  <h1 class="visually-hidden">الصفحة الرئيسية للموظف</h1>
  <asp:Literal ID="litMessage" runat="server" />
  <div class="home-intro">
   <section class="home-feature" aria-label="مختارات الموظف" aria-roledescription="عرض شرائح">
    <div class="swiper-container" data-home-carousel="feature">
     <div class="swiper-wrapper">
      <a class="swiper-slide home-slide academy-feature" href="/Modules/Employees/Academy.aspx">
       <div class="home-copy">
        <h2>أكاديمية بروستو</h2>
        <p>اكتشف مسارك التعليمي، وشاهد مواد التدريب وتابع تقدّمك في كل مرحلة.</p>
        <span class="home-cta">استعرض المسارات <i class="bx bx-left-arrow-alt" aria-hidden="true"></i></span>
       </div>
       <img class="home-art" src="/Modules/Employees/academy-feature.svg" alt="" />
      </a>
      <a class="swiper-slide home-slide circulars-feature" href="/Modules/Circulars/Index.aspx">
       <div class="home-copy">
        <h2>تعاميم الموظفين</h2>
        <p>اطّلع على أحدث التعاميم والتعليمات الخاصة بعملك.</p>
        <span class="home-cta">استعرض التعاميم <i class="bx bx-left-arrow-alt" aria-hidden="true"></i></span>
       </div>
       <div class="home-broadcast" aria-hidden="true"><i class="bx bx-broadcast"></i></div>
      </a>
     </div>
    </div>
    <div class="home-dots" hidden>
     <button type="button" aria-label="أكاديمية بروستو" aria-pressed="true"></button>
     <button type="button" aria-label="تعاميم الموظفين" aria-pressed="false"></button>
    </div>
   </section>
   <section class="card home-person" aria-labelledby="employeeTitle">
    <div class="person-summary">
     <asp:Image ID="employeeImage" runat="server" CssClass="home-avatar" AlternateText="صورة الموظف" />
     <div class="person-identity">
      <a href="/Modules/Employees/HRProfile.aspx" class="person-link">ملفي الشخصي<i class="bx bx-left-arrow-alt" aria-hidden="true"></i></a>
      <h2 id="employeeTitle"><asp:Literal ID="litName" runat="server" Mode="Encode" /></h2>
      <div class="person-meta">
       <span class="home-number"><i class="bx bx-id-card" aria-hidden="true"></i>الرقم الوظيفي <bdi><asp:Literal ID="litEmployeeNo" runat="server" Mode="Encode" /></bdi></span>
       <span class="person-company"><asp:Literal ID="litOrganization" runat="server" Mode="Encode" /></span>
      </div>
     </div>
    </div>
    <dl class="person-work">
     <div><dt><i class="bx bx-map" aria-hidden="true"></i>الفرع</dt><dd><asp:Literal ID="litBranch" runat="server" Mode="Encode" /></dd></div>
     <div><dt><i class="bx bx-layer" aria-hidden="true"></i>القسم</dt><dd><asp:Literal ID="litDepartment" runat="server" Mode="Encode" /></dd></div>
    </dl>
    <div class="person-shift">
     <div class="shift-label">
      <i class="bx bx-time-five" aria-hidden="true"></i>
      <div><span>فترة الدوام</span><strong><asp:Literal ID="litShiftName" runat="server" Mode="Encode" /></strong></div>
     </div>
     <asp:PlaceHolder runat="server" ID="shiftSchedule" Visible="false">
      <div class="shift-hours">
       <div><span>البداية</span><bdi dir="ltr"><asp:Literal ID="litShiftStart" runat="server" Mode="Encode" /></bdi></div>
       <i class="bx bx-left-arrow-alt" aria-hidden="true"></i>
       <div><span>النهاية</span><bdi dir="ltr"><asp:Literal ID="litShiftEnd" runat="server" Mode="Encode" /></bdi></div>
       <asp:PlaceHolder runat="server" ID="shiftNextDay" Visible="false"><small>تنتهي في اليوم التالي</small></asp:PlaceHolder>
      </div>
     </asp:PlaceHolder>
     <asp:Literal ID="litMissingHours" runat="server" Mode="Encode" />
    </div>
   </section>
  </div>
  <section class="card home-services" aria-labelledby="servicesTitle">
   <div class="home-row">
    <h2 id="servicesTitle"><i class="bx bx-grid-alt" aria-hidden="true"></i>أهم الخدمات</h2>
   </div>
   <div class="service-grid" id="serviceLinks">
     <a class="service-link vacation" href="/Modules/Employees/Requests/VacationRequest.aspx"><i class="bx bx-calendar-plus" aria-hidden="true"></i>طلب إجازة</a>
     <a class="service-link leave" href="/Modules/Employees/Requests/LeaveRequest.aspx"><i class="bx bx-time-five" aria-hidden="true"></i>طلب مغادرة</a>
     <a class="service-link notices" href="/Modules/Circulars/Index.aspx"><i class="bx bx-broadcast" aria-hidden="true"></i>التعاميم</a>
     <a class="service-link messages" href="/Modules/Correspondence/ManageCorrespondence.aspx"><i class="bx bx-message-rounded-dots" aria-hidden="true"></i><span>المراسلات <span class="service-count" data-home-count="upCorrespondenceCount" hidden><span class="visually-hidden">المحادثات غير المقروءة </span><bdi></bdi></span></span></a>
     <a class="service-link feedback" href="/Modules/SupportDesk/Index.aspx"><i class="bx bx-message-square-detail" aria-hidden="true"></i><span>الشكاوى والاقتراحات <span class="service-count" data-home-count="upFeedbackCount" hidden><span class="visually-hidden">الطلبات غير المقروءة </span><bdi></bdi></span></span></a>
     <a class="service-link salary" href="/Modules/Employees/HRProfile.aspx#hr-salary"><i class="bx bx-receipt" aria-hidden="true"></i>كشف الراتب</a>
     <a class="service-link attendance" href="/Modules/Employees/HRProfile.aspx#hr-attendance"><i class="bx bx-calendar-check" aria-hidden="true"></i>كشف الدوام</a>
   </div>
  </section>
  <div class="home-updates">
  <section class="card home-circulars" aria-labelledby="circularTitle">
   <div class="home-row">
    <h2 id="circularTitle"><i class="bx bx-broadcast" aria-hidden="true"></i>آخر التعاميم</h2>
    <a class="home-more" href="/Modules/Circulars/Index.aspx">عرض جميع التعاميم <i class="bx bx-left-arrow-alt" aria-hidden="true"></i></a>
   </div>
   <div class="home-files">
    <asp:Repeater ID="homeCirculars" runat="server">
     <ItemTemplate>
      <a class="home-file" href='<%#: "/Modules/Circulars/Index.aspx?id=" & Eval("ID").ToString() %>' data-circular-open="1" data-circular-id='<%#: Eval("ID") %>'>
       <i class="bx bxs-file-pdf" aria-hidden="true"></i>
       <span class="file-info">
        <strong><%#: Eval("Title") %></strong>
        <bdi><%#: Eval("FileName") %></bdi>
        <time datetime='<%#: CDate(Eval("CircularDate")).ToString("yyyy-MM-dd", Global.System.Globalization.CultureInfo.InvariantCulture) %>'><i class="bx bx-calendar" aria-hidden="true"></i><bdi dir="ltr"><%#: CDate(Eval("CircularDate")).ToString("dd/MM/yyyy", Global.System.Globalization.CultureInfo.InvariantCulture) %></bdi></time>
       </span>
       <i class="bx bx-chevron-left" aria-hidden="true"></i>
      </a>
     </ItemTemplate>
    </asp:Repeater>
    <asp:Label runat="server" ID="circularNotice" CssClass="file-notice text-muted" Text="لا توجد تعاميم متاحة حاليًا." />
   </div>
  </section>
  <section class="card home-news" aria-labelledby="newsTitle">
   <div class="home-row">
    <h2 id="newsTitle"><i class="bx bx-news" aria-hidden="true"></i>آخر الأخبار</h2>
    <a class="home-more" href="/Modules/Employees/News.aspx">عرض جميع الأخبار <i class="bx bx-left-arrow-alt" aria-hidden="true"></i></a>
   </div>
   <uc:PortalNews ID="newsFeed" runat="server" />
  </section>
  </div>
  <uc:CircularReader ID="dashboardReader" runat="server" Mode="employee" />
 </asp:Panel>
</asp:Content>
