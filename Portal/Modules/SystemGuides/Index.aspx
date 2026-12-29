<%@ Page Title="دليل العمل" Language="VB" MasterPageFile="~/Site.Master" Inherits="CRM.InformationPagesPage" %>
<%@ Register TagPrefix="uc" TagName="GuideReader" Src="~/Controls/SystemGuideReader.ascx" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent"><link rel="stylesheet" href="/assets/css/crm.css" /><link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c" /><link rel="stylesheet" href="/assets/vendor/ckeditor5/49.1.0/ckeditor5-content.css" />
    <link rel="stylesheet" href="/assets/css/system-guide-content.css?v=1" />
    <link rel="stylesheet" href="/assets/css/system-guide-reader.css?v=15" />    <link rel="stylesheet" href="/assets/css/system-guide-admin.css?v=22" />
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1"><div class="guide-admin"><uc:GuideReader runat="server" /></div></asp:Content>
