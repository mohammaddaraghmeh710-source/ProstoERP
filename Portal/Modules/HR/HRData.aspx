<%@ Page Title="بيانات HR" Language="vb" AutoEventWireup="false" Async="true" AsyncTimeout="240" MasterPageFile="~/Site.Master" CodeBehind="HRData.aspx.vb" Inherits="CRM.HRData" %>
<asp:Content ID="head" ContentPlaceHolderID="HeadContent" runat="server"><style>.hr-catalog-table td{white-space:pre-wrap;overflow-wrap:anywhere;max-width:32rem;min-width:9rem}.hr-catalog-table th{white-space:nowrap}</style></asp:Content>
<asp:Content ID="body" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
 <div class="container-xxl container-p-y" dir="rtl">
  <div class="d-flex align-items-center gap-3 mb-4"><span class="avatar"><span class="avatar-initial rounded bg-label-primary"><i class="bx bx-data"></i></span></span><div><h1 class="h4 mb-1">بيانات HR</h1><p class="text-muted mb-0">أنواع الإجازات والمغادرات من نظام الموارد البشرية</p></div></div>
  <asp:UpdatePanel ID="upCatalog" runat="server" UpdateMode="Conditional"><ContentTemplate>
   <div class="card mb-4"><div class="card-body"><div class="row g-3 align-items-end">
    <div class="col-md-5"><asp:Label runat="server" AssociatedControlID="ddlBrand" CssClass="form-label" Text="العلامة التجارية" /><asp:DropDownList ID="ddlBrand" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="BrandChanged" /></div>
   </div></div></div>
   <asp:Panel ID="pnlResults" runat="server" EnableViewState="false"><asp:Literal ID="litMessage" runat="server" /><div class="card"><div class="card-header"><h2 class="h6 mb-0">أنواع الإجازات والمغادرات</h2></div><div class="card-body"><asp:Literal ID="litResults" runat="server" /></div></div></asp:Panel>
  </ContentTemplate></asp:UpdatePanel>
  <asp:UpdateProgress runat="server" AssociatedUpdatePanelID="upCatalog" DisplayAfter="150"><ProgressTemplate><div class="alert alert-info" role="status">جارٍ استرجاع تعريفات HR…</div></ProgressTemplate></asp:UpdateProgress>
 </div>
</asp:Content>
