<%@ Page Title="دليل العمل" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Manage.aspx.vb" Inherits="CRM.SystemGuides" %>
<%@ Register TagPrefix="ucNotes" TagName="GuideNotes" Src="~/Controls/SystemGuideNotes.ascx" %>
<%@ Register TagPrefix="uc" TagName="GuideMediaPreview" Src="~/Controls/SystemGuideMediaPreview.ascx" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
    <link rel="stylesheet" href="/assets/css/system-guide-content.css?v=1" data-guide-editor-styles />
    <link rel="stylesheet" href="/assets/css/system-guide-editor.css?v=13" />
    <script src="guide-office-paste.js?v=10" defer></script>
    <script src="guide-paragraph-tools.js?v=4" defer></script>
    <script src="guide-editor.js?v=19" defer></script>
    <link rel="stylesheet" href="/assets/vendor/libs/datatables-bs5/datatables.bootstrap5.css" />
    <link rel="stylesheet" href="/assets/css/crm.css?v=20260913c" />
    <link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c" />
    <style>
        #ERPTable_wrapper #pnlTableActions { padding: 0 !important; }
        #ERPTable_wrapper .dataTables_filter { flex: 1 1 18rem; min-width: 0; }
        #ERPTable_wrapper .dataTables_filter label,
        #ERPTable_wrapper .dataTables_filter input { width: 100%; direction: rtl; text-align: right; }
    </style>
    <link rel="stylesheet" href="/assets/css/system-guide-admin.css?v=23" />
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">

    <div class="container-xxl flex-grow-1 container-p-y crm-shell crm-types guide-admin" dir="rtl">
        <div class="type-page-header type-flex flex-wrap align-items-center justify-content-between gap-2">
            <h1 class="h4 mb-0"><asp:Literal ID="pageTitle" runat="server" Mode="Encode" Text="تصنيفات دليل العمل" /></h1>
            <div class="type-flex flex-wrap gap-2">
            <% If CurrentCategory.HasValue Then %>
            <button type="button" class="btn btn-label-primary guide-note-trigger" data-guide-note data-note-kind="category" data-note-target="<%: CurrentCategory.Value %>" aria-label="ملاحظات التصنيف" title="الملاحظات"><i class="bx bx-bell" aria-hidden="true"></i><span class="badge bg-danger" data-guide-note-count="category:<%: CurrentCategory.Value %>"><%: CRM.SystemGuideNotes.CountFor("category",CurrentCategory.Value) %></span></button>
            <% End If %>
                <asp:HyperLink ID="parentLink" runat="server" CssClass="btn guide-action-icon guide-back btn-label-secondary" Text="العودة" Visible="false" />
                <span class="guide-action-icon guide-add guide-input-action"><asp:Button ID="addCategory" runat="server" Text="إضافة تصنيف" CssClass="btn btn-primary" OnClick="OpenNew" OnClientClick="if (openNewGuideEditor(this, false)) return false;" UseSubmitBehavior="false" /></span>
                <a class="btn btn-label-primary" href="Levels.aspx"><i class="bx bx-layer me-1" aria-hidden="true"></i>مستويات الدليل</a>
                <span class="guide-action-icon guide-add guide-input-action"><asp:Button ID="addGuideEmpty" runat="server" Text="إضافة دليل عمل" CssClass="btn btn-label-primary" OnClick="OpenGuide" OnClientClick="if (openNewGuideEditor(this, true)) return false;" Visible="false" UseSubmitBehavior="false" /></span>
            </div>
        </div>
        <asp:Literal ID="message" runat="server" EnableViewState="false" />
        <asp:Panel ID="categorySearch" runat="server" CssClass="card mb-4">
            <div class="card-header"><input id="guideSearch" type="search" class="form-control" maxlength="200" dir="rtl" aria-label="البحث عن تصنيف بالاسم بالعربية أو الإنجليزية" placeholder="اسم التصنيف بالعربية أو الإنجليزية" /></div>
        </asp:Panel>
        <asp:Panel ID="categoryEditor" runat="server" ClientIDMode="Static" CssClass="offcanvas offcanvas-end type-editor" tabindex="-1" aria-labelledby="guideEditorTitle">
            <div class="offcanvas-header border-bottom">
                <h2 class="offcanvas-title h5" id="guideEditorTitle"><asp:Literal ID="editorTitle" runat="server" Text="إضافة تصنيف" /></h2>
                <button type="button" class="btn-close text-reset" data-bs-dismiss="offcanvas" aria-label="إغلاق"></button>
            </div>
            <div class="offcanvas-body">
                <asp:Panel ID="editorFields" runat="server">
                    <input type="hidden" name="guideCreateMode" id="guideCreateMode" value="<%= GuideCreationMode() %>" />
                    <asp:Literal ID="editorMessage" runat="server" EnableViewState="false" />
                    <div data-guide-wizard="<%= If(ViewState("EditCategoryID") Is Nothing AndAlso ViewState("EditGuideID") Is Nothing, "true", "false") %>">
                    <div data-guide-progress class="small text-muted mb-3" role="status"></div>
                    <div data-guide-data>
                    <fieldset data-guide-content-mode class="mb-3" hidden>
                        <legend class="h6" style="font-family: inherit">طريقة إضافة دليل العمل</legend>
                        <label class="form-check mb-2"><input type="radio" class="form-check-input" name="guideContentMode" value="sections" <%= If(Request.Form("guideContentMode") = "content", "", "checked") %> /> إضافة دليل عمل مع أقسام</label>
                        <label class="form-check"><input type="radio" class="form-check-input" name="guideContentMode" value="content" <%= If(Request.Form("guideContentMode") = "content", "checked", "") %> /> إضافة دليل عمل مع المحتوى</label>
                    </fieldset>
                    <asp:Panel ID="brandField" runat="server" CssClass="mb-3">
                        <asp:Label runat="server" AssociatedControlID="categoryBrand" CssClass="form-label" Text="العلامة التجارية *" />
                        <asp:DropDownList ID="categoryBrand" runat="server" CssClass="form-select" />
                    </asp:Panel>
                    <div class="mb-3"><asp:Label runat="server" ID="labelAr" AssociatedControlID="categoryAr" CssClass="form-label" Text="اسم التصنيف بالعربية *" /><asp:TextBox ID="categoryAr" runat="server" CssClass="form-control" MaxLength="200" dir="rtl" data-guide-editor-focus="true" /></div>
                    <div class="mb-3"><asp:Label runat="server" ID="labelEn" AssociatedControlID="categoryEn" CssClass="form-label" Text="اسم التصنيف بالإنجليزية *" /><asp:TextBox ID="categoryEn" runat="server" CssClass="form-control" MaxLength="200" dir="ltr" /></div>
                    <div class="mb-3"><asp:Label runat="server" ID="labelOrder" AssociatedControlID="categoryOrder" CssClass="form-label" Text="الترتيب *" /><asp:TextBox ID="categoryOrder" runat="server" CssClass="form-control" TextMode="Number" min="0" Text="0" /></div>
                    <fieldset data-guide-initial-content hidden disabled>
                        <legend class="h6" style="font-family: inherit">محتوى القسم الأول</legend>
                        <div class="mb-3"><asp:Label runat="server" AssociatedControlID="initialDetailsAr" CssClass="form-label" Text="التفاصيل بالعربية *" /><asp:TextBox runat="server" ID="initialDetailsAr" ClientIDMode="Static" ValidateRequestMode="Disabled" data-guide-rich-text="ar" CssClass="form-control" TextMode="MultiLine" Rows="5" dir="rtl" data-guide-required-details="true" /></div>
                        <div class="mb-3"><asp:Label runat="server" AssociatedControlID="initialDetailsEn" CssClass="form-label" Text="التفاصيل بالإنجليزية" /><asp:TextBox runat="server" ID="initialDetailsEn" ClientIDMode="Static" ValidateRequestMode="Disabled" data-guide-rich-text="en" CssClass="form-control" TextMode="MultiLine" Rows="5" dir="ltr" /></div>
                        <div class="mb-3"><asp:Label runat="server" AssociatedControlID="initialImages" CssClass="form-label" Text="الصور" /><asp:FileUpload runat="server" ID="initialImages" CssClass="form-control" AllowMultiple="true" accept=".jpg,.jpeg,.png" data-pending-list="initialImages-pending" data-file-kind="image" /><div id="initialImages-pending" class="list-group list-group-flush mt-2" aria-live="polite"></div></div>
                        <div class="mb-3"><asp:Label runat="server" AssociatedControlID="initialVideos" CssClass="form-label" Text="الفيديوهات" /><asp:FileUpload runat="server" ID="initialVideos" CssClass="form-control" AllowMultiple="true" accept=".mp4,.webm" data-pending-list="initialVideos-pending" data-file-kind="video" /><div id="initialVideos-pending" class="list-group list-group-flush mt-2" aria-live="polite"></div></div>
                        <p class="form-text">حتى 10 ملفات بإجمالي 50 ميغابايت.</p>
                    </fieldset>
                    </div>
                    <fieldset data-guide-levels hidden>
                        <legend class="h6">المستويات المسموح لها بالعرض</legend>
                        <p class="text-muted">حدد مستوى واحدًا على الأقل.</p>
                        <%= CreationLevels() %>
                    </fieldset>
                    <p data-guide-error class="text-danger mt-2 mb-0" role="alert" hidden></p>
                    <div class="guide-wizard-actions d-flex flex-nowrap align-items-center gap-2 my-3">
                        <button type="button" class="btn btn-primary" data-guide-next hidden>التالي</button>
                        <button type="button" class="btn btn-label-secondary" data-guide-back hidden>السابق</button>
                        <asp:Button ID="saveCategoryButton" runat="server" Text="حفظ" CssClass="btn btn-primary" OnClick="SaveCategory" />
                        <button type="button" class="btn btn-label-secondary" data-bs-dismiss="offcanvas">إلغاء</button>
                    </div>
                    </div>
                </asp:Panel>
            </div>
        </asp:Panel>
        <asp:Panel ID="emptyCategories" runat="server" CssClass="alert alert-info">لا توجد تصنيفات.</asp:Panel>
        <asp:Panel ID="categoryCards" runat="server" CssClass="row g-3">
            <asp:Repeater ID="categories" runat="server">
                <ItemTemplate>
                    <div class="col-12 col-sm-6 col-lg-3" data-guide-entry>
                        <article class="card type-stat-card border shadow-none h-100">
                            <div class="card-body p-3 d-flex flex-column">
                                <div class="type-record-name">
                                    <div class="d-flex align-items-start gap-2 mb-1">
                                        <div class="fs-4 fw-bold flex-shrink-0 lh-1"><span class="visually-hidden">الترتيب </span><span data-guide-position><%#: (Container.ItemIndex + 1).ToString("D2") %></span></div>
                                        <h2 class="h6 mb-0 text-break"><a class="stretched-link" data-guide-name href='<%# "Manage.aspx?category=" & CInt(Eval("ID")) %>'><%#: Eval("NameAr") %></a></h2>
                                    </div>
                                        <small class="d-block text-muted" data-guide-name dir="auto" style="text-align:right"><%#: Eval("NameEn") %></small>
                                        <asp:PlaceHolder runat="server" Visible='<%# Not CurrentCategory.HasValue %>'>
                                            <small class="d-block text-muted mt-1"><%#: If(Convert.IsDBNull(Eval("BrandName")), "علامة تجارية غير محددة", Eval("BrandName")) %></small>
                                        </asp:PlaceHolder>
                                    </div>
                                <div class="type-flex flex-wrap align-items-center justify-content-between gap-2 mt-auto pt-2">
                                    <div class="type-flex flex-wrap gap-2 small text-muted">
                                    <span class="d-inline-flex align-items-center gap-1"><i class="bx bx-git-branch" aria-hidden="true"></i>الفروع <strong class="text-body"><%#: Eval("ChildCount") %></strong></span>
                                    <span class="d-inline-flex align-items-center gap-1"><i class="bx bx-book-open" aria-hidden="true"></i>الأدلة <strong class="text-body"><%#: Eval("GuideCount") %></strong></span>
                                    </div>
                                    <div class="type-flex type-row-actions flex-shrink-0 position-relative" style="z-index:2">
