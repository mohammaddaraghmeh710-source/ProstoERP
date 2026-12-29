<%@ Page Title="متابعة الموظفين" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" Inherits="CRM.AcademyTracking" %>
<asp:Content ID="TrackingHead" runat="server" ContentPlaceHolderID="HeadContent">
 <link rel="stylesheet" href="/assets/vendor/libs/datatables-bs5/datatables.bootstrap5.css"/>
 <link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
 <link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/>
 <link rel="stylesheet" href="structure.css?v=3"/>
 <link rel="stylesheet" href="tracking.css?v=4"/>
</asp:Content>
<asp:Content ID="TrackingBody" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
 <main id="learnTrack" class="container-xxl flex-grow-1 container-p-y crm-shell crm-types" data-token="<%: Token %>" data-user="<%: CRM.SessionManager.GetInstance.Users.UserID %>">
  <div id="trHeader" class="type-page-header type-flex align-items-center justify-content-between flex-wrap gap-2"></div>
  <div id="trNotice" role="status" aria-live="polite" class="my-2"></div>
  <div id="trList" hidden></div>
  <div id="trProfile" hidden></div>
 </main>
 <script src="tracking.js?v=6" defer></script>
</asp:Content>
