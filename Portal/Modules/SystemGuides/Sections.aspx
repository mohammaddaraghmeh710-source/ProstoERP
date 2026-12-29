<%@ Page Title="أقسام دليل العمل" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Sections.aspx.vb" Inherits="CRM.SystemGuideSections" %>
<%@ Register TagPrefix="ucNotes" TagName="GuideNotes" Src="~/Controls/SystemGuideNotes.ascx" %>
<%@ Register TagPrefix="uc" TagName="GuideMediaPreview" Src="~/Controls/SystemGuideMediaPreview.ascx" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
    <link rel="preload" as="script" href="/assets/vendor/ckeditor5/49.1.0/ckeditor5.umd.js" fetchpriority="low" />
    <link rel="preload" as="style" href="/assets/vendor/ckeditor5/49.1.0/ckeditor5.css" fetchpriority="low" />
    <link rel="stylesheet" href="/assets/vendor/ckeditor5/49.1.0/ckeditor5-content.css" />
    <link rel="stylesheet" href="/assets/css/system-guide-content.css?v=1" data-guide-editor-styles />
    <link rel="stylesheet" href="/assets/css/system-guide-editor.css?v=13" />
    <script src="guide-office-paste.js?v=10" defer></script>
    <script src="guide-paragraph-tools.js?v=4" defer></script>
    <script src="guide-editor.js?v=19" defer></script>
    <link rel="stylesheet" href="/assets/css/crm.css?v=20260913c" />
    <link rel="stylesheet" href="/assets/css/crm-list.css?v=20261017c" />
    <style>
        .guide-section { scroll-margin-top: 4.5rem; }
        @media (prefers-reduced-motion: no-preference) {
            html { scroll-behavior: smooth; }
        }
        @media (min-width: 1200px) {
            .guide-sidebar { position: sticky; top: 1rem; max-height: calc(100vh - 2rem); overflow-y: auto; }
        }
    </style>
    <link rel="stylesheet" href="/assets/css/system-guide-admin.css?v=23" />
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
    <div class="container-xxl flex-grow-1 container-p-y crm-shell crm-types guide-admin" dir="rtl">
        <div class="type-page-header type-flex flex-wrap align-items-center justify-content-between gap-2">
            <h1 class="h4 mb-0">دليل العمل</h1>
            <div class="d-flex flex-wrap gap-2">
                <asp:HyperLink ID="levelLink" runat="server" CssClass="btn btn-label-primary" Text="تحديد مستويات الدليل" />
                <asp:HyperLink ID="backLink" runat="server" CssClass="btn guide-action-icon guide-back btn-label-secondary" Text="العودة إلى أدلة العمل" />
            </div>
        </div>
        <asp:Literal ID="message" runat="server" EnableViewState="false" />
        <div class="row g-4">
            <aside class="col-xl-4">
                <div class="guide-sidebar">
                <section class="card">
                    <div class="card-header"><h2 class="h6 mb-0"><i class="bx bx-detail me-2" aria-hidden="true"></i>بيانات الدليل</h2></div>
                    <div class="card-body">
                        <div class="fw-semibold text-break" lang="ar"><asp:Literal ID="guideName" runat="server" Mode="Encode" /></div>
                        <div class="small text-muted text-break mb-2" dir="auto" style="text-align:right"><asp:Literal ID="guideNameEn" runat="server" Mode="Encode" /></div>
                        <dl class="mb-0">
                            <dt class="text-muted small">الترتيب</dt>
                            <dd class="mb-0"><asp:Literal ID="guideOrder" runat="server" Mode="Encode" /></dd>
                        </dl>
                    </div>
                </section>
                <asp:Panel ID="sectionNavigation" runat="server" CssClass="card mt-3" Visible="false">
                    <nav aria-labelledby="guideSectionIndexTitle">
                        <div class="card-header"><h2 class="h6 mb-0" id="guideSectionIndexTitle">فهرس الأقسام</h2></div>
                        <div class="list-group list-group-flush">
                            <asp:Repeater ID="sectionIndex" runat="server">
                                <ItemTemplate>
                                    <a class="list-group-item list-group-item-action d-flex align-items-center gap-2" href='<%# "#guide-section-" & CInt(Eval("ID")) %>'>
                                        <span class="badge bg-label-primary rounded flex-shrink-0"><%#: Container.ItemIndex + 1 %></span>
                                        <span class="text-break"><%#: Eval("TitleAr") %></span>
                                    </a>
                                </ItemTemplate>
                            </asp:Repeater>
                        </div>
                    </nav>
                </asp:Panel>
                </div>
            </aside>
            <div class="col-xl-8">
                <div class="card mb-3"><div class="card-header type-flex justify-content-between align-items-center flex-wrap gap-2">
                    <h2 class="h5 mb-0">أقسام دليل العمل</h2>
                    <asp:HyperLink ID="addSection" runat="server" CssClass="btn guide-action-icon guide-add btn-primary" Text="إضافة قسم" />
                </div></div>
                <asp:Panel ID="emptySections" runat="server" CssClass="alert alert-info">لا توجد أقسام لهذا الدليل.</asp:Panel>
                <asp:Repeater ID="sections" runat="server">
                    <ItemTemplate>
                        <article class="card mb-3 guide-section" id='<%# "guide-section-" & CInt(Eval("ID")) %>' tabindex="-1">
                            <div class="card-header type-flex align-items-start justify-content-between gap-2">
                                <div class="type-flex align-items-start gap-2">
                                    <span class="badge bg-label-primary rounded flex-shrink-0"><span class="visually-hidden">القسم </span><%#: Container.ItemIndex + 1 %></span>
                                    <div class="type-record-name">
                                        <h2 class="h5 mb-1" data-section-title><%#: Eval("TitleAr") %></h2>
                                        <small class="text-muted d-block" dir="ltr"><%#: Eval("TitleEn") %></small>
                                    </div>
                                </div>
                                <div class="type-flex type-row-actions flex-shrink-0">
