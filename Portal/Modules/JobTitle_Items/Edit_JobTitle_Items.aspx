<%@ Page Title="" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Edit_JobTitle_Items.aspx.vb" Inherits="CRM.Edit_JobTitle_Items" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="cc11" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <script defer src="/assets/js/tool-suppliers.js?v=20261024maintenance"></script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:UpdatePanel ID="systemAdminPanel" runat="server" UpdateMode="Conditional"><ContentTemplate>

    <div class="container-xxl flex-grow-1 container-p-y organization-editor">
        <div class="card mb-3">
            <h5 class="card-header">تعديل أداة / عنصر لمحطة تعريفية</h5>

            <div class="card-body">

                <!-- ID -->
                <asp:HiddenField ID="hdnID" runat="server" />

                <h6 class="mb-3">الهيكل التنظيمي (إجباري)</h6>

                <div class="row g-3 mb-3">

                    <!-- Brand -->
                    <div class="col-12 col-sm-6">
                        <label class="form-label">العلامة التجارية</label>
                        <asp:DropDownList ID="ddlBrand" runat="server" data-tool-brand="true" CssClass="form-select"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlBrand_SelectedIndexChanged"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvBrand" runat="server"
                                ControlToValidate="ddlBrand" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                    <!-- Branch -->
                    <div class="col-12 col-sm-6">
                        <label class="form-label">الفرع</label>
                        <asp:DropDownList ID="ddlBranch" runat="server" CssClass="form-select"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlBranch_SelectedIndexChanged"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvBranch" runat="server"
                                ControlToValidate="ddlBranch" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                    <!-- Department -->
                    <div class="col-12 col-sm-6">
                        <label class="form-label">القسم</label>
                        <asp:DropDownList ID="ddlDepartment" runat="server" CssClass="form-select"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlDepartment_SelectedIndexChanged"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvDepartment" runat="server"
                                ControlToValidate="ddlDepartment" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                    <!-- JobTitle -->
                    <div class="col-12 col-sm-6">
                        <label class="form-label">المحطة التعريفية</label>
                        <asp:DropDownList ID="ddlJobTitle" runat="server" CssClass="form-select"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvJobTitle" runat="server"
                                ControlToValidate="ddlJobTitle" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                </div>

                <hr class="my-3" />

                <h6 class="mb-3">بيانات الأداة</h6>

                <div class="row g-3">

                    <!-- رقم الأداة -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">رقم الأداة</label>
                        <asp:TextBox ID="txtToolNumber" runat="server" CssClass="form-control" MaxLength="100" placeholder="رقم الأداة"></asp:TextBox>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvToolNumber" runat="server"
                                ControlToValidate="txtToolNumber"
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic"></asp:RequiredFieldValidator>
                        </div>
                    </div>

                    <!-- نوع الأداة -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">نوع الأداة</label>
                        <asp:DropDownList ID="ddlItemType" runat="server" CssClass="form-select"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvItemType" runat="server"
                                ControlToValidate="ddlItemType" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                    <!-- الشركة الموردة -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">الشركة الموردة</label>
                        <asp:DropDownList ID="ddlSupplier" runat="server" data-tool-suppliers="true" CssClass="form-select"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvSupplier" runat="server"
                                ControlToValidate="ddlSupplier" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                    <!-- عميل الصيانة -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">عميل الصيانة</label>
                        <asp:DropDownList ID="ddlMaintenanceCompany" runat="server" data-tool-maintenance="true" CssClass="form-select"></asp:DropDownList>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvMaintenance" runat="server"
                                ControlToValidate="ddlMaintenanceCompany" InitialValue=""
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic" />
                        </div>
                    </div>

                    <!-- العنوان بالعربية -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">العنوان بالعربية</label>
                        <asp:TextBox ID="txtTitleAr" runat="server" CssClass="form-control" MaxLength="200"></asp:TextBox>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvTitleAr" runat="server"
                                ControlToValidate="txtTitleAr"
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic"></asp:RequiredFieldValidator>
                        </div>
                    </div>

                    <!-- العنوان بالإنجليزية -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">العنوان بالإنجليزية</label>
                        <asp:TextBox ID="txtTitleEn" runat="server" CssClass="form-control" MaxLength="200"></asp:TextBox>
                        <div class="form-text m-0">
                            <asp:RequiredFieldValidator ID="rfvTitleEn" runat="server"
                                ControlToValidate="txtTitleEn"
                                ErrorMessage="حقل اجباري" ValidationGroup="SaveForm"
                                ForeColor="Red" Display="Dynamic"></asp:RequiredFieldValidator>
                        </div>
                    </div>

                    <!-- IsActive -->
                    <div class="col-12 col-md-6">
                        <label class="form-label">الحالة</label>
                        <asp:DropDownList ID="ddlIsActive" runat="server" CssClass="form-select">
                            <asp:ListItem Text="نشط" Value="1"></asp:ListItem>
                            <asp:ListItem Text="غير نشط" Value="0"></asp:ListItem>
                        </asp:DropDownList>
                    </div>

                </div>

                <asp:CustomValidator ID="cvSupplier" runat="server" Display="Dynamic"
                    CssClass="text-danger d-block" ValidationGroup="SaveForm"
                    ErrorMessage="يرجى اختيار مورد فعال مرتبط بالعلامة التجارية المحددة." />
                <div class="d-flex flex-wrap gap-2 border-top mt-3 pt-3">
                    <asp:Button ID="btnSave" runat="server" Text="حفظ التعديل" CssClass="btn btn-primary"
                        ValidationGroup="SaveForm" OnClick="btnSave_Click" />
                    <asp:Button ID="btnCancel" runat="server" Text="إغلاق" CssClass="btn btn-label-secondary"
                        OnClick="btnCancel_Click" />
                </div>

                <%-- Popup --%>
                <asp:Panel ID="PanelPopUp" Width="100%" runat="server" Style="display:none;" DefaultButton="btnClosePopup">
                    <div class="modal-dialog modal-dialog-centered" role="document">
                        <div class="modal-content">
                            <div class="text-center m-4">
                                <img src="/assets/img/Prosto/Success_Icon.png" />
                            </div>
                            <div class="modal-body">
                                <h2 class="text-center"><asp:Literal runat="server" ID="Literal1">شكراً لك!</asp:Literal></h2>
                                <div class="swal2-html-container" style="display:block;">تم التعديل بنجاح!</div>
                            </div>
                            <div class="text-center m-4">
                                <asp:Button ID="btnClosePopup" runat="server" Text="إغلاق" CssClass="btn btn-primary"
                                    OnClick="btnClosePopup_Click" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <cc11:ModalPopupExtender ID="LBLPOP_ModalPopupExtender" runat="server"
                    PopupControlID="PanelPopUp" TargetControlID="LBLPOP"
                    BackgroundCssClass="OpacityBG" />
                <asp:Label ID="LBLPOP" runat="server" />

            </div>
        </div>
    </div>

    <script type="text/javascript">

    </script>

</ContentTemplate></asp:UpdatePanel></asp:Content>
