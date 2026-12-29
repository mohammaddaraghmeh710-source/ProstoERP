<%@ Control Language="VB" AutoEventWireup="false" CodeBehind="SystemAdminWorkspace.ascx.vb" Inherits="CRM.SystemAdminWorkspace" %>
<script id="systemAdminConfiguration" type="application/json"><%= ConfigurationJson %></script>
<div id="systemAdminWorkspace" class="crm-types">
 <asp:Button ID="reloadAdmin" runat="server" ClientIDMode="Static" Text="تحديث البيانات" CausesValidation="false" UseSubmitBehavior="false" style="display:none" OnClick="Reload_Click" />
 <asp:Button ID="loadHistory" runat="server" ClientIDMode="Static" Text="سجل الحركات" CausesValidation="false" UseSubmitBehavior="false" style="display:none" OnClick="History_Click" />
 <div data-admin-notice role="status" aria-live="polite"></div>
 <div class="modal fade" id="systemAdminConfirm" tabindex="-1" aria-labelledby="systemAdminConfirmTitle"><div class="modal-dialog modal-dialog-centered"><div class="modal-content"><div class="modal-header"><h2 class="modal-title h5" id="systemAdminConfirmTitle">تأكيد العملية</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق"></button></div><div class="modal-body"><p data-confirm-message class="mb-0"></p></div><div class="modal-footer"><button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إلغاء</button><button type="button" class="btn btn-danger" data-confirm-action>تأكيد</button></div></div></div></div>
</div>
<script src="/assets/js/crm-list.js?v=20261219b"></script>
<script src="/assets/js/system-administration.js?v=20261222b"></script>
<% If Request.QueryString("lang") = "en" Then %>
<script src="/assets/js/system-admin-en.js?v=2"></script>
<% End If %>