<button type="button" class="btn btn-sm btn-label-primary guide-note-trigger" data-guide-note data-note-kind="category" data-note-target='<%#: Eval("ID") %>' data-note-title='<%#: Eval("NameAr") %>' aria-label="ملاحظات التصنيف" title="الملاحظات"><i class="bx bx-bell" aria-hidden="true"></i><span class="badge bg-danger" data-guide-note-count='<%# "category:" & Eval("ID") %>'><%#: CRM.SystemGuideNotes.CountFor("category", Eval("ID")) %></span></button>
                                        <a class="btn btn-sm btn-icon type-row-action text-primary" href='<%# "Levels.aspx?kind=category&amp;target=" & CInt(Eval("ID")) %>' aria-label="تحديد مستويات التصنيف" title="تحديد مستويات التصنيف"><i class="bx bx-layer" aria-hidden="true"></i></a>
                                        <a class="btn btn-sm btn-icon type-row-action text-secondary" aria-label="تعديل التصنيف" title="تعديل التصنيف" href='<%# CategoryUrl() & If(CurrentCategory.HasValue, "&amp;edit=", "?edit=") & CInt(Eval("ID")) %>'><i class="bx bx-edit" aria-hidden="true"></i></a>
                                        <button type="button" class="btn btn-sm btn-icon type-row-action text-danger" data-bs-toggle="modal" data-bs-target="#categoryDeleteModal" data-category-id='<%# CInt(Eval("ID")) %>' aria-label="حذف التصنيف" title="حذف التصنيف"><i class="bx bx-trash" aria-hidden="true"></i></button>
                                    </div>
                                </div>
                            </div>
                        </article>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </asp:Panel>
        <asp:Panel ID="guideList" runat="server" CssClass="card mt-4" Visible="false">
            <div class="card-header"><h2 class="card-title h5 mb-0">أدلة العمل</h2></div>
            <asp:Panel ID="pnlTableActions" runat="server" ClientIDMode="Static" CssClass="type-flex type-toolbar-controls align-items-center px-3 pb-3">
                <span class="guide-action-icon guide-add guide-input-action"><asp:Button ID="addGuide" runat="server" Text="إضافة دليل عمل" CssClass="btn btn-primary" OnClick="OpenGuide" OnClientClick="if (openNewGuideEditor(this, true)) return false;" UseSubmitBehavior="false" /></span>
            </asp:Panel>
            <div class="card-datatable table-responsive">
                <table id="ERPTable" data-enhanced="1" data-number-visible-rows="1" data-search-placeholder="اسم الدليل بالعربية أو الإنجليزية" class="ERP_ProstoTBL card-list-table table border-top crm-table mb-0">
                    <thead><tr><th scope="col" data-searchable="false" data-orderable="false">الرقم</th><th scope="col">دليل العمل</th><th scope="col" data-searchable="false" data-orderable="false">الإجراءات</th></tr></thead>
                    <tbody>
                        <asp:Repeater ID="guides" runat="server">
                            <ItemTemplate>
                                <tr>
                                    <td data-title="الرقم" data-row-number><%#: Container.ItemIndex + 1 %></td>
                                    <td data-title="دليل العمل">
                    <div class="type-flex align-items-center gap-3">
                                            <span class="type-record-icon badge bg-label-primary rounded"><i class="bx bx-book-open fs-4" aria-hidden="true"></i></span>
                                            <div class="type-record-name">
                                                <a class="fw-semibold" data-guide-name href='<%# "Sections.aspx?id=" & CInt(Eval("ID")) %>'><%#: Eval("NameAr") %></a>
                                                <small class="d-block text-muted" dir="auto"><%#: Eval("NameEn") %></small>
                                            </div>
                                        </div>
                                    </td>
                                    <td data-title="الإجراءات"><div class="type-flex type-row-actions">
