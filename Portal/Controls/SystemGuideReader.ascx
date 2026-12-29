<%@ Control Language="VB" AutoEventWireup="false" CodeBehind="SystemGuideReader.ascx.vb" Inherits="CRM.SystemGuideReader" %>
<%@ Register TagPrefix="ucNotes" TagName="GuideNotes" Src="~/Controls/SystemGuideNotes.ascx" %>
<%@ Register TagPrefix="uc" TagName="GuideMediaPreview" Src="~/Controls/SystemGuideMediaPreview.ascx" %>
<div class="container-xxl flex-grow-1 container-p-y crm-shell crm-types" dir="rtl">
    <header id="readerHeader" runat="server" class="type-page-header type-flex align-items-center justify-content-between gap-2">
        <div>
            <h1 class="h4 mb-0"><asp:Literal ID="heading" runat="server" Mode="Encode" /></h1>
            <small class="text-muted d-block" dir="ltr"><asp:Literal ID="subtitle" runat="server" Mode="Encode" /></small>
        </div>
        <asp:HyperLink ID="goBack" runat="server" Visible="false" CssClass="btn btn-label-secondary" Text="العودة" />
    </header>
    <asp:Panel ID="searchResults" runat="server" Visible="false">
        <p class="text-muted" role="status"><asp:Literal ID="searchSummary" runat="server" Mode="Encode" /></p>
        <asp:Repeater ID="searchRows" runat="server"><ItemTemplate>
            <article class="card guide-reader-card mb-3">
                <div class="card-body">
                    <div class="small text-muted text-break mb-1"><%#: Eval("Path") %></div>
                    <h2 class="h6 mb-1"><a class="stretched-link" href="<%#: Convert.ToString(Eval("Url")) & "&highlight=" & System.Web.HttpUtility.UrlEncode(Request.QueryString("q")) %>"><%#: Eval("Title") %></a></h2>
                    <small class="d-block text-muted" dir="ltr"><%#: Eval("English") %></small>
                    <p class="mb-0 mt-2 text-break" dir="auto"><%#: Eval("Excerpt") %></p>
                </div>
            </article>
        </ItemTemplate></asp:Repeater>
    </asp:Panel>
    <asp:Panel ID="catalog" runat="server" Visible="false" data-guide-catalog="true">
        <div id="catalogStatistics" runat="server" visible="false" class="row g-4 mb-4" aria-label="إحصائيات دليل العمل">
            <div class="col-12 col-md-4"><div class="card type-stat-card h-100"><div class="card-body type-flex align-items-start justify-content-between">
                <div><span>التصنيفات الرئيسية</span><div class="type-stat-count"><asp:Literal ID="rootCount" runat="server" Mode="Encode" /></div></div>
                <span class="badge bg-label-primary rounded type-stat-icon"><i class="bx bx-category" aria-hidden="true"></i></span>
            </div></div></div>
            <div class="col-12 col-md-4"><div class="card type-stat-card h-100"><div class="card-body type-flex align-items-start justify-content-between">
                <div><span>التصنيفات الفرعية</span><div class="type-stat-count"><asp:Literal ID="childCount" runat="server" Mode="Encode" /></div></div>
                <span class="badge bg-label-success rounded type-stat-icon"><i class="bx bx-git-branch" aria-hidden="true"></i></span>
            </div></div></div>
            <div class="col-12 col-md-4"><div class="card type-stat-card h-100"><div class="card-body type-flex align-items-start justify-content-between">
                <div><span>أدلة العمل</span><div class="type-stat-count"><asp:Literal ID="guideCount" runat="server" Mode="Encode" /></div></div>
                <span class="badge bg-label-warning rounded type-stat-icon"><i class="bx bx-book-open" aria-hidden="true"></i></span>
            </div></div></div>
        </div>
        <asp:Panel ID="emptyCatalog" runat="server" CssClass="alert alert-info">لا توجد أدلة عمل متاحة.</asp:Panel>
        <asp:Repeater ID="cards" runat="server">
            <HeaderTemplate>
                <asp:PlaceHolder runat="server" Visible='<%# Not IsLibrary %>'>
                <div class="card mb-3"><div class="card-header type-filter-header"><h2 class="h5 card-title">البحث في دليل العمل</h2>
                    <div class="input-group input-group-merge">
                        <span class="input-group-text"><i class="bx bx-search" aria-hidden="true"></i></span>
                        <input id="guideReaderSearch" type="search" dir="rtl" class="form-control" placeholder="الاسم بالعربية أو الإنجليزية" aria-label="البحث في دليل العمل بالاسم" />
                    </div>
                </div></div>
                </asp:PlaceHolder>
                <div class="row g-3">
            </HeaderTemplate>
            <ItemTemplate>
                <div class="col-12 col-sm-6 col-lg-4 col-xl-3" data-reader-card>
                    <article class="card h-100 type-stat-card guide-reader-card">
                        <div class="card-body p-3 d-flex flex-column align-items-start gap-2">
                            <div class="d-flex align-items-center gap-2 w-100 guide-reader-card-meta">
                                <span class="avatar"><span class='<%# "avatar-initial rounded bg-label-" & CardColor(Container.ItemIndex) %>'><i class='<%# If(CStr(Eval("Kind")) = "category", "bx bx-folder fs-4", "bx bx-book-open fs-4") %>' aria-hidden="true"></i></span></span>
                                <span class="h5 fw-bold text-body mb-0"><span class="visually-hidden">الرقم </span><span data-reader-position><%#: (Container.ItemIndex + 1).ToString("D2") %></span></span>
                            </div>
                            <div class="w-100 guide-reader-card-name">
                                <h2 class="h6 text-break mb-1"><a class="stretched-link" data-reader-name href='<%#: CardLink(Eval("Kind"), Eval("ID")) %>'><%#: Eval("NameAr") %></a></h2>
                                <small class="d-block text-muted text-break" data-reader-name dir="ltr"><%#: Eval("NameEn") %></small>
                            </div>
                            <div class="d-flex align-items-center justify-content-between w-100 mt-auto pt-2 border-top">
                                <asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("Kind")) = "category" %>'>
                                    <div class="d-flex flex-wrap gap-2 small text-muted">
                                        <span class="d-inline-flex align-items-center gap-1"><i class="bx bx-git-branch" aria-hidden="true"></i>الفروع <strong class="text-body"><%#: Eval("ChildCount") %></strong></span>
                                        <span class="d-inline-flex align-items-center gap-1"><i class="bx bx-book-open" aria-hidden="true"></i>الأدلة <strong class="text-body"><%#: Eval("GuideCount") %></strong></span>
                                    </div>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("Kind")) = "guide" %>'><span class='<%# "badge bg-label-" & CardColor(Container.ItemIndex) %>'>دليل عمل</span></asp:PlaceHolder>
                                <asp:PlaceHolder runat="server" Visible='<%# (IsLibrary OrElse CRM.SystemGuideNotes.IsAdmin()) AndAlso CStr(Eval("Kind")) = "category" %>'><button type="button" class="btn btn-sm btn-label-primary guide-note-trigger" data-guide-note data-note-kind="category" data-note-target='<%#: Eval("ID") %>' data-note-title='<%#: Eval("NameAr") %>' aria-label="إضافة ملاحظة" title="إضافة ملاحظة"><i class="bx bx-message-square-add" aria-hidden="true"></i><asp:PlaceHolder runat="server" Visible='<%# CRM.SystemGuideNotes.IsAdmin() %>'><span class="badge bg-danger" data-guide-note-count='<%# "category:" & Eval("ID") %>'><%#: CRM.SystemGuideNotes.CountFor("category",Eval("ID")) %></span></asp:PlaceHolder></button></asp:PlaceHolder>
<asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("Kind")) <> "category" OrElse Not (IsLibrary OrElse CRM.SystemGuideNotes.IsAdmin()) %>'><i class="bx bx-left-arrow-alt text-primary fs-5" aria-hidden="true"></i></asp:PlaceHolder>
                            </div>
                        </div>
                    </article>
                </div>
            </ItemTemplate>
            <FooterTemplate></div><p id="guideReaderEmpty" class="alert alert-info mt-3 d-none" role="status">لا توجد نتائج مطابقة.</p></FooterTemplate>
        </asp:Repeater>
    </asp:Panel>
    <asp:Panel ID="emptySections" runat="server" Visible="false" CssClass="alert alert-info">لا توجد أقسام متاحة لهذا الدليل.</asp:Panel>
    <asp:Panel ID="detail" runat="server" Visible="false">
        <div>
                <asp:Repeater ID="sections" runat="server">
                    <ItemTemplate>
                        <article class="card mb-3 guide-reader-section" id='<%# "reader-section-" & CInt(Eval("ID")) %>' tabindex="-1">
                            <div class="card-header d-flex align-items-start gap-2">
                                <span class='<%# "badge bg-label-" & CardColor(Container.ItemIndex) %>'><%#: Container.ItemIndex + 1 %></span>
                                <div>
                                    <div class="d-flex align-items-start justify-content-between gap-2"><h2 class="h5 text-break mb-1"><%#: Eval("NameAr") %></h2>
