<%@ Control Language="VB" Inherits="CRM.HRPolicyFields" %>
<div class="col-12"><h6 class="mb-0 pt-3 border-top"><i class="bx bx-buildings me-2 text-primary" aria-hidden="true"></i>نطاق التطبيق والرصيد</h6></div>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Brand" CssClass="form-label" Text="العلامة التجارية *" />
    <asp:DropDownList ID="Brand" runat="server" CssClass="form-select" DataTextField="Title_Ar" DataValueField="ID">
    </asp:DropDownList>
</div>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Bucket" CssClass="form-label" Text="الرصيد المطلوب" />
    <asp:DropDownList ID="Bucket" runat="server" CssClass="form-select">
        <asp:ListItem Value="default" Text="الرصيد الحالي" />
        <asp:ListItem Value="annual" Text="سنوي" />
        <asp:ListItem Value="sick" Text="مرضي" />
        <asp:ListItem Value="independent" Text="مستقل" />
        <asp:ListItem Value="none" Text="لا يتطلب رصيدًا" />
    </asp:DropDownList>
    <small class="form-text d-block">تستخدم الأنواع المرتبطة برصيد القيمة الحالية لحين ربط ERP.</small>
</div>
<div class="col-12"><h6 class="mb-0 pt-3 border-top"><i class="bx bx-calendar me-2 text-primary" aria-hidden="true"></i>المهل ومتطلبات الطلب</h6></div>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Advance" CssClass="form-label" Text="الحد الأدنى للتقديم المسبق (أيام)" />
    <asp:TextBox ID="Advance" runat="server" CssClass="form-control" dir="ltr" TextMode="Number" Text="0" min="0" />
    <small class="form-text d-block">صفر يسمح بالتقديم اليوم.</small>
</div>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="PastLimit" CssClass="form-label" Text="حد التقديم بأثر رجعي (أيام)" />
    <asp:TextBox ID="PastLimit" runat="server" CssClass="form-control" dir="ltr" TextMode="Number" min="1" placeholder="بدون حد" />
    <small class="form-text d-block">عند السماح بأثر رجعي فقط.</small>
</div>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Attachment" CssClass="form-label" Text="المرفقات" />
    <asp:DropDownList ID="Attachment" runat="server" CssClass="form-select">
        <asp:ListItem Value="0" Text="اختيارية" />
        <asp:ListItem Value="1" Text="إلزامية" />
    </asp:DropDownList>
</div>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Alternate" CssClass="form-label" Text="الموظف البديل" />
    <asp:DropDownList ID="Alternate" runat="server" CssClass="form-select">
        <asp:ListItem Value="optional" Text="اختياري" />
        <asp:ListItem Value="required" Text="إلزامي" />
        <asp:ListItem Value="hidden" Text="عدم إظهار الحقل" />
    </asp:DropDownList>
</div>
<asp:Panel ID="HolidayField" runat="server" CssClass="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Holidays" CssClass="form-label" Text="العطلات الرسمية" />
    <asp:DropDownList ID="Holidays" runat="server" CssClass="form-select">
        <asp:ListItem Value="1" Text="احتساب العطلات ضمن المدة" />
        <asp:ListItem Value="0" Text="استثناء العطلات المسجلة للعلامة" />
    </asp:DropDownList>
    <small class="form-text d-block">عند غياب تقويم للعلامة تُحتسب جميع الأيام.</small>
</asp:Panel>
<div class="col-sm-6">
    <asp:Label runat="server" AssociatedControlID="Cancellation" CssClass="form-label" Text="السماح بطلب الإلغاء" />
    <asp:DropDownList ID="Cancellation" runat="server" CssClass="form-select">
        <asp:ListItem Value="0" Text="لا" />
        <asp:ListItem Value="1" Text="نعم" />
    </asp:DropDownList>
    <small class="form-text d-block">إعداد محفوظ لمرحلة إدارة الإلغاء.</small>
</div>
