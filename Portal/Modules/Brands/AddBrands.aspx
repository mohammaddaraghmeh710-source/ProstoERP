<%@ Page Title="" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="AddBrands.aspx.vb" Inherits="CRM.AddBrands" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="cc11" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:UpdatePanel ID="systemAdminPanel" runat="server" UpdateMode="Conditional"><ContentTemplate>

    <div class="container-xxl flex-grow-1 container-p-y organization-editor">
        <div class="card mb-3">
            <h5 class="card-header">اضافة علامة تجارية جديدة</h5>
            <div class="card-body">

                <div class="row g-3">
                    <!-- الاسم بالعربية -->
                    <div class="col-md-6">
                        <div>
                            <label class="form-label">الاسم بالعربية</label>
                            <asp:TextBox ID="txtFullNameAr" runat="server" MaxLength="50" CssClass="form-control" placeholder="الاسم العلامة التجارية بالعربية"></asp:TextBox>
                            <div id="txtFullNameArValidation" class="form-text m-0">
                                <asp:RequiredFieldValidator ID="RequiredFieldValidator8" runat="server"
                                    ControlToValidate="txtFullNameAr"
                                    SetFocusOnError="true" Font-Size="Small"
                                    ErrorMessage="حقل اجباري"
                                    ForeColor="red"
                                    ValidationGroup="SaveForm"
                                    Display="Dynamic"></asp:RequiredFieldValidator>
                            </div>
                        </div>
                    </div>

                    <!-- الاسم بالانجليزية -->
                    <div class="col-md-6">
                        <div>
                            <label class="form-label">الاسم بالانجليزية</label>
                            <asp:TextBox ID="txtFullNameEn" runat="server" MaxLength="50" CssClass="form-control" placeholder="الاسم العلامة التجارية بالانجليزية"></asp:TextBox>
                            <div id="txtFullNameEnValidation" class="form-text m-0">
                                <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server"
                                    ControlToValidate="txtFullNameEn"
                                    SetFocusOnError="true" Font-Size="Small"
                                    ErrorMessage="حقل اجباري"
                                    ForeColor="red"
                                    ValidationGroup="SaveForm"
                                    Display="Dynamic"></asp:RequiredFieldValidator>
                            </div>
                        </div>
                    </div>

                    <!-- شعار العلامة التجارية -->
                    <div class="col-12">
                        <div class="form-example-int">
                            <div class="form-group">
                                <label class="form-label">شعار العلامة التجارية</label>
                                <div class="nk-int-st">
                                    <div class="form-group">
                                        <div class="col-sm-9" style="width: 100%">
                                            <ajaxToolkit:AjaxFileUpload AutoStartUpload="true" ID="TaskVideoAr" AllowedFileTypes="jpeg,jpg,png"
                                                MaximumNumberOfFiles="1" MaxFileSize="100024" runat="server"
                                                OnUploadComplete="TaskVideoAr_UploadComplete"
                                                OnUploadStart="TaskVideoAr_UploadStart" />

                                            <span class="form-text d-block mt-2">يمكن تحميل الملفات من نوع (jpeg,jpg,png)</span>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>

                </div> <!-- /row -->

                <div class="d-flex flex-wrap gap-2 border-top mt-3 pt-3">
                    <asp:Button ID="btnSave" OnClick="btnSave_Click" runat="server" ValidationGroup="SaveForm" CssClass="btn btn-primary" Text="حفظ" />
                    <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-label-secondary" Text="اغلاق" OnClick="btnCancel_Click" />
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
                                <div class="swal2-html-container" id="swal2-html-container" style="display: block;">تمت الاضافة بنجاح!</div>
                            </div>
                            <div class="text-center m-4">
                                <asp:Button ID="btnClosePopup" runat="server" Text="اغلاق" CssClass="btn btn-primary" OnClick="btnClosePopup_Click" />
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