<asp:PlaceHolder runat="server" Visible='<%# IsLibrary OrElse CRM.SystemGuideNotes.IsAdmin() %>'><button type="button" class="btn btn-sm btn-label-primary guide-note-trigger" data-guide-note data-note-kind="section" data-note-target='<%#: Eval("ID") %>' data-note-title='<%#: Eval("NameAr") %>' aria-label="إضافة ملاحظة" title="إضافة ملاحظة"><i class="bx bx-message-square-add" aria-hidden="true"></i><asp:PlaceHolder runat="server" Visible='<%# CRM.SystemGuideNotes.IsAdmin() %>'><span class="badge bg-danger" data-guide-note-count='<%# "section:" & Eval("ID") %>'><%#: CRM.SystemGuideNotes.CountFor("section",Eval("ID")) %></span></asp:PlaceHolder></button></asp:PlaceHolder></div>
                                    <small class="text-muted d-block" dir="ltr"><%#: Eval("NameEn") %></small>
                                </div>
                            </div>
                            <div class="card-body">
                                <div class="ck-content guide-rich-content" lang="ar" dir="rtl"><%# Eval("DetailsAr") %></div>
                                <asp:Panel runat="server" Visible='<%# Not String.IsNullOrWhiteSpace(CStr(Eval("DetailsEn"))) %>' CssClass="ck-content guide-rich-content border-top pt-2 mt-2" lang="en" dir="ltr"><%# Eval("DetailsEn") %></asp:Panel>
                                <asp:Repeater runat="server" DataSource='<%# Eval("Attachments") %>'>
                                    <HeaderTemplate><div class="guide-media-grid mt-3"></HeaderTemplate>
                                    <ItemTemplate>
                                        <a class="guide-media-tile" data-gallery-preview data-media-kind='<%#: Eval("Kind") %>'
                                            data-bs-toggle="modal" data-bs-target="#sectionMediaModal"
                                            href='<%#: Convert.ToString(Eval("Url")) & "&highlight=" & System.Web.HttpUtility.UrlEncode(Request.QueryString("q")) %>' aria-label='<%#: Eval("Name") %>'>
                                            <asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("Kind")) = "image" %>'>
                                                <img src='<%#: CStr(Eval("Url")) & "&preview=1" %>' loading="lazy" decoding="async" alt="" />
                                            </asp:PlaceHolder>
                                            <asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("Kind")) = "video" %>'>
                                                <i class="bx bx-play-circle" aria-hidden="true"></i>
                                            </asp:PlaceHolder>
                                            <span class="visually-hidden"><%#: Eval("Name") %></span>
                                        </a>
                                    </ItemTemplate>
                                    <FooterTemplate></div></FooterTemplate>
                                </asp:Repeater>
                            </div>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
        </div>
        <uc:GuideMediaPreview runat="server" />
    </asp:Panel>
</div>
<% If Not String.IsNullOrWhiteSpace(Request.QueryString("highlight")) AndAlso Not String.IsNullOrWhiteSpace(heading.Text) Then %>
    <template id="guideSearchDestination"><%: heading.Text %></template>
<% End If %>
<script src="/assets/js/system-guide-reader.js?v=8"></script>

<ucNotes:GuideNotes runat="server" />