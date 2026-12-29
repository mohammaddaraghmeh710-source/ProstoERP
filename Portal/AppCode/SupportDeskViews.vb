Imports System.Data
Imports System.Web

Friend NotInheritable Partial Class SupportDeskScreen
    Private Sub RenderList(customers As Boolean)
        Dim source = If(customers, "customers", "employees"), search = If(page.Request.HttpMethod = "POST", F("supportSearch"), Q("q"))
        If search.Length > 300 Then search = search.Substring(0, 300)
        Dim status = Num(If(page.Request.HttpMethod = "POST", F("supportStatus"), Q("status")))
        Dim current = If(page.Request.HttpMethod = "POST", 1, Math.Max(1, Math.Min(1000000, Num(Q("page")))))
        Dim rows = SupportDeskData.Listing(actor, customers, search, status, current)
        output.Append("<section class='card'><div class='card-header'><div class='d-flex flex-wrap align-items-center justify-content-between gap-2'><h2 class='h5 mb-0'>طلباتي</h2>" &
                      A("?view=new", "تقديم طلب جديد", "btn btn-primary"))
        output.Append("</div><div class='row g-2 mt-2'><div class='col-md'>" & Input("supportSearch", "بحث بعنوان الطلب أو رقمه", search, 300) &
                      "</div><div class='col-md-4'>" & StartSelect("supportStatus", "الحالة", False) &
                      Opt(0, "جميع الحالات", status) & Opt(1, "جديد", status) & Opt(2, "تم الرد", status) & Opt(3, "مغلق", status) &
                      "</select></div><div class='col-md-auto align-self-end'><button class='btn btn-label-primary' type='submit'>بحث</button></div></div></div>")
        If rows.Rows.Count = 0 Then
            output.Append("<p class='text-center text-muted py-3'>لا توجد طلبات مطابقة.</p>")
        Else
            output.Append("<div class='table-responsive'><table class='table table-hover align-middle'><thead><tr><th>الرقم</th><th>الطلب</th>" &
                          "<th>العلامة التجارية</th><th>الحالة</th><th>تاريخ التقديم</th></tr></thead><tbody>")
            For Each row As DataRow In rows.Rows
                output.Append("<tr><td>" & E(row("ID")) & "</td><td>" & A("?id=" & row("ID").ToString(), CStr(row("Title")), "fw-semibold") &
                    "<small class='text-muted d-block'>" & E(row("TypeName")) & "</small></td><td>" & E(row("Brand")) & "</td><td>" &
                    Badge(row("Status")) & "</td><td><span dir='ltr'>" & Stamp(row("CreatedUtc")) & "</span></td></tr>")
            Next
            output.Append("</tbody></table></div>")
        End If
        Dim nextPage = rows.Rows.Count > 0 AndAlso CLng(rows.Rows(0)("Total")) > current * 25
        If current > 1 OrElse nextPage Then
            Dim filter = "?source=" & source & "&q=" & HttpUtility.UrlEncode(search) & "&status=" & status & "&page="
            output.Append("<nav class='card-footer d-flex gap-2' aria-label='صفحات الطلبات'>")
            If current > 1 Then output.Append(A(filter & (current - 1), "السابق"))
            If nextPage Then output.Append(A(filter & (current + 1), "التالي"))
            output.Append("</nav>")
        End If
        output.Append("</section>")
    End Sub

    Private Sub RenderForm()
        If actor.Admin Then Throw New HttpException(403, "التقديم متاح للموظف والعميل.")
        Dim brands = SupportDeskData.Brands(actor)
        output.Append("<div class='mb-3'>" & A("", "العودة إلى طلباتي") & "</div>")
        If brands.Rows.Count = 0 Then
            output.Append("<div class='alert alert-warning'>لا توجد علامة تجارية فعّالة مرتبطة بحسابك.</div>")
            Return
        End If
        Dim brand = Num(F("supportBrand"))
        If brand = 0 AndAlso brands.Rows.Count = 1 Then brand = CInt(brands.Rows(0)("ID"))
        Dim operation As Guid
        If Not Guid.TryParseExact(F("supportOperation"), "N", operation) Then operation = Guid.NewGuid()
        output.Append("<section class='card'><div class='card-body'><h2 class='h5'>تقديم طلب جديد</h2><div class='bs-stepper wizard-numbered shadow-none' data-support-request data-feedback-wizard>" &
            "<div class='bs-stepper-header border-0 px-0 py-2'><div class='step active' data-feedback-indicator='0'><span class='step-trigger px-0'><span class='bs-stepper-circle'>1</span><span class='bs-stepper-label'>بيانات الطلب</span></span></div>" &
            "<div class='line'></div><div class='step' data-feedback-indicator='1'><span class='step-trigger px-0'><span class='bs-stepper-circle'>2</span><span class='bs-stepper-label'>المرفقات</span></span></div></div>" &
            "<p class='text-muted small' data-feedback-progress aria-live='polite'></p>" & Hidden("supportToken", token) & Hidden("supportOperation", operation.ToString("N")) &
            "<section data-feedback-step='0'><div class='row g-3'><div class='col-md-6'>" & StartSelect("supportBrand", "العلامة التجارية") & Opt(0, "اختر العلامة التجارية", brand))
        For Each row As DataRow In brands.Rows
            output.Append(Opt(row("ID"), row("Title_Ar"), brand))
        Next
        output.Append("</select></div>")
        If actor.Customer Then
            output.Append("<div class='col-md-6'>" & StartSelect("supportBranch", "الفرع (اختياري)", False) & Opt(0, "دون تحديد فرع", F("supportBranch")))
            For Each row As DataRow In SupportDeskData.Branches(actor).Rows
                output.Append(Opt(row("ID"), row("Title_Ar"), F("supportBranch"), " data-brand='" & E(row("BrandID")) & "'"))
            Next
            output.Append("</select></div>")
        End If
        output.Append("<div class='col-md-6'>" & StartSelect("supportType", "نوع الطلب") & Opt(0, "اختر النوع", F("supportType")))
        For Each row As DataRow In SupportDeskData.Catalog(False, True).AsEnumerable().Where(Function(t) brands.AsEnumerable().Any(Function(b) CInt(b("ID")) = CInt(t("BrandID"))))
            output.Append(Opt(row("ID"), row("NameAr"), F("supportType"), " data-brand='" & E(row("BrandID")) & "'"))
        Next
        output.Append("</select></div><div class='col-md-6'>" & StartSelect("supportTopic", "الموضوع") & Opt(0, "اختر الموضوع", F("supportTopic")))
        For Each row As DataRow In SupportDeskData.Catalog(True, True).AsEnumerable().Where(Function(t) brands.AsEnumerable().Any(Function(b) CInt(b("ID")) = CInt(t("BrandID"))))
            output.Append(Opt(row("ID"), row("NameAr"), F("supportTopic"), " data-brand='" & E(row("BrandID")) & "' data-type='" & E(row("TypeID")) & "'"))
        Next
        output.Append("</select></div><div class='col-12'>" & Input("supportTitle", "عنوان الطلب", F("supportTitle"), 300) &
            "</div><div class='col-12'>" & Area("supportDetails", "التفاصيل", F("supportDetails"), True) & "</div><div class='col-md-6'>" &
            StartSelect("supportPrivacy", "الهوية") & Opt("", "اختر طريقة عرض الهوية", F("supportPrivacy")) & Opt("visible", "إظهار هويتي", F("supportPrivacy")) &
            Opt("hidden", "إخفاء هويتي", F("supportPrivacy")) & "</select></div><div class='col-12'><p class='form-text'>عند إخفاء الهوية، تجنّب ذكر بياناتك الشخصية في النص أو المرفقات. سيصلك الرد في حسابك.</p></div></div></section>" &
            "<section data-feedback-step='1' hidden><label class='form-label' for='supportFiles'>المرفقات (اختياري)</label>" &
            "<input class='form-control' id='supportFiles' name='supportFiles' type='file' multiple accept='.pdf,.doc,.docx,.xls,.xlsx,.jpg,.jpeg,.png,.gif' aria-describedby='supportFileHelp'>" &
            "<p class='form-text' id='supportFileHelp'>PDF أو Word أو Excel أو صور. حتى 5 ملفات، 10 ميجابايت لكل ملف.</p></section>" &
            "<div class='d-flex flex-wrap gap-2 mt-4 pt-3 border-top'><button type='button' class='btn btn-label-secondary' data-feedback-prev hidden>السابق</button>" &
            "<button type='button' class='btn btn-primary' data-feedback-next>التالي</button>" & Button("new", "إرسال الطلب", meta:=" data-feedback-submit hidden") & "</div></div></div></section>")
    End Sub

    Private Sub RenderDetail(id As Integer)
        Dim row = SupportDeskData.Detail(actor, id)
        If page.Request.HttpMethod = "GET" Then SupportDeskData.RecordAccess(actor, id, 2)
        output.Append("<div class='d-flex flex-wrap justify-content-between mb-3'><h2 class='h5'>الطلب رقم " & id &
                      "</h2>" & A("", "العودة إلى الطلبات") & "</div>")
        If Q("sent") = "1" Then output.Append("<div class='alert alert-success' role='status'>أُرسل طلبك إلى إدارة النظام.</div>")
        output.Append("<div class='row g-3'><aside class='col-lg-4'><section class='card'><div class='card-body'><h3 class='h5'>بيانات الطلب</h3>" &
                      Badge(row("Status")) & "<dl class='mt-3 mb-0'>")
        For Each field In New Dictionary(Of String, String) From {{"Brand", "العلامة التجارية"}, {"Branch", "الفرع"}, {"TypeName", "النوع"}, {"Topic", "الموضوع"}}
            If Not row.IsNull(field.Key) Then output.Append("<dt>" & E(field.Value) & "</dt><dd>" & E(row(field.Key)) & "</dd>")
        Next
        output.Append("<dt>الهوية</dt><dd>" & If(CBool(row("Anonymous")), "هوية مخفية", E(row("Applicant"))) & "</dd><dt>تاريخ التقديم</dt><dd>" &
            Stamp(row("CreatedUtc")) & "</dd></dl></div></section></aside><div class='col-lg-8'><section class='card mb-3'><div class='card-body'><h3 class='h5'>" &
            E(row("Title")) & "</h3><p class='text-break' style='white-space:pre-wrap'>" & E(row("Details")) & "</p>")
        Dim files = SupportDeskData.Attachments(actor, id, 0)
        If files.Rows.Count > 0 Then
            output.Append("<h4 class='h6'>المرفقات</h4><ul class='list-group list-group-flush'>")
            For Each file As DataRow In files.Rows
                output.Append("<li class='list-group-item px-0'><a href='/SupportAttachment.ashx?id=" & E(file("ID")) & "'><i class='bx bx-paperclip me-1' aria-hidden='true'></i>" &
                              E(file("DisplayName")) & "</a></li>")
            Next
            output.Append("</ul>")
        End If
        output.Append("</div></section><section class='card mb-3'><div class='card-body'><h3 class='h5'>ردود إدارة النظام</h3>")
        Dim events = SupportDeskData.Events(actor, id)
        If events.Rows.Count = 0 Then output.Append("<p class='text-muted mb-0'>لم يصل رد بعد.</p>")
        Dim labels As String() = {"", "تقديم الطلب", "اطلاع", "رد", "إغلاق الطلب", "تنزيل مرفق"}
        For Each item As DataRow In events.Rows
            output.Append("<div class='border-top pt-3 mt-3'><div class='d-flex flex-wrap justify-content-between gap-2'><strong>" &
                labels(CInt(item("EventType"))) & " · " & E(item("ActorName")) & "</strong><small class='text-muted' dir='ltr'>" & Stamp(item("CreatedUtc")) & "</small></div>")
            If Not item.IsNull("Body") Then output.Append("<p class='text-break mb-0 mt-2' style='white-space:pre-wrap'>" & E(item("Body")) & "</p>")
            output.Append("</div>")
        Next
        output.Append("</div></section>")
        output.Append("</div></div>")
    End Sub

End Class
