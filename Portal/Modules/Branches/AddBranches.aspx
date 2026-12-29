<%@ Page Title="" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="AddBranches.aspx.vb" Inherits="CRM.AddBranches" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="cc11" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:UpdatePanel ID="systemAdminPanel" runat="server" UpdateMode="Conditional"><ContentTemplate>

    <div class="container-xxl flex-grow-1 container-p-y organization-editor">
        <div class="card mb-3">
            <h5 class="card-header">إضافة فرع جديد</h5>
            <div class="card-body">

                <div class="row g-3">
                    <!-- اختيار العلامة التجارية -->
                    <div class="col-md-4">
                        <div>
                            <asp:Label runat="server" AssociatedControlID="ddlBrand" AutoPostBack="true" OnSelectedIndexChanged="BrandChanged" CssClass="form-label">العلامة التجارية *</asp:Label>
                            <asp:DropDownList ID="ddlBrand" AutoPostBack="true" OnSelectedIndexChanged="BrandChanged" runat="server" CssClass="form-select">
                            </asp:DropDownList>
                            <div class="form-text m-0">
                                <asp:RequiredFieldValidator ID="RequiredFieldValidatorBrand" runat="server"
                                    ControlToValidate="ddlBrand"
                                    InitialValue=""
                                    SetFocusOnError="true" Font-Size="Small"
                                    ErrorMessage="حقل اجباري"
                                    ForeColor="red"
                                    ValidationGroup="SaveForm"
                                    Display="Dynamic"></asp:RequiredFieldValidator>
                            </div>
                        </div>
                    </div>
                    <div class="col-md-4">
                        <asp:Label runat="server" AssociatedControlID="ddlRegion" CssClass="form-label">المنطقة *</asp:Label>
                        <asp:DropDownList ID="ddlRegion" runat="server" CssClass="form-select" aria-required="true" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlRegion" InitialValue="" SetFocusOnError="true"
                            ErrorMessage="اختر منطقة فعالة للفرع" CssClass="text-danger small" ValidationGroup="SaveForm" Display="Dynamic" />
                    </div>

                    <div class="col-md-4">
                        <asp:Label runat="server" AssociatedControlID="ddlBranchType" CssClass="form-label">نوع الفرع *</asp:Label>
                        <asp:DropDownList ID="ddlBranchType" runat="server" CssClass="form-select" aria-required="true" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlBranchType" InitialValue="" SetFocusOnError="true"
                            ErrorMessage="اختر نوع الفرع" CssClass="text-danger small" ValidationGroup="SaveForm" Display="Dynamic" />
                    </div>

                    <!-- الاسم بالعربية -->
                    <div class="col-md-6">
                        <div>
                            <label class="form-label">الاسم بالعربية</label>
                            <asp:TextBox ID="txtTitleAr" runat="server" MaxLength="200" CssClass="form-control" placeholder="اسم الفرع بالعربية"></asp:TextBox>
                            <div class="form-text m-0">
                                <asp:RequiredFieldValidator ID="RequiredFieldValidatorTitleAr" runat="server"
                                    ControlToValidate="txtTitleAr"
                                    SetFocusOnError="true" Font-Size="Small"
                                    ErrorMessage="حقل اجباري"
                                    ForeColor="red"
                                    ValidationGroup="SaveForm"
                                    Display="Dynamic"></asp:RequiredFieldValidator>
                            </div>
                        </div>
                    </div>

                    <!-- الاسم بالإنجليزية -->
                    <div class="col-md-6">
                        <div>
                            <label class="form-label">الاسم بالإنجليزية</label>
                            <asp:TextBox ID="txtTitleEn" runat="server" MaxLength="200" CssClass="form-control" placeholder="اسم الفرع بالإنجليزية"></asp:TextBox>
                            <div class="form-text m-0">
                                <asp:RequiredFieldValidator ID="RequiredFieldValidatorTitleEn" runat="server"
                                    ControlToValidate="txtTitleEn"
                                    SetFocusOnError="true" Font-Size="Small"
                                    ErrorMessage="حقل اجباري"
                                    ForeColor="red"
                                    ValidationGroup="SaveForm"
                                    Display="Dynamic"></asp:RequiredFieldValidator>
                            </div>
                        </div>
                    </div>

                </div> <!-- /row -->

                <div class="d-flex flex-wrap gap-2 border-top mt-3 pt-3">
                    <asp:Button ID="btnSave" OnClick="btnSave_Click" runat="server" ValidationGroup="SaveForm" CssClass="btn btn-primary" Text="حفظ" />
                    <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-label-secondary" Text="إغلاق" OnClick="btnCancel_Click" />
                </div>

                <%--Start_Popup--%>
                <asp:Panel ID="PanelPopUp" Width="100%" runat="server" Style="display: none;" DefaultButton="btnClosePopup">
                    <div class="modal-dialog modal-dialog-centered" role="document">
                        <div class="modal-content">
                            <div class="text-center m-4">
                                <img src="/assets/img/Prosto/Success_Icon.png" />
                            </div>
                            <div class="modal-body">
                                <h2 class="text-center">
                                    <asp:Literal runat="server" ID="Literal1">شكراً لك!</asp:Literal>
                                </h2>
                                <div class="swal2-html-container" id="swal2-html-container" style="display: block;">تمت الإضافة بنجاح!</div>
                            </div>
                            <div class="text-center m-4">
                                <asp:Button ID="btnClosePopup" runat="server" Text="إغلاق" CssClass="btn btn-primary" OnClick="btnClosePopup_Click" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <cc11:ModalPopupExtender ID="LBLPOP_ModalPopupExtender" PopupControlID="PanelPopUp"
                    BackgroundCssClass="OpacityBG" runat="server" TargetControlID="LBLPOP">
                </cc11:ModalPopupExtender>
                <asp:Label ID="LBLPOP" runat="server" />
                <%--End_Popup--%>

            </div>
        </div>
    </div>

</ContentTemplate></asp:UpdatePanel></asp:Content>
