<%@ Page Title="الأكاديمية التعليمية" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" Inherits="CRM.EmployeeAcademy" %>
<asp:Content ID="academyHead" ContentPlaceHolderID="HeadContent" runat="server">
 <link rel="stylesheet" href="/Modules/Employees/academy-demo.css?v=11" />
 <link rel="stylesheet" href="/Modules/Academy/training.css?v=3" />
</asp:Content>
<asp:Content ID="academyPage" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
 <main class="container-xxl" id="academyDemo" dir="rtl" data-token="<%: Token %>">
  <div id="assessmentArea"></div>
  <div id="demoScreen" tabindex="-1"><p role="status" class="p-4">جارٍ تحميل المسارات التعليمية…</p></div>
 </main>
 <script src="/Modules/Academy/enrollment.js?v=8" defer></script>
 <script src="/Modules/Academy/training.js?v=10" defer></script>
</asp:Content>
