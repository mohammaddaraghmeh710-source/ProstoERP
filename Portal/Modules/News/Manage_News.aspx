<%@ Page Title="إدارة الأخبار" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Manage_News.aspx.vb" Inherits="CRM.Manage_News" %>
<%@ Register TagPrefix="uc" TagName="ContentManagement" Src="~/Controls/ContentManagement.ascx" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
<link rel="stylesheet" href="/assets/vendor/ckeditor5/49.1.0/ckeditor5-content.css" />
<link rel="stylesheet" href="/assets/css/system-guide-content.css?v=1" data-guide-editor-styles />
<link rel="stylesheet" href="/assets/css/system-guide-editor.css?v=13" />
<script src="/Modules/SystemGuides/guide-office-paste.js?v=10" defer></script>
<script src="/Modules/SystemGuides/guide-paragraph-tools.js?v=4" defer></script>
<script src="/Modules/SystemGuides/guide-editor.js?v=19" defer></script>
<link rel="stylesheet" href="/assets/vendor/fonts/fontawesome.css"/><link rel="stylesheet" href="/assets/vendor/libs/datatables-bs5/datatables.bootstrap5.css"/><link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/><link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/></asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1"><uc:ContentManagement ID="manager" runat="server"/></asp:Content>
