<%@ Page Title="الشاشات الترحيبية" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" Inherits="CRM.SplashPage" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
<link rel="stylesheet" href="/assets/css/crm.css?v=20260913c"/>
<link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c"/>
<link rel="stylesheet" href="splash.css?v=2"/>
<script src="view.js?v=4" defer></script>
<script src="manage.js?v=7" defer></script>
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
<div id="splashCms" class="container-xxl flex-grow-1 container-p-y crm-shell crm-types" data-token="<%: Session("SplashAdmin") %>">
 <div class="type-page-header type-flex align-items-center justify-content-between flex-wrap gap-2">
  <h1 class="h4 mb-0" id="spTitle" tabindex="-1"></h1>
  <nav><ol class="breadcrumb mb-0"><li class="breadcrumb-item" id="spArea"></li><li class="breadcrumb-item active" id="spTrail"></li></ol></nav>
 </div>
 <div role="alert" tabindex="-1" id="spMessage" hidden></div>
 <div id="spWork"></div>
 <dialog id="spConfirm" class="card p-4 border-0 shadow" style="max-width:min(92vw,420px);position:fixed;margin:auto" aria-labelledby="spQuestion" hidden>
  <h2 class="h5" id="spQuestion"></h2><p id="spItem"></p>
  <div class="d-flex justify-content-end gap-2"><button type="button" id="spCancel" class="btn btn-label-secondary" autofocus></button><button type="button" id="spRemove" class="btn btn-danger"></button></div>
 </dialog>
</div>
</asp:Content>