<button type="button" class="btn btn-sm btn-label-primary guide-note-trigger" data-guide-note data-note-kind="section" data-note-target='<%#: Eval("ID") %>' data-note-title='<%#: Eval("TitleAr") %>' aria-label="ملاحظات القسم" title="الملاحظات"><i class="bx bx-bell" aria-hidden="true"></i><span class="badge bg-danger" data-guide-note-count='<%# "section:" & Eval("ID") %>'><%#: CRM.SystemGuideNotes.CountFor("section", Eval("ID")) %></span></button>
                                    <a class="btn btn-sm btn-icon type-row-action text-secondary" href='<%# "Sections.aspx?id=" & PageID & "&amp;edit=" & CInt(Eval("ID")) %>' aria-label="تعديل القسم" title="تعديل القسم"><i class="bx bx-edit" aria-hidden="true"></i></a>
                                    <a class="btn btn-sm btn-icon type-row-action text-primary" href='<%# "Levels.aspx?kind=section&amp;target=" & CInt(Eval("ID")) %>' aria-label="تحديد مستويات القسم" title="تحديد مستويات القسم"><i class="bx bx-layer" aria-hidden="true"></i></a>
                                    <button type="button" class="btn btn-sm btn-icon type-row-action text-danger" data-bs-toggle="modal" data-bs-target="#sectionDeleteModal" data-section-id='<%# CInt(Eval("ID")) %>' aria-label="حذف القسم" title="حذف القسم"><i class="bx bx-trash" aria-hidden="true"></i></button>
                                </div>
                            </div>
                            <div class="card-body">
                                <div class="ck-content guide-rich-content" dir="rtl" lang="ar"><%# Eval("DetailsAr") %></div>
                                <asp:Panel runat="server" Visible='<%# Not String.IsNullOrWhiteSpace(CStr(Eval("DetailsEn"))) %>' CssClass="ck-content guide-rich-content border-top pt-2 mt-2" dir="ltr" lang="en"><%# Eval("DetailsEn") %></asp:Panel>
                                <asp:Panel runat="server" Visible='<%# CBool(Eval("HasImages")) OrElse CBool(Eval("HasVideos")) %>' CssClass="type-flex flex-wrap gap-2 mt-2">
                                    <asp:Panel runat="server" Visible='<%# CBool(Eval("HasImages")) %>'>
                                        <button type="button" class="btn btn-label-secondary btn-sm" data-bs-toggle="modal" data-bs-target="#sectionMediaModal" data-media-kind="image" aria-label="عرض الصور"><i class="bx bx-image me-1" aria-hidden="true"></i>الصور</button>
                                        <div hidden data-section-media>
                                            <asp:Repeater runat="server" DataSource='<%# Eval("Images") %>'>
                                                <ItemTemplate><a href='<%# "Media.aspx?id=" & CInt(DirectCast(Container.DataItem, System.Data.DataRow)("ID")) %>'><%#: DirectCast(Container.DataItem, System.Data.DataRow)("FileName") %></a></ItemTemplate>
                                            </asp:Repeater>
                                        </div>
                                    </asp:Panel>
                                    <asp:Panel runat="server" Visible='<%# CBool(Eval("HasVideos")) %>'>
                                        <button type="button" class="btn btn-label-secondary btn-sm" data-bs-toggle="modal" data-bs-target="#sectionMediaModal" data-media-kind="video" aria-label="عرض الفيديوهات"><i class="bx bx-video me-1" aria-hidden="true"></i>الفيديوهات</button>
                                        <div hidden data-section-media>
                                            <asp:Repeater runat="server" DataSource='<%# Eval("Videos") %>'>
                                                <ItemTemplate><a href='<%# "Media.aspx?id=" & CInt(DirectCast(Container.DataItem, System.Data.DataRow)("ID")) %>'><%#: DirectCast(Container.DataItem, System.Data.DataRow)("FileName") %></a></ItemTemplate>
                                            </asp:Repeater>
                                        </div>
                                    </asp:Panel>
                                </asp:Panel>
                            </div>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </div>
        <asp:Panel ID="sectionEditor" runat="server" ClientIDMode="Static" CssClass="offcanvas offcanvas-end type-editor crm-editor-wide" tabindex="-1" aria-labelledby="sectionEditorHeading">
            <div class="offcanvas-header border-bottom">
                <h2 class="offcanvas-title h5" id="sectionEditorHeading"><asp:Literal ID="sectionEditorTitle" runat="server" Text="إضافة قسم" /></h2>
                <button type="button" class="btn-close text-reset" data-bs-dismiss="offcanvas" aria-label="إغلاق"></button>
            </div>
            <div class="offcanvas-body">
                <asp:Literal ID="editorMessage" runat="server" EnableViewState="false" />
                <div data-guide-wizard="<%= If(ViewState("EditSectionID") Is Nothing, "true", "false") %>">
                    <div data-guide-progress class="small text-muted mb-3" role="status"></div>
                    <div data-guide-data>
                <div class="row g-3">
                    <div class="col-md-5"><asp:Label runat="server" AssociatedControlID="titleAr" CssClass="form-label" Text="العنوان بالعربية *" /><asp:TextBox ID="titleAr" runat="server" CssClass="form-control" MaxLength="200" dir="rtl" /></div>
                    <div class="col-md-5"><asp:Label runat="server" AssociatedControlID="titleEn" CssClass="form-label" Text="العنوان بالإنجليزية *" /><asp:TextBox ID="titleEn" runat="server" CssClass="form-control" MaxLength="200" dir="ltr" /></div>
                    <div class="col-md-2"><asp:Label runat="server" AssociatedControlID="sectionOrder" CssClass="form-label" Text="الترتيب *" /><asp:TextBox ID="sectionOrder" runat="server" CssClass="form-control" TextMode="Number" min="0" Text="0" /></div>
                    <div class="col-12"><asp:Label runat="server" AssociatedControlID="detailsAr" CssClass="form-label" Text="التفاصيل بالعربية *" /><asp:TextBox ID="detailsAr" runat="server" ClientIDMode="Static" data-guide-rich-text="ar" CssClass="form-control" TextMode="MultiLine" Rows="6" ValidateRequestMode="Disabled" dir="rtl" /></div>
                    <div class="col-12"><asp:Label runat="server" AssociatedControlID="detailsEn" CssClass="form-label" Text="التفاصيل بالإنجليزية" /><asp:TextBox ID="detailsEn" runat="server" ClientIDMode="Static" data-guide-rich-text="en" CssClass="form-control" TextMode="MultiLine" Rows="6" ValidateRequestMode="Disabled" dir="ltr" /></div>
                    <fieldset class="col-12">
                        <legend class="h6 mb-2">الصور</legend>
                        <div class="list-group mb-2">
                            <asp:Repeater ID="editableImages" runat="server">
                                <ItemTemplate>
                                    <div class="list-group-item d-flex flex-wrap align-items-center justify-content-between gap-2">
                                        <asp:HiddenField ID="mediaId" runat="server" Value='<%# Convert.ToString(Eval("ID"), Global.System.Globalization.CultureInfo.InvariantCulture) %>' />
                                        <a class="d-flex align-items-center gap-2 text-break" href='<%# "Media.aspx?id=" & CInt(Eval("ID")) %>' data-editor-preview data-media-kind="image">
                                            <asp:Image runat="server" ImageUrl='<%# "Media.aspx?id=" & CInt(Eval("ID")) & "&preview=1" %>' AlternateText="" CssClass="rounded flex-shrink-0" Width="48" Height="36" style="object-fit:cover" />
                                            <%#: Eval("FileName") %>
                                        </a>
                                        <div class="d-flex align-items-center gap-2">
                                            <asp:Label runat="server" AssociatedControlID="mediaOrder" CssClass="small" Text="الترتيب" />
                                            <asp:TextBox ID="mediaOrder" runat="server" CssClass="form-control form-control-sm" style="width:5rem" TextMode="Number" min="0" Text='<%# Convert.ToString(Eval("SortOrder"), Global.System.Globalization.CultureInfo.InvariantCulture) %>' />
                                            <asp:CheckBox ID="removeMedia" runat="server" Text=" حذف" CssClass="text-danger small text-nowrap" />
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <div id="pending-images" class="list-group list-group-flush" aria-live="polite"></div>
                        </div>
                        <asp:Label runat="server" AssociatedControlID="images" CssClass="form-label" Text="إضافة صور" />
                        <asp:FileUpload ID="images" runat="server" AllowMultiple="true" CssClass="form-control" accept=".jpg,.jpeg,.png" data-pending-list="pending-images" data-file-kind="image" />
                        <div class="form-text">JPEG، PNG</div>
                    </fieldset>
                    <fieldset class="col-12">
                        <legend class="h6 mb-2">الفيديوهات</legend>
                        <div class="list-group mb-2">
                            <asp:Repeater ID="editableVideos" runat="server">
                                <ItemTemplate>
                                    <div class="list-group-item d-flex flex-wrap align-items-center justify-content-between gap-2">
                                        <asp:HiddenField ID="mediaId" runat="server" Value='<%# Convert.ToString(Eval("ID"), Global.System.Globalization.CultureInfo.InvariantCulture) %>' />
                                        <a class="d-flex align-items-center gap-2 text-break" href='<%# "Media.aspx?id=" & CInt(Eval("ID")) %>' data-editor-preview data-media-kind="video">
                                            <i class="bx bx-video fs-5" aria-hidden="true"></i>
                                            <%#: Eval("FileName") %>
                                        </a>
                                        <div class="d-flex align-items-center gap-2">
                                            <asp:Label runat="server" AssociatedControlID="mediaOrder" CssClass="small" Text="الترتيب" />
                                            <asp:TextBox ID="mediaOrder" runat="server" CssClass="form-control form-control-sm" style="width:5rem" TextMode="Number" min="0" Text='<%# Convert.ToString(Eval("SortOrder"), Global.System.Globalization.CultureInfo.InvariantCulture) %>' />
                                            <asp:CheckBox ID="removeMedia" runat="server" Text=" حذف" CssClass="text-danger small text-nowrap" />
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <div id="pending-videos" class="list-group list-group-flush" aria-live="polite"></div>
                        </div>
                        <asp:Label runat="server" AssociatedControlID="videos" CssClass="form-label" Text="إضافة فيديوهات" />
                        <asp:FileUpload ID="videos" runat="server" AllowMultiple="true" CssClass="form-control" accept=".mp4,.webm" data-pending-list="pending-videos" data-file-kind="video" />
                        <div class="form-text">MP4، WebM</div>
                    </fieldset>
                    <div class="col-12 form-text">حتى 10 ملفات بإجمالي 50 ميغابايت في كل عملية حفظ.</div>
                </div>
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
                        <asp:Button ID="saveSection" runat="server" ClientIDMode="Static" Text="حفظ" CssClass="btn btn-primary" OnClick="SaveSection_Click" />
                        <button type="button" class="btn btn-label-secondary" data-bs-dismiss="offcanvas">إلغاء</button>
                    </div>
                        <span id="sectionSaveStatus" class="d-none" role="status">
                            <span class="spinner-border spinner-border-sm" aria-hidden="true"></span>
                            جارٍ الحفظ…
                        </span>
                
            </div>
            </div>
        </asp:Panel>
        <uc:GuideMediaPreview runat="server" />
        <div class="modal fade" id="sectionDeleteModal" tabindex="-1" aria-labelledby="sectionDeleteTitle" aria-hidden="true">
            <div class="modal-dialog modal-dialog-centered">
                <div class="modal-content">
                    <div class="modal-header">
                        <h2 class="modal-title h5" id="sectionDeleteTitle">حذف القسم</h2>
                        <button type="button" class="btn-close text-reset" data-bs-dismiss="modal" aria-label="إغلاق"></button>
                    </div>
                    <div class="modal-body">سيُحذف القسم <strong id="sectionDeleteName"></strong> مع مرفقاته.</div>
                    <div class="modal-footer">
                        <asp:HiddenField ID="deleteSectionId" runat="server" ClientIDMode="Static" />
                        <button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إلغاء</button>
                        <asp:Button ID="confirmDeleteSection" runat="server" Text="تأكيد الحذف" CssClass="btn btn-danger" OnClick="DeleteSection_Click" />
                    </div>
                </div>
            </div>
        </div>
            </div>
    <ucNotes:GuideNotes runat="server" />
    <script src="creation-wizard.js?v=15" defer></script>
    <script>
        document.addEventListener('DOMContentLoaded', function () {
            const sectionLinks = Array.from(document.querySelectorAll('nav[aria-labelledby="guideSectionIndexTitle"] a[href^="#"]'), link => ({
                link,
                section: document.getElementById(link.hash.slice(1))
            })).filter(item => item.section);

            if (sectionLinks.length) {
                let active = null;
                let frame = 0;

                function updateSectionIndex() {
                    frame = 0;
                    const readingLine = Math.max(72, window.innerHeight * 0.3);
                    let current = sectionLinks[0];
                    for (const item of sectionLinks) {
                        if (item.section.getBoundingClientRect().top > readingLine) break;
                        current = item;
                    }
                    const scroll = document.scrollingElement;
                    const last = sectionLinks[sectionLinks.length - 1];
                    if (scroll && scroll.scrollTop > 0 &&
                        scroll.scrollTop + scroll.clientHeight >= scroll.scrollHeight - 2 &&
                        last.section.getBoundingClientRect().top < window.innerHeight) {
                        current = last;
                    }
                    if (current === active) return;
                    if (active) {
                        active.link.classList.remove('active');
                        active.link.removeAttribute('aria-current');
                    }
                    current.link.classList.add('active');
                    current.link.setAttribute('aria-current', 'location');
                    active = current;
                }

                function scheduleSectionIndex() {
                    if (!frame) frame = window.requestAnimationFrame(updateSectionIndex);
                }

                window.addEventListener('scroll', scheduleSectionIndex, { passive: true });
                window.addEventListener('resize', scheduleSectionIndex);
                updateSectionIndex();
            }
            const deleteModal = document.getElementById('sectionDeleteModal');
            deleteModal.addEventListener('show.bs.modal', function (event) {
                const button = event.relatedTarget;
                if (!button) return;
                document.getElementById('deleteSectionId').value = button.dataset.sectionId;
                document.getElementById('sectionDeleteName').textContent =
                    button.closest('article').querySelector('[data-section-title]').textContent;
            });

            const panel = document.getElementById('sectionEditor');
            const addSection = document.getElementById('<%= addSection.ClientID %>');
            addSection.addEventListener('click', function (event) {
                if (!window.bootstrap || (panel.dataset.editing || new URLSearchParams(location.search).has('edit')) ||
                    event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                event.preventDefault();
                bootstrap.Offcanvas.getOrCreateInstance(panel).show(addSection);
            });

            const saveSection = document.getElementById('saveSection');
            const saveStatus = document.getElementById('sectionSaveStatus');
            let saving = false;
            saveSection.form.addEventListener('submit', function (event) {
                if (saving) {
                    event.preventDefault();
                    return;
                }
                if (event.submitter !== saveSection || event.defaultPrevented) return;
                saving = true;
                saveSection.setAttribute('aria-disabled', 'true');
                saveStatus.classList.remove('d-none');
            });
            window.addEventListener('pageshow', function () {
                saving = false;
                saveSection.removeAttribute('aria-disabled');
                saveStatus.classList.add('d-none');
            });
            if (panel.hasAttribute('data-open-editor') && window.bootstrap) {
                bootstrap.Offcanvas.getOrCreateInstance(panel).show();
            }
        });
    </script>
    <script>
        document.addEventListener('click', async function (event) {
            const link = event.target.closest('a[href^="Sections.aspx?"][href*="&edit="]');
            if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey ||
                event.metaKey || event.shiftKey || event.altKey || !window.bootstrap?.Offcanvas) return;
            event.preventDefault();
            if (link.dataset.loading) return;
            link.dataset.loading = 'true';

            try {
                window.guideEditor.prepare().catch(() => {});
                const url = new URL(link.href);
                url.searchParams.set('editor', '1');
                const response = await fetch(url, { cache: 'no-store' });
                if (!response.ok) throw new Error('Unable to load section editor');
                const page = new DOMParser().parseFromString(await response.text(), 'text/html');
                const source = page.querySelector('#sectionEditor[data-open-editor]');
                const panel = document.getElementById('sectionEditor');
                if (!source) throw new Error('Section editor not found');

                panel.dispatchEvent(new CustomEvent('guide-wizard-mode', { detail: true }));
                for (const field of source.querySelectorAll('[id$="_titleAr"], [id$="_titleEn"], [id$="_sectionOrder"], textarea')) {
                    const target = document.getElementById(field.id);
                    window.guideEditor.load(target, field.value);
                }
                for (const pending of panel.querySelectorAll('[aria-live][id^="pending-"]')) {
                    const sourceList = page.getElementById(pending.id).parentElement;
                    for (const row of [...pending.parentElement.children]) {
                        if (row !== pending) row.remove();
                    }
                    for (const row of sourceList.children) {
                        if (row.id !== pending.id) pending.before(document.importNode(row, true));
                    }
                }
                const form = panel.closest('form');
                for (const field of page.querySelectorAll('input[name^="__VIEWSTATE"], input[name="__EVENTVALIDATION"]')) {
                    const target = form.elements.namedItem(field.name);
                    if (target) target.value = field.value;
                }
                panel.dataset.editing = 'true';
                panel.querySelector('#sectionEditorHeading').textContent = source.querySelector('#sectionEditorHeading').textContent;
                panel.querySelector('.alert')?.remove();
                panel.dispatchEvent(new CustomEvent('guide-wizard-mode', { detail: false }));
                bootstrap.Offcanvas.getOrCreateInstance(panel).show(link);
            } catch {
                window.location.assign(link.href);
            } finally {
                delete link.dataset.loading;
            }
        });
    </script>
</asp:Content>
