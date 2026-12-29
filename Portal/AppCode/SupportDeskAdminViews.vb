Imports System.Data
Imports System.Globalization
Imports System.Web

Friend NotInheritable Partial Class SupportDeskScreen
    Private Const CatalogQuery As String = "?view=catalog"
    Private Const TableOpening As String = "<div class='card-datatable table-responsive'><table id='ERPTable' data-enhanced='1' class='ERP_ProstoTBL card-list-table table border-top crm-table'>"

    Private Sub AdminHeading(title As String, section As String)
        output.Append("<div class='type-page-header type-flex align-items-center justify-content-between'><h1 class='h4 mb-0'>" & E(title) &
            "</h1><nav aria-label='مسار التنقل'><ol class='breadcrumb mb-0'><li class='breadcrumb-item'>إدارة النظام</li><li class='breadcrumb-item active' aria-current='page'>" &
            E(section) & "</li></ol></nav></div>")
    End Sub

    Private Function AdminTab(query As String, label As String, active As Boolean) As String
        Return "<li class='nav-item'><a class='nav-link" & If(active, " active", "") & "' href='" & E(route & query) & "'" &
            If(active, " aria-current='page'", "") & ">" & E(label) & "</a></li>"
    End Function

    Private Sub Stat(title As String, total As Long, icon As String, color As String, width As String)
        output.Append("<div class='" & width & "'><div class='card type-stat-card h-100'><div class='card-body type-flex align-items-start justify-content-between'>" &
            "<div><span>" & E(title) & "</span><div class='type-stat-count'>" & total.ToString(CultureInfo.InvariantCulture) &
            "</div></div><span class='badge bg-label-" & color & " rounded type-stat-icon'><i class='bx bx-" & icon & "' aria-hidden='true'></i></span></div></div></div>")
    End Sub

    Private Shared Function Cell(label As String, html As String) As String
        Return "<td data-title='" & E(label) & "'>" & html & "</td>"
    End Function

    Private Function RowAction(query As String, label As String, icon As String) As String
        Return "<a class='btn btn-sm btn-icon type-row-action text-secondary' href='" & E(route & query) & "' title='" & E(label) &
            "' aria-label='" & E(label) & "' data-bs-toggle='tooltip'><i class='bx bx-" & icon & "' aria-hidden='true'></i></a>"
    End Function

    Private Function SearchField(placeholder As String, search As String) As String
        Return "<label class='visually-hidden' for='supportSearch'>" & E(placeholder) &
            "</label><input type='search' dir='auto' class='form-control' id='supportSearch' name='supportSearch' maxlength='300' placeholder='" &
            E(placeholder) & "' value='" & E(search) & "'>"
    End Function

    Private Function FilterActions(kind As String, reset As String) As String
        Return "<div class='col-auto type-flex gap-2'><button type='submit' name='supportFilter' value='" & kind &
            "' formnovalidate class='btn btn-icon btn-label-secondary' title='بحث' aria-label='بحث'><i class='bx bx-search' aria-hidden='true'></i></button>" &
            "<a href='" & E(route & reset) & "' class='btn btn-icon btn-label-secondary' title='إعادة تعيين' aria-label='إعادة تعيين'>" &
            "<i class='bx bx-reset' aria-hidden='true'></i></a></div>"
    End Function

    Private Shared Function FilterSelect(id As String, label As String) As String
        Return "<label class='visually-hidden' for='" & id & "'>" & E(label) &
            "</label><select class='form-select' id='" & id & "' name='" & id & "'>"
    End Function

    Private Function QuerySearch() As String
        Dim search = Q("q").Trim()
        Return If(search.Length > 300, search.Substring(0, 300), search)
    End Function

    Private Function AdminListQuery(customers As Boolean, Optional keepFilters As Boolean = True) As String
        Dim result = "?source=" & If(customers, "customers", "employees")
        If keepFilters Then result &= "&brand=" & Num(Q("brand")) & "&status=" & Num(Q("status")) & "&q=" & HttpUtility.UrlEncode(QuerySearch())
        Return result
    End Function

    Private Sub BrandOptions(brands As DataTable, selected As Integer)
        For Each brand As DataRow In brands.Rows
            output.Append(Opt(brand("ID"), brand("Title_Ar"), selected))
        Next
    End Sub

    Private Sub RenderAdminRequests(customers As Boolean)
        Dim search = QuerySearch(), status = Num(Q("status")), brand = Num(Q("brand"))
        Dim listingQuery = AdminListQuery(customers), resetQuery = AdminListQuery(customers, False)
        Dim current = Math.Max(1, Math.Min(1000000, Num(Q("page"))))
        Dim rows = SupportDeskData.Listing(actor, customers, search, status, current, brand)
        Dim counts = SupportDeskData.RequestCounts(actor, customers, brand).AsEnumerable().ToDictionary(Function(r) CInt(r("Status")), Function(r) CLng(r("Total")))
        Dim fresh As Long, replied As Long, closed As Long
        counts.TryGetValue(1, fresh)
        counts.TryGetValue(2, replied)
        counts.TryGetValue(3, closed)

        AdminHeading("إدارة الشكاوى والاقتراحات", "الطلبات")
        output.Append("<ul class='nav nav-tabs type-flex flex-row flex-wrap mb-4' aria-label='مصدر الطلبات'>" &
            AdminTab("?source=employees", "طلبات الموظفين", Not customers) &
            AdminTab("?source=customers", "طلبات العملاء", customers) & "</ul>")
        output.Append("<div class='row g-4 mb-4' aria-label='إحصائيات الطلبات'>")
        Stat("إجمالي الطلبات", fresh + replied + closed, "collection", "primary", "col-6 col-lg-3")
        Stat("جديدة", fresh, "time-five", "warning", "col-6 col-lg-3")
        Stat("تم الرد", replied, "message-square-check", "success", "col-6 col-lg-3")
        Stat("مغلقة", closed, "lock-alt", "secondary", "col-6 col-lg-3")
        output.Append("</div><section class='card'><div class='card-header type-filter-header'><h2 class='card-title h5 mb-0'>تصفية البحث</h2>" &
            "<div class='row g-3 align-items-center'><div class='col-12 col-lg'>" & SearchField("عنوان الطلب أو رقمه", search) &
            "</div><div class='col-12 col-sm'>" & FilterSelect("filterBrand", "العلامة التجارية") & Opt(0, "جميع العلامات التجارية", brand))
        BrandOptions(SupportDeskData.Brands(actor), brand)
        output.Append("</select></div><div class='col-12 col-sm'>" & FilterSelect("filterStatus", "الحالة") &
            Opt(0, "جميع الحالات", status) & Opt(1, "جديد", status) & Opt(2, "تم الرد", status) & Opt(3, "مغلق", status) & "</select></div>" &
            FilterActions("requests", resetQuery) & "</div></div>" &
            TableOpening &
            "<thead><tr><th scope='col'>الرقم</th><th scope='col'>الطلب</th><th scope='col'>العلامة التجارية</th><th scope='col'>الحالة</th>" &
            "<th scope='col'>تاريخ التقديم</th><th scope='col' data-orderable='false'>الإجراءات</th></tr></thead><tbody>")
        Dim context = listingQuery.Substring(1) & "&page=" & current
        For Each row As DataRow In rows.Rows
            Dim detail = "?id=" & row("ID").ToString() & "&" & context
            Dim title = "<div class='type-flex align-items-center gap-3'><span class='type-record-icon badge bg-label-primary rounded'>" &
                "<i class='bx bx-message-square-detail fs-4' aria-hidden='true'></i></span><div class='type-record-name'>" &
                A(detail, CStr(row("Title")), "fw-semibold text-body") & "<small class='d-block text-muted'>" & E(row("TypeName")) & "</small></div></div>"
            output.Append("<tr>" & Cell("الرقم", E(row("ID"))) & Cell("الطلب", title) & Cell("العلامة التجارية", E(row("Brand"))) &
                Cell("الحالة", Badge(row("Status"))) & Cell("تاريخ التقديم", "<span dir='ltr'>" & Stamp(row("CreatedUtc")) & "</span>") &
                Cell("الإجراءات", "<div class='type-flex type-row-actions'>" & RowAction(detail, "عرض الطلب رقم " & row("ID").ToString(), "show") & "</div>") & "</tr>")
        Next
        output.Append("</tbody></table></div>")
        If rows.Rows.Count = 0 Then output.Append("<p class='text-center text-muted my-4' role='status'>لا توجد طلبات مطابقة.</p>")
        Dim total = If(rows.Rows.Count = 0, 0L, CLng(rows.Rows(0)("Total")))
        If current > 1 OrElse total > current * 25 Then
            output.Append("<nav class='type-table-pagination' aria-label='صفحات الطلبات'><span class='small text-muted'>الصفحة " & current & "</span><div class='type-flex gap-2'>")
            If current > 1 Then output.Append(A(listingQuery & "&page=" & (current - 1), "السابق"))
            If total > current * 25 Then output.Append(A(listingQuery & "&page=" & (current + 1), "التالي"))
            output.Append("</div></nav>")
        End If
        output.Append("</section>")
    End Sub
    Private Function CatalogFilterQuery(topics As Boolean, Optional includeSearch As Boolean = True) As String
        Dim scope = CatalogQuery & "&catalog=" & If(topics, "topics", "types") & "&brand=" & Num(Q("brand"))
        If topics Then scope &= "&type=" & Num(Q("type"))
        If includeSearch Then scope &= "&state=" & HttpUtility.UrlEncode(Q("state")) & "&q=" & HttpUtility.UrlEncode(QuerySearch())
        Return scope
    End Function

    Private Function IsTopicCatalog() As Boolean
        Return Q("catalog") = "topics" OrElse (Q("catalog") = "" AndAlso Num(Q("type")) > 0)
    End Function

    Private Function CatalogAction(query As String, label As String, icon As String) As String
        Return "<a class='btn btn-icon text-secondary' href='" & E(route & query) & "' title='" & E(label) &
            "' aria-label='" & E(label) & "' data-bs-toggle='tooltip'><i class='fa-solid fa-" & icon & "' aria-hidden='true'></i></a>"
    End Function

    Private Sub RenderAdminCatalog()
        SupportDeskData.RequireAdmin(actor)
        Dim topics = IsTopicCatalog()
        Dim brand = Num(Q("brand")), type = If(topics, Num(Q("type")), 0)
        Dim brands = SupportDeskData.Brands(actor), types = SupportDeskData.Catalog(False, False).AsEnumerable().ToArray()
        Dim items = If(topics, SupportDeskData.Catalog(True, False).AsEnumerable().ToArray(), types)
        Dim inScope = items.Where(Function(row) (brand = 0 OrElse CInt(row("BrandID")) = brand) AndAlso
            (Not topics OrElse type = 0 OrElse CInt(row("TypeID")) = type)).ToArray()
        Dim scope = CatalogFilterQuery(topics)
        Dim search = QuerySearch(), state = Q("state")
        Dim comparer = CultureInfo.GetCultureInfo("ar-JO").CompareInfo
        Dim matching = inScope.Where(Function(r) (state <> "active" OrElse CBool(r("Active"))) AndAlso (state <> "inactive" OrElse Not CBool(r("Active"))) AndAlso
            (search = "" OrElse comparer.IndexOf(CStr(r("NameAr")), search, CompareOptions.IgnoreCase Or CompareOptions.IgnoreNonSpace) >= 0 OrElse
            comparer.IndexOf(CStr(r("NameEn")), search, CompareOptions.IgnoreCase Or CompareOptions.IgnoreNonSpace) >= 0)).ToArray()
        Dim typeNames = types.ToDictionary(Function(r) CInt(r("ID")), Function(r) CStr(r("NameAr")))
        Dim enabled = inScope.Count(Function(row) CBool(row("Active")))
        Dim pageScope = scope
        Dim label = If(topics, "موضوع طلب", "نوع طلب")
        AdminHeading(If(topics, "مواضيع الشكاوى والاقتراحات", "أنواع الشكاوى والاقتراحات"), "أنواع الطلبات ومواضيعها")
        If Q("saved") = "1" Then output.Append("<div class='alert alert-success' role='status'>تم حفظ البيانات بنجاح.</div>")
        If Q("removed") = "1" Then output.Append("<div class='alert alert-success' role='status'>تم الحذف بنجاح.</div>")
        Dim deleting = F("supportAction") = "deleteCatalog"
        If deleting AndAlso message IsNot Nothing Then output.Append("<div class='alert alert-danger' role='alert'>" & E(message) & "</div>")
        output.Append(Hidden("supportToken",token) & Hidden("supportDeleteID",0))
        output.Append("<ul class='nav nav-tabs type-flex flex-row flex-wrap mb-4' aria-label='تعريفات الطلبات'>" &
            AdminTab(CatalogQuery & "&catalog=types&brand=" & brand, "أنواع الطلبات", Not topics) &
            AdminTab(CatalogQuery & "&catalog=topics&brand=" & brand, "مواضيع الطلبات", topics) & "</ul>")
        output.Append("<div class='row g-4 mb-4' aria-label='إحصائيات التعريفات'>")
        Stat("إجمالي العناصر", inScope.Length, "category", "primary", "col-12 col-md-4")
        Stat("العناصر الفعالة", enabled, "check-circle", "success", "col-12 col-md-4")
        Stat("العناصر الموقوفة", inScope.Length - enabled, "pause-circle", "warning", "col-12 col-md-4")
        output.Append("</div><section class='card'><div class='card-header type-filter-header'><h2 class='card-title h5 mb-0'>تصفية البحث</h2>" &
            "<div class='row g-3 align-items-center' data-support-catalog-filter>" & Hidden("filterCatalog", If(topics, "topics", "types")) &
            "<div class='col-12 col-lg'>" & SearchField("الاسم بالعربية أو الإنجليزية", search) &
            "</div><div class='col-12 col-sm'>" & FilterSelect("filterBrand", "العلامة التجارية") & Opt(0, "جميع العلامات التجارية", brand))
        BrandOptions(brands, brand)
        output.Append("</select></div>")
        If topics Then
            output.Append("<div class='col-12 col-sm'>" & FilterSelect("filterType", "نوع الطلب") & Opt(0, "جميع أنواع الطلبات", type))
            For Each row In types
                output.Append(Opt(row("ID"), row("NameAr"), type, " data-brand='" & E(row("BrandID")) & "'"))
            Next
            output.Append("</select></div>")
        End If
        output.Append("<div class='col-12 col-sm'>" & FilterSelect("filterState", "الحالة") & Opt("", "جميع الحالات", state) &
            Opt("active", "فعال", state) & Opt("inactive", "موقوف", state) & "</select></div>" &
            FilterActions("catalog", CatalogQuery & "&catalog=" & If(topics, "topics", "types")) & "</div></div>" &
            "<div id='pnlTableActions' class='type-flex type-toolbar-controls align-items-center'><a class='btn btn-primary' href='" &
            E(route & pageScope & "&editor=add") & "'><i class='bx bx-plus me-2' aria-hidden='true'></i>إضافة " & label & "</a></div>" &
            TableOpening & "<thead><tr><th scope='col'>الرقم</th><th scope='col'>الاسم</th><th scope='col'>العلامة التجارية</th>" &
            If(topics, "<th scope='col'>نوع الطلب</th>", "") & "<th scope='col'>الترتيب</th><th scope='col'>الحالة</th><th scope='col' data-orderable='false'>الإجراءات</th></tr></thead><tbody>")
        For Each row In matching
            Dim editLink = pageScope & "&edit=" & row("ID").ToString()
            Dim rowType As String = ""
            If topics Then typeNames.TryGetValue(CInt(row("TypeID")), rowType)
            Dim name = "<div class='type-flex align-items-center gap-3'><span class='type-record-icon badge bg-label-primary rounded'>" &
                "<i class='bx bx-" & If(topics, "list-ul", "category") & " fs-4' aria-hidden='true'></i></span><div class='type-record-name'>" &
                "<span class='fw-semibold'>" & E(row("NameAr")) & "</span><small class='d-block text-muted' dir='auto'>" &
                E(row("NameEn")) & "</small></div></div>"
            Dim actions = CatalogAction(editLink, "تعديل " & CStr(row("NameAr")), "pen-to-square")
            If Not topics Then actions &= CatalogAction(CatalogQuery & "&catalog=topics&brand=" & row("BrandID").ToString() &
                "&type=" & row("ID").ToString(), "عرض مواضيع " & CStr(row("NameAr")), "list-ul")
            actions &= "<button type='button' class='btn btn-icon text-danger' data-admin-destructive data-bs-toggle='modal' data-bs-target='#catalogDelete' data-catalog-id='" & CInt(row("ID")) & "' data-catalog-title='" & E(row("NameAr")) & "' title='حذف' aria-label='حذف " & E(row("NameAr")) & "'><i class='fa-solid fa-trash-can' aria-hidden='true'></i></button>"
            output.Append("<tr>" & Cell("الرقم", E(row("ID"))) & Cell("الاسم", name) & Cell("العلامة التجارية", E(row("BrandName"))) &
                If(topics, Cell("نوع الطلب", E(rowType)), "") & Cell("الترتيب", E(row("SortOrder"))) &
                Cell("الحالة", If(CBool(row("Active")), "<span class='badge bg-label-success'>فعال</span>", "<span class='badge bg-label-secondary'>موقوف</span>")) &
                Cell("الإجراءات", "<div class='type-flex type-row-actions catalog-actions'>" & actions & "</div>") & "</tr>")
        Next
        output.Append("</tbody></table></div>")
        output.Append("</section><script src='/assets/js/crm-list.js?v=20261021suppliers'></script>")
        output.Append("<div class='modal fade' id='catalogDelete' tabindex='-1' aria-labelledby='catalogDeleteTitle'><div class='modal-dialog modal-dialog-centered'><div class='modal-content'>" &
            "<div class='modal-header'><h2 class='modal-title h5' id='catalogDeleteTitle'>تأكيد الحذف</h2><button type='button' class='btn-close' data-bs-dismiss='modal' aria-label='إغلاق'></button></div>" &
            "<div class='modal-body'>هل تريد حذف " & label & " «<strong data-catalog-name></strong>»؟</div><div class='modal-footer'>" &
            "<button type='button' class='btn btn-label-secondary' data-bs-dismiss='modal'>إلغاء</button>" &
            Button("deleteCatalog","حذف","btn btn-danger"," formnovalidate disabled data-catalog-confirm") & "</div></div></div></div>")
        If deleting Then Return
        Dim editId = Num(Q("edit"))
        If editId = 0 AndAlso Q("editor") <> "add" AndAlso message Is Nothing Then Return
        Dim item = items.FirstOrDefault(Function(row) CInt(row("ID")) = editId)
        If editId > 0 AndAlso item Is Nothing Then Throw New HttpException(404, "العنصر غير متاح.")
        CatalogEditor(topics, brand, type, brands, types, item, pageScope)
    End Sub

    Private Sub CatalogEditor(topics As Boolean, brand As Integer, type As Integer, brands As DataTable, types As DataRow(), item As DataRow, closeQuery As String)
        Dim creating = item Is Nothing
        Dim id = If(creating, 0, CInt(item("ID")))
        Dim label = If(creating, "إضافة ", "تعديل ") & If(topics, "موضوع طلب", "نوع طلب")
        Dim titleAr = If(message IsNot Nothing, F("supportAr"), If(creating, "", CStr(item("NameAr"))))
        Dim titleEn = If(message IsNot Nothing, F("supportEn"), If(creating, "", CStr(item("NameEn"))))
        Dim position = If(message IsNot Nothing, F("supportOrder"), If(creating, "0", item("SortOrder").ToString()))
        Dim active = If(message IsNot Nothing, F("supportActive") = "1", creating OrElse CBool(item("Active")))
        brand = If(creating, If(message IsNot Nothing, Num(F("supportBrand")), brand), CInt(item("BrandID")))
        If topics Then type = If(creating, If(message IsNot Nothing, Num(F("supportType")), type), CInt(item("TypeID")))
        OpenEditor("supportCatalogEditor", label, closeQuery)
        output.Append("<div data-support-catalog-editor>" & Hidden("supportEdit", id) &
            "<section class='crm-form-section'><h3 class='crm-section-title h6'>التصنيف</h3>")
        If creating Then
            output.Append("<div class='mb-3'>" & StartSelect("supportBrand", "العلامة التجارية *", False) & Opt(0, "اختر العلامة التجارية", brand))
            BrandOptions(brands, brand)
            output.Append("</select></div>")
            If topics Then
                output.Append("<div class='mb-3'>" & StartSelect("supportType", "نوع الطلب *", False) & Opt(0, "اختر النوع", type))
                For Each row In types
                    output.Append(Opt(row("ID"), row("NameAr"), type, " data-brand='" & E(row("BrandID")) & "'"))
                Next
                output.Append("</select></div>")
            End If
        Else
            output.Append(Hidden("supportBrand", brand) & "<p class='mb-2'><strong>العلامة التجارية</strong> · " & E(item("BrandName")) & "</p>")
            If topics Then
                Dim parent = types.FirstOrDefault(Function(row) CInt(row("ID")) = type)
                output.Append(Hidden("supportType", type) & "<p class='mb-0'><strong>نوع الطلب</strong> · " & If(parent Is Nothing, "", E(parent("NameAr"))) & "</p>")
            End If
        End If
        output.Append("</section><section class='crm-form-section'><h3 class='crm-section-title h6'>بيانات العنصر</h3>" &
            "<div class='mb-3'>" & Input("supportAr", "الاسم بالعربية *", titleAr, 200, "rtl") & "</div><div class='mb-3'>" &
            Input("supportEn", "الاسم بالإنجليزية *", titleEn, 200, "ltr") & "</div><div class='row g-3'><div class='col-sm-6'>" &
            "<label class='form-label' for='supportOrder'>الترتيب *</label><input class='form-control' name='supportOrder' id='supportOrder' type='number' min='0' max='2147483647' required value='" &
            E(position) & "'></div><div class='col-sm-6 d-flex align-items-end'><label class='d-inline-flex align-items-center gap-2 py-2 mb-0'>" &
            "<input type='checkbox' class='form-check-input m-0' name='supportActive' id='supportActive' value='1'" & If(active," checked","") & ">تفعيل " & If(topics,"الموضوع","النوع") & "</label></div></div></section>" &
            "<div class='admin-footer type-flex flex-wrap gap-2 mt-4'>" & Button("catalog", "حفظ") & "<button type='button' class='btn btn-label-secondary' data-bs-dismiss='offcanvas'>إلغاء</button>" & "</div></div></div></div>")
    End Sub

    Private Sub OpenEditor(id As String, title As String, closeQuery As String)
        output.Append("<div class='offcanvas offcanvas-end type-editor crm-editor-wide' tabindex='-1' id='" & id &
            "' aria-labelledby='" & id & "Title' data-support-editor data-return-url='" & E(route & closeQuery) & "'>" &
            "<div class='offcanvas-header border-bottom'><h2 class='offcanvas-title h5' id='" & id & "Title'>" & E(title) &
            "</h2><button type='button' class='btn-close text-reset' data-bs-dismiss='offcanvas' aria-label='إغلاق'></button></div><div class='offcanvas-body'>")
        If message IsNot Nothing Then output.Append("<div class='alert alert-danger' tabindex='-1' role='alert' data-support-editor-error>" & E(message) & "</div>")
    End Sub
    Private Sub RenderAdminDetail(id As Integer)
        Dim row = SupportDeskData.Detail(actor, id)
        Dim customers = CBool(row("Customer")), listing = AdminListQuery(customers) & "&page=" & Math.Max(1, Num(Q("page")))
        Dim view = "?id=" & id & "&" & listing.Substring(1)
        If page.Request.HttpMethod = "GET" AndAlso Q("editor") <> "reply" Then SupportDeskData.RecordAccess(actor, id, 2)
        AdminHeading("الطلب رقم " & id, If(customers, "طلبات العملاء", "طلبات الموظفين"))
        If Q("saved") = "1" Then output.Append("<div class='alert alert-success' role='status'>تم حفظ الإجراء.</div>")
        output.Append("<div class='type-flex type-toolbar-controls align-items-center justify-content-between mb-3'>" &
            A(listing, "العودة إلى الطلبات"))
        If CInt(row("Status")) <> 3 Then
            output.Append("<a class='btn btn-primary' href='" & E(route & view & "&editor=reply") &
                "'><i class='bx bx-reply me-2' aria-hidden='true'></i>الرد على الطلب</a>")
        End If
        output.Append("</div><div class='row g-4'><aside class='col-12 col-lg-4'><section class='card'><div class='card-header border-bottom type-flex justify-content-between align-items-center'>" &
            "<h2 class='h6 mb-0'>بيانات الطلب</h2>" & Badge(row("Status")) & "</div><div class='card-body pt-3'><dl class='mb-0'>")
        For Each field In New Dictionary(Of String, String) From {{"Brand", "العلامة التجارية"}, {"Branch", "الفرع"}, {"TypeName", "النوع"}, {"Topic", "الموضوع"}}
            If Not row.IsNull(field.Key) Then output.Append("<dt class='text-muted fw-normal small'>" & E(field.Value) & "</dt><dd>" & E(row(field.Key)) & "</dd>")
        Next
        output.Append("<dt class='text-muted fw-normal small'>الهوية</dt><dd>" & If(CBool(row("Anonymous")), "هوية مخفية", E(row("Applicant"))) &
            "</dd><dt class='text-muted fw-normal small'>تاريخ التقديم</dt><dd class='mb-0'><span dir='ltr'>" & Stamp(row("CreatedUtc")) &
            "</span></dd></dl></div></section></aside><div class='col-12 col-lg-8'><section class='card'>" &
            "<div class='card-header border-bottom pb-0'><ul class='nav nav-tabs card-header-tabs' role='tablist' aria-label='عرض الطلب'>" &
            "<li class='nav-item' role='presentation'><button class='nav-link active' type='button' id='supportDetailsTab' data-bs-toggle='tab' data-bs-target='#supportDetails' role='tab' aria-controls='supportDetails' aria-selected='true'>الطلب والردود</button></li>" &
            "<li class='nav-item' role='presentation'><button class='nav-link' type='button' id='supportHistoryTab' data-bs-toggle='tab' data-bs-target='#supportHistory' role='tab' aria-controls='supportHistory' aria-selected='false'>سجل الحركات</button></li></ul></div>" &
            "<div class='tab-content p-0'><div class='tab-pane fade show active' id='supportDetails' role='tabpanel' aria-labelledby='supportDetailsTab' tabindex='0'><div class='card-body'>" &
            "<h2 class='h5' dir='auto'>" & E(row("Title")) & "</h2><p class='text-break' dir='auto' style='white-space:pre-wrap'>" & E(row("Details")) & "</p>")
        Dim files = SupportDeskData.Attachments(actor, id, 0)
        If files.Rows.Count > 0 Then
            output.Append("<h3 class='h6 mt-4'>المرفقات</h3><div class='list-group list-group-flush'>")
            For Each file As DataRow In files.Rows
                output.Append("<a class='list-group-item list-group-item-action px-0' href='/SupportAttachment.ashx?id=" & E(file("ID")) &
                    "'><i class='bx bx-paperclip me-2' aria-hidden='true'></i><bdi>" & E(file("DisplayName")) & "</bdi></a>")
            Next
            output.Append("</div>")
        End If
        Dim events = SupportDeskData.Events(actor, id), replies = events.AsEnumerable().Where(Function(item) CInt(item("EventType")) = 3).ToArray()
        output.Append("<h3 class='h6 mt-4'>الردود</h3>")
        If replies.Length = 0 Then output.Append("<p class='text-muted mb-0'>لم يُرسل رد بعد.</p>")
        For Each reply In replies
            output.Append("<article class='border-top pt-3 mt-3'><div class='type-flex justify-content-between gap-2 flex-wrap'><strong>" &
                E(reply("ActorName")) & "</strong><small class='text-muted' dir='ltr'>" & Stamp(reply("CreatedUtc")) &
                "</small></div><p class='text-break mb-0 mt-2' dir='auto' style='white-space:pre-wrap'>" & E(reply("Body")) & "</p></article>")
        Next
        output.Append("</div></div><div class='tab-pane fade' id='supportHistory' role='tabpanel' aria-labelledby='supportHistoryTab' tabindex='0'>" &
            "<div class='table-responsive'><table class='table crm-table'><thead><tr><th scope='col'>الحركة</th><th scope='col'>منفّذ الحركة</th><th scope='col'>التاريخ</th></tr></thead><tbody>")
        Dim labels As String() = {"", "تقديم الطلب", "اطلاع", "رد", "إغلاق الطلب", "تنزيل مرفق"}
        For Each item As DataRow In events.Rows
            output.Append("<tr>" & Cell("الحركة", labels(CInt(item("EventType")))) & Cell("منفّذ الحركة", E(item("ActorName"))) &
                Cell("التاريخ", "<span dir='ltr'>" & Stamp(item("CreatedUtc")) & "</span>") & "</tr>")
        Next
        output.Append("</tbody></table></div></div></div></section></div></div>")
        If CInt(row("Status")) <> 3 AndAlso (Q("editor") = "reply" OrElse message IsNot Nothing) Then
            OpenEditor("supportReplyEditor", "الرد على الطلب", view)
            output.Append(Hidden("supportToken", token) & Hidden("supportVersion", Convert.ToBase64String(DirectCast(row("Revision"), Byte()))) &
                "<section class='crm-form-section'>" & Area("supportReply", "الرد الظاهر لصاحب الطلب", F("supportReply")) & "</section>" &
                "<div class='type-flex flex-wrap gap-2 mt-4'>" & Button("reply", "إرسال الرد") &
                Button("close", "حفظ وإغلاق الطلب", "btn btn-label-primary") & A(view, "إلغاء") & "</div></div></div>")
        End If
    End Sub
End Class
