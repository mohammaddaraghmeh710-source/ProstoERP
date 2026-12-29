<%@ Page Title="الشكاوى والاقتراحات" Language="VB" MasterPageFile="~/Customer.Master" Inherits="CRM.SupportCustomerPage" %>
<asp:Content ID="supportHead" ContentPlaceHolderID="HeadContent" runat="server">
<link rel="stylesheet" href="/assets/vendor/libs/bs-stepper/bs-stepper.css" />
<script defer src="/assets/js/feedback-wizard.js"></script>
<script defer src="/assets/js/support-desk.js"></script>
</asp:Content>
<asp:Content ID="supportBody" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:Literal ID="SupportContent" runat="server" /></asp:Content>
