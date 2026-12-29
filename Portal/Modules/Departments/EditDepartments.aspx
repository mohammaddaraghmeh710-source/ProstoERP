<%@ Page Title="" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="EditDepartments.aspx.vb" Inherits="CRM.EditDepartments" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="cc11" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:UpdatePanel ID="systemAdminPanel" runat="server" UpdateMode="Conditional"><ContentTemplate>

    <div class="container-xxl flex-grow-1 container-p-y organization-editor">
        <div class="card mb-3">
            <h5 class="card-header">تعديل القسم</h5>
            <div class="card-body">

                <div class="row g-3">

                    <asp:UpdatePanel ID="upBrandsBranches" class="row" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>

                            <!-- العلامة التجارية -->
                            <div class="col-md-6">
                                <label class="form-label">العلامة التجارية</label>
                                <asp:DropDownList
                                    ID="ddlBrands"
                                    runat="server"
                                    CssClass="form-select"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlBrands_SelectedIndexChanged">
                                </asp:DropDownList>
                            </div>

                            <!-- الفرع -->
                            <div class="col-md-6">
                                <label class="form-label">الفرع</label>
                                <asp:DropDownList
                                    ID="ddlBranch"
                                    runat="server"
                                    CssClass="form-select">
                                </asp:DropDownList>
                            </div>

                        </ContentTemplate>

                        <Triggers>
                            <asp:AsyncPostBackTrigger
                                ControlID="ddlBrands"
                                EventName="SelectedIndexChanged" />
                        </Triggers>
                    </asp:UpdatePanel>

                    <!-- الاسم بالعربية -->
                    <div class="col-md-6">
                        <div>
                            <label class="form-label">الاسم بالعربية</label>
                            <asp:TextBox ID="txtTitleAr" runat="server" MaxLength="200" CssClass="form-control" placeholder="اسم القسم بالعربية"></asp:TextBox>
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
                            <asp:TextBox ID="txtTitleEn" runat="server" MaxLength="200" CssClass="form-control" placeholder="اسم القسم بالإنجليزية"></asp:TextBox>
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

                    <!-- تفعيل القسم -->
                    <div class="col-lg-12 col-md-12 col-sm-12 col-xs-12">
                        <label class="switch switch-square">
                            <input type="checkbox" id="cbIsActive" runat="server" class="switch-input" />
                            <span class="switch-toggle-slider">
                                <span class="switch-on"><i class="bx bx-check"></i></span>
                                <span class="switch-off"><i class="bx bx-x"></i></span>
                            </span>
                            <span class="switch-label">تفعيل القسم</span>
                        </label>
                    </div>

                </div>
                <!-- /row -->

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
                                <div class="swal2-html-container" id="swal2-html-container" style="display: block;">تم التعديل بنجاح!</div>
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