<button type="button" class="btn btn-sm btn-label-primary guide-note-trigger" data-guide-note data-note-kind="guide" data-note-target='<%#: Eval("ID") %>' data-note-title='<%#: Eval("NameAr") %>' aria-label="ملاحظات الدليل" title="الملاحظات"><i class="bx bx-bell" aria-hidden="true"></i><span class="badge bg-danger" data-guide-note-count='<%# "guide:" & Eval("ID") %>'><%#: CRM.SystemGuideNotes.CountFor("guide", Eval("ID")) %></span></button>
                                        <a class="btn btn-sm btn-icon type-row-action text-primary" href='<%# "Sections.aspx?id=" & CInt(Eval("ID")) %>' aria-label="أقسام الدليل" title="أقسام الدليل"><i class="bx bx-list-ul" aria-hidden="true"></i></a>
                                        <a class="btn btn-sm btn-icon type-row-action text-primary" href='<%# "Levels.aspx?kind=guide&amp;target=" & CInt(Eval("ID")) %>' aria-label="تحديد مستويات الدليل" title="تحديد مستويات الدليل"><i class="bx bx-layer" aria-hidden="true"></i></a>
                                        <a class="btn btn-sm btn-icon type-row-action text-secondary" href='<%# CategoryUrl() & "&amp;editGuide=" & CInt(Eval("ID")) %>' aria-label="تعديل الدليل" title="تعديل الدليل"><i class="bx bx-edit" aria-hidden="true"></i></a>
                                        <button type="button" class="btn btn-sm btn-icon type-row-action text-danger" data-bs-toggle="modal" data-bs-target="#categoryDeleteModal" data-guide-id='<%# CInt(Eval("ID")) %>' aria-label="حذف الدليل" title="حذف الدليل"><i class="bx bx-trash" aria-hidden="true"></i></button>
                                    </div></td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>
            </div>
        </asp:Panel>
        <div class="modal fade" id="categoryDeleteModal" tabindex="-1" aria-labelledby="categoryDeleteTitle" aria-hidden="true">
            <div class="modal-dialog modal-dialog-centered">
                <div class="modal-content">
                    <div class="modal-header">
                        <h2 class="modal-title h5" id="categoryDeleteTitle">حذف التصنيف</h2>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق"></button>
                    </div>
                    <div class="modal-body">هل تريد حذف <strong id="categoryDeleteName"></strong>؟ <span id="guideDeleteNote" class="d-none">سيُحذف الدليل مع أقسامه ومرفقاته.</span></div>
                    <div class="modal-footer">
                        <asp:HiddenField ID="deleteGuideId" runat="server" ClientIDMode="Static" />
                        <asp:HiddenField ID="deleteCategoryId" runat="server" ClientIDMode="Static" />
                        <button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إلغاء</button>
                        <asp:Button ID="confirmDeleteCategory" runat="server" CssClass="btn btn-danger" Text="تأكيد الحذف" OnClick="DeleteCategory" />
                    </div>
                </div>
            </div>
        </div>
        <p id="guideSearchEmpty" class="alert alert-info mt-3 d-none" role="status">لا توجد نتائج مطابقة.</p>
    </div>
    <uc:GuideMediaPreview runat="server" />
    <ucNotes:GuideNotes runat="server" />
    <script src="creation-wizard.js?v=15" defer></script>
    <script src="/assets/js/crm-list.js?v=20261111guiderownumbers"></script>
    <script>
        (function () {
            const search = document.getElementById('guideSearch');
            const empty = document.getElementById('guideSearchEmpty');
            const normalize = value => value.normalize('NFKC').toLowerCase()
                .replace(/[\u064b-\u065f\u0670\u0640]/g, '')
                .replace(/[أإآٱ]/g, 'ا').replace(/ى/g, 'ي')
                .trim().replace(/\s+/g, ' ');
            const entries = Array.from(document.querySelectorAll('[data-guide-entry]'), entry => ({
                entry,
                position: entry.querySelector('[data-guide-position]'),
                names: Array.from(entry.querySelectorAll('[data-guide-name]'), name => normalize(name.textContent))
            }));

            function filterCards() {
                const query = normalize(search.value);
                let count = 0;
                entries.forEach(({ entry, names, position }) => {
                    const match = names.some(name => name.includes(query));
                    entry.classList.toggle('d-none', !match);
                    if (match) position.textContent = String(++count).padStart(2, "0");
                });
                empty.classList.toggle('d-none', !query || count > 0);
            }

            if (search) {
                search.addEventListener('input', filterCards);
                search.addEventListener('keydown', event => {
                    if (event.key === 'Enter') event.preventDefault();
                });
                filterCards();
            }
            const deleteModal = document.getElementById('categoryDeleteModal');
            deleteModal.addEventListener('show.bs.modal', event => {
                const button = event.relatedTarget;
                if (!button) return;
                const isGuide = Boolean(button.dataset.guideId);
                document.getElementById('deleteCategoryId').value = button.dataset.categoryId || '';
                document.getElementById('deleteGuideId').value = button.dataset.guideId || '';
                document.getElementById('categoryDeleteTitle').textContent = isGuide ? 'حذف الدليل' : 'حذف التصنيف';
                document.getElementById('guideDeleteNote').classList.toggle('d-none', !isGuide);
                document.getElementById('categoryDeleteName').textContent =
                    button.closest('[data-guide-entry], tr').querySelector('[data-guide-name]').textContent;
            });

            window.openNewGuideEditor = function (button, guide) {
                if (!window.bootstrap?.Offcanvas) return false;
                const panel = document.getElementById('categoryEditor');
                const ar = panel.querySelector('[data-guide-editor-focus]');
                const en = panel.querySelector('[id$="_categoryEn"]');
                const brand = panel.querySelector('[id$="_categoryBrand"]');
                const alert = panel.querySelector('.alert');
                if (alert) alert.remove();
                panel.querySelector('#guideEditorTitle').textContent = button.value;
                panel.querySelector('#guideCreateMode').value = guide ? 'guide' : 'category';
                panel.dispatchEvent(new CustomEvent('guide-wizard-mode', {detail: true}));
                ar.labels[0].textContent = guide ? 'اسم الدليل بالعربية *' : 'اسم التصنيف بالعربية *';
                en.labels[0].textContent = guide ? 'اسم الدليل بالإنجليزية *' : 'اسم التصنيف بالإنجليزية *';
                ar.value = '';
                en.value = '';
                panel.querySelector('[id$="_categoryOrder"]').value = '0';
                if (brand) brand.selectedIndex = 0;
                panel.addEventListener('shown.bs.offcanvas', () => ar.focus(), { once: true });
                bootstrap.Offcanvas.getOrCreateInstance(panel).show();
                return true;
            };

            document.addEventListener('click', async function (event) {
                const link = event.target.closest('a[aria-label="تعديل التصنيف"], a[aria-label="تعديل الدليل"]');
                if (!link || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || !window.bootstrap?.Offcanvas) return;
                event.preventDefault();
                if (link.dataset.loading) return;
                link.dataset.loading = 'true';
                try {
                    const response = await fetch(link.href, { cache: 'no-store' });
                    if (!response.ok) throw new Error('Unable to load editor');
                    const documentCopy = new DOMParser().parseFromString(await response.text(), 'text/html');
                    const source = documentCopy.querySelector('#categoryEditor[data-open-editor]');
                    const panel = document.getElementById('categoryEditor');
                    if (!source) throw new Error('Editor not found');
                    for (const field of source.querySelectorAll('input:not([type=checkbox]), select')) {
                        const target = document.getElementById(field.id);
                        if (target) window.guideEditor.load(target, field.value);
                    }
                    for (const label of source.querySelectorAll('label[for], #guideEditorTitle')) {
                        const target = label.id ? document.getElementById(label.id) : panel.querySelector('label[for="' + label.htmlFor + '"]');
                        if (target) target.textContent = label.textContent;
                    }
                    const form = panel.closest('form');
                    for (const field of documentCopy.querySelectorAll('input[name^="__VIEWSTATE"], input[name="__EVENTVALIDATION"]')) {
                        const target = form.elements.namedItem(field.name);
                        if (target) target.value = field.value;
                    }
                    panel.querySelector('.alert')?.remove();
                    panel.setAttribute('data-open-editor', '');
                    panel.dispatchEvent(new CustomEvent('guide-wizard-mode', {detail: false}));
                    openEditor();
                } catch {
                    window.location.assign(link.href);
                } finally {
                    delete link.dataset.loading;
                }
            });

            function openEditor() {
                const panel = document.getElementById('categoryEditor');
                if (!panel.hasAttribute('data-open-editor') || !window.bootstrap) return;
                panel.addEventListener('shown.bs.offcanvas', () => {
                    panel.querySelector('[data-guide-editor-focus]').focus();
                }, { once: true });
                bootstrap.Offcanvas.getOrCreateInstance(panel).show();
            }

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', openEditor, { once: true });
            } else {
                openEditor();
            }
        })();
    </script>
</asp:Content>
