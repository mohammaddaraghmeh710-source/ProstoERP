<%@ Page Title="الشكاوى والاقتراحات" Language="VB" MasterPageFile="~/Site.Master" Inherits="CRM.SupportEmployeePage" %>
<asp:Content ID="supportHead" ContentPlaceHolderID="HeadContent" runat="server">
<link rel="stylesheet" href="/assets/vendor/fonts/fontawesome.css" />
<link rel="stylesheet" href="/assets/vendor/libs/datatables-bs5/datatables.bootstrap5.css" />
<link rel="stylesheet" href="/assets/css/crm.css?v=20260913c" />
<link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c" />
<link rel="stylesheet" href="/assets/vendor/libs/bs-stepper/bs-stepper.css" />
<style>
.crm-types .card-header .card-header-tabs[role="tablist"] { margin: 0; position: relative; z-index: 1; flex-wrap: wrap; }
.crm-types .card-header-tabs .nav-link { white-space: normal; }
.crm-types #ERPTable .type-record-name { min-width: 0; overflow-wrap: anywhere; }
</style>
<script defer src="/assets/js/feedback-wizard.js"></script>
<script defer src="/assets/js/support-desk.js?v=2"></script>
</asp:Content>
<asp:Content ID="supportBody" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:Literal ID="SupportContent" runat="server" /></asp:Content>
