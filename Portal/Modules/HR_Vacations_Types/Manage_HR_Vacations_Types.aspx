<%@ Page Title="أنواع الإجازات" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Manage_HR_Vacations_Types.aspx.vb" Inherits="CRM.Manage_HR_Vacations_Types" %>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server" />
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"><asp:UpdatePanel ID="systemAdminPanel" runat="server" UpdateMode="Conditional"><ContentTemplate>
    <div class="container-xxl flex-grow-1 container-p-y hr-type-list">
        <div class="card mb-4">
            <div class="card-header d-flex justify-content-between align-items-center flex-wrap gap-2">
                <h5 class="card-title mb-0">أنواع الإجازات</h5>
                <a class="btn btn-primary" href="Add_HR_Vacations_Types.aspx"><i class="bx bx-plus me-2"></i>إضافة نوع جديد</a>
            </div>
            <div class="card-body">
                <asp:Literal ID="litMessage" runat="server" />
                <asp:Panel ID="pnlSearch" runat="server" DefaultButton="btnSearch" CssClass="row g-2 mb-3">
                    <div class="col-md-6">
                        <asp:Label runat="server" AssociatedControlID="txtKeyword" CssClass="form-label" Text="البحث بالاسم" />
                        <asp:TextBox ID="txtKeyword" runat="server" CssClass="form-control" MaxLength="200" placeholder="الاسم بالعربية أو الإنجليزية" />
                    </div>
                    <div class="col-md-3">
                        <asp:Label runat="server" AssociatedControlID="ddlStatus" CssClass="form-label" Text="الحالة" />
                        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select">
                            <asp:ListItem Text="الكل" Value="-1" />
                            <asp:ListItem Text="فعال" Value="1" />
                            <asp:ListItem Text="موقوف" Value="0" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-3 d-flex gap-2 align-items-end">
                        <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-secondary" OnClick="btnSearch_Click" Text="بحث" />
                        <asp:LinkButton ID="btnClear" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnClear_Click" Text="إعادة تعيين" />
                    </div>
                </asp:Panel>
                <div class="table-responsive">
                    <table id="ERPTable" class="ERP_ProstoTBL card-list-table table table-bordered dt-responsive nowrap">
                        <thead><tr><th>الترتيب</th><th>رقم النظام الأساسي</th><th>الاسم</th><th>العلامة التجارية</th><th>الحد الأقصى (أيام)</th><th>التقديم بتاريخ قديم</th><th>تجاوز الرصيد</th><th>الحالة</th><th>سير العمل</th><th>الإجراءات</th></tr></thead>
                        <tbody>
                            <asp:ListView ID="lstData" runat="server" OnItemCommand="lstData_ItemCommand">
                                <LayoutTemplate><asp:PlaceHolder ID="ItemPlaceHolder" runat="server" /></LayoutTemplate>
                                <ItemTemplate>
                                    <tr data-admin-name='<%#: CRM.SystemAdministrationUI.SearchName(Container.DataItem) %>' data-admin-id='<%#: Eval("ID") %>' data-admin-active='<%# CRM.SystemAdministrationUI.State(Container.DataItem) %>'>
                                        <td data-title="الترتيب"><%#: Eval("Sort_Order") %></td>
                                        <td data-title="رقم النظام الأساسي"><%#: Eval("Core_ID") %><small class="d-block text-muted" title="تاريخ الإنشاء"><%#: Eval("AddedDate", "{0:yyyy/MM/dd}") %></small></td>
                                        <td data-title="الاسم"><strong><%#: Eval("Name_AR") %></strong><small class="d-block text-muted" dir="ltr"><%#: Eval("Name_En") %></small></td>
                                        <td data-title="العلامة التجارية"><%#: If(IsDBNull(Eval("BrandID")), "غير محددة", Convert.ToString(Eval("BrandName"))) %></td>
                                        <td data-title="الحد الأقصى (أيام)"><%#: Eval("Max_Value", "{0:0}") %></td>
                                        <td data-title="التقديم بتاريخ قديم"><%#: If(CBool(Eval("AllowPastDate")), "نعم", "لا") %></td><td data-title="تجاوز الرصيد"><%#: If(CBool(Eval("AllowInsufficientBalance")), "نعم", "لا") %></td><td data-title="الحالة"><%#: If(Convert.ToBoolean(Eval("Is_Active")), "فعال", "موقوف") %></td>
                                        <td data-title="سير العمل"><a class="btn btn-sm btn-label-primary" href='../HR_Workflows/ManageVacationWorkflows.aspx?type=<%#: Eval("ID") %>'><i class="bx bx-git-branch me-1" aria-hidden="true"></i><%#: If(CInt(Eval("RouteCount"))=0, "إعداد المسار", "المسارات الفعالة (" & Eval("RouteCount").ToString() & ")") %></a></td>
                                        <td data-title="الإجراءات">
                                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-label-secondary" Text="تعديل" NavigateUrl='<%# "Edit_HR_Vacations_Types.aspx?ID=" & Eval("ID") %>' />
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-label-warning" CommandName="Deactivate" CommandArgument='<%#: Eval("ID") %>' Visible='<%# Convert.ToBoolean(Eval("Is_Active")) %>' Text="إيقاف" CausesValidation="false" />
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-label-success" CommandName="Activate" CommandArgument='<%#: Eval("ID") %>' Visible='<%# Not Convert.ToBoolean(Eval("Is_Active")) %>' Text="تفعيل" CausesValidation="false" />
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-label-danger" CommandName="DeleteItem" CommandArgument='<%#: Eval("ID") %>' Text="حذف" CausesValidation="false" OnClientClick="return confirm('هل تريد حذف هذا النوع؟');" />
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:ListView>
                        </tbody>
                    </table>
                </div>
                <asp:Label ID="lblEmpty" runat="server" CssClass="d-block text-center text-muted py-3" Text="لا توجد عناصر مطابقة للبحث." Visible="false" />
            </div>
        </div>
    </div>
</ContentTemplate></asp:UpdatePanel></asp:Content>