<%@ Page Title="تعديل - أنواع الإجازات" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Edit_HR_Vacations_Types.aspx.vb" Inherits="CRM.Edit_HR_Vacations_Types" %>
<%@ Register Src="../HR_Workflows/TypePolicy.ascx" TagPrefix="hr" TagName="PolicyFields" %>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server" />
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:UpdatePanel ID="systemAdminPanel" runat="server" UpdateMode="Conditional"><ContentTemplate>
    <div class="container-xxl flex-grow-1 container-p-y">
        <div class="card mb-4">
            <div class="card-body">
                <asp:Literal ID="litMessage" runat="server" />
                <div class="row g-3">
                    <div class="col-12"><h6 class="mb-0"><i class="bx bx-detail me-2 text-primary" aria-hidden="true"></i>بيانات النوع</h6></div>
                    <div class="col-sm-6">
                        <asp:Label runat="server" AssociatedControlID="txtCoreID" CssClass="form-label" Text="رقم النوع في النظام الأساسي *" />
                        <asp:TextBox ID="txtCoreID" runat="server" CssClass="form-control" MaxLength="11" dir="ltr" />
                    </div>
                    <div class="col-sm-6">
                        <asp:Label runat="server" AssociatedControlID="txtMaxValue" CssClass="form-label" Text="الحد الأقصى (أيام)" />
                        <asp:TextBox ID="txtMaxValue" runat="server" CssClass="form-control" MaxLength="12" dir="ltr" />
                        <small class="form-text">اتركه فارغًا إذا لم يوجد حد أقصى.</small>
                    </div>
                    <div class="col-sm-6">
                        <asp:Label runat="server" AssociatedControlID="txtNameAR" CssClass="form-label" Text="الاسم بالعربية *" />
                        <asp:TextBox ID="txtNameAR" dir="rtl" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                    <div class="col-sm-6">
                        <asp:Label runat="server" AssociatedControlID="txtNameEn" CssClass="form-label" Text="الاسم بالإنجليزية *" />
                        <asp:TextBox ID="txtNameEn" runat="server" CssClass="form-control" MaxLength="200" dir="ltr" />
                    </div>
                    <div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="txtOrder" CssClass="form-label" Text="الترتيب *" /><asp:TextBox ID="txtOrder" runat="server" TextMode="Number" CssClass="form-control" Text="0" min="0" MaxLength="10" dir="ltr" /></div>
                    <div class="col-sm-6 d-flex align-items-end pb-2" data-admin-flags="1">
                        <div class="form-check form-switch mb-0"><asp:CheckBox OnPreRender="StyleTypeSwitch" ID="chkIsActive" runat="server" Text=" تفعيل النوع" Checked="true" /></div>
                    </div>
                    <hr:PolicyFields ID="policyEditor" runat="server" />
<div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="chkAllowPast" CssClass="form-label" Text="السماح بالتقديم بأثر رجعي" /><asp:DropDownList ID="chkAllowPast" runat="server" CssClass="form-select"><asp:ListItem Value="0" Text="لا" /><asp:ListItem Value="1" Text="نعم" /></asp:DropDownList></div>
<div class="col-sm-6"><asp:Label runat="server" AssociatedControlID="chkAllowInsufficient" CssClass="form-label" Text="السماح بتجاوز الرصيد" /><asp:DropDownList ID="chkAllowInsufficient" runat="server" CssClass="form-select"><asp:ListItem Value="0" Text="لا" /><asp:ListItem Value="1" Text="نعم" /></asp:DropDownList></div>

                </div>
                <div class="col-12 d-flex gap-2 border-top mt-3 pt-3">
                <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click" Text="حفظ" />
                <a class="btn btn-outline-secondary" href="Manage_HR_Vacations_Types.aspx">إلغاء</a>
                </div>
            </div>
        </div>
    </div>
</ContentTemplate></asp:UpdatePanel></asp:Content>