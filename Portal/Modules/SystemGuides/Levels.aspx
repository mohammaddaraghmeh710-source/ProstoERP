<%@ Page Title="مستويات الدليل" Language="VB" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="Levels.aspx.vb" Inherits="CRM.SystemGuideLevels" %>
<asp:Content ID="Head" runat="server" ContentPlaceHolderID="HeadContent">
    <link rel="stylesheet" href="/assets/css/crm.css" />
    <link rel="stylesheet" href="/assets/css/crm-list.css" />
    <style>
        .guide-level-choices li { position: relative; }
        .guide-level-choices input[type="checkbox"] {
            position: absolute; inset-inline-start: 1rem; inset-block-start: .95rem;
            inline-size: 1.2rem; block-size: 1.2rem; margin: 0; accent-color: #5a8dee; cursor: pointer;
        }
        .guide-level-choices label {
            display: flex; align-items: center; min-block-size: 3rem; inline-size: 100%;
            padding: .55rem 2.8rem .55rem .85rem; border: 1px solid #d7dbe2;
            border-radius: .65rem; cursor: pointer; overflow-wrap: anywhere;
        }
        .guide-level-choices label:hover { border-color: #5a8dee; }
        .guide-level-choices input:checked + label { background: #eaf1fd; border-color: #5a8dee; color: #284b85; }
        .guide-level-choices input:focus-visible + label { outline: 2px solid #5a8dee; outline-offset: 2px; }
    </style>
    <link rel="stylesheet" href="/assets/css/system-guide-admin.css?v=22" />
</asp:Content>
<asp:Content ID="Main" runat="server" ContentPlaceHolderID="ContentPlaceHolder1">
    <div class="container-xxl container-p-y crm-shell crm-types guide-admin" dir="rtl">
        <div class="type-page-header d-flex flex-wrap align-items-center justify-content-between gap-2">
            <h1 class="h4 mb-0">مستويات الدليل</h1>
            <asp:HyperLink ID="backLink" runat="server" CssClass="btn guide-action-icon guide-back btn-label-secondary" Text="العودة إلى دليل العمل" />
        </div>
        <asp:Literal ID="notice" runat="server" EnableViewState="false" />
        <asp:Panel ID="catalog" runat="server">
            <div class="d-flex flex-wrap gap-2 mb-3">
                <a class="btn btn-label-primary" href="Levels.aspx?kind=employee"><i class="bx bx-id-card me-1" aria-hidden="true"></i>مستويات الموظفين</a>
                <a class="btn btn-label-primary" href="Levels.aspx?kind=customer"><i class="bx bx-group me-1" aria-hidden="true"></i>مستويات العملاء</a>
            </div>
            <div class="row g-3">
                <div class="col-lg-7">
                    <section class="card">
                        <div class="card-header d-flex align-items-center justify-content-between gap-2">
                            <h2 class="h5 mb-0">المستويات</h2>
                            <a class="btn guide-action-icon guide-add btn-sm btn-label-primary" href="Levels.aspx">إضافة مستوى</a>
                        </div>
                        <div class="list-group list-group-flush">
                            <asp:Repeater ID="levelRows" runat="server"><ItemTemplate>
                                <a class="list-group-item list-group-item-action d-flex align-items-center gap-3" href='<%# "Levels.aspx?edit=" & CInt(Eval("ID")) %>'>
                                    <span class="badge bg-label-primary"><%#: Eval("SortOrder") %></span>
                                    <span class="flex-grow-1"><strong class="d-block"><%#: Eval("NameAr") %></strong><small dir="ltr"><%#: Eval("NameEn") %></small></span>
                                    <span><i class="bx bx-edit" aria-hidden="true"></i> تعديل</span>
                                </a>
                            </ItemTemplate></asp:Repeater>
                            <asp:Panel ID="emptyLevels" runat="server" CssClass="card-body text-muted">لا توجد مستويات بعد.</asp:Panel>
                        </div>
                    </section>
                </div>
                <div class="col-lg-5">
                    <section class="card" id="guideLevelEditor">
<div class="card-header"><h2 class="h5 mb-0"><asp:Literal ID="levelHeading" runat="server" /></h2></div>
                        <asp:Panel runat="server" CssClass="card-body" DefaultButton="saveLevel">
                            <div class="mb-3"><asp:Label runat="server" AssociatedControlID="nameAr" CssClass="form-label" Text="الاسم بالعربية *" /><asp:TextBox ID="nameAr" runat="server" CssClass="form-control" MaxLength="200" /></div>
                            <div class="mb-3"><asp:Label runat="server" AssociatedControlID="nameEn" CssClass="form-label" Text="الاسم بالإنجليزية *" /><asp:TextBox ID="nameEn" runat="server" CssClass="form-control" MaxLength="200" dir="ltr" /></div>
                            <div class="mb-3"><asp:Label runat="server" AssociatedControlID="sortOrder" CssClass="form-label" Text="الترتيب *" /><asp:TextBox ID="sortOrder" runat="server" CssClass="form-control" TextMode="Number" min="0" Text="0" /></div>
                            <div class="d-flex flex-wrap gap-2">
                                <asp:Button ID="saveLevel" runat="server" CssClass="btn btn-primary" Text="حفظ المستوى" OnClick="SaveLevel_Click" />
                                <asp:Panel ID="deleteAction" runat="server" Visible="false">
                                    <button type="button" class="btn btn-label-danger" data-bs-toggle="modal" data-bs-target="#deleteLevelModal">حذف المستوى</button>
                                </asp:Panel>
                            </div>
                        </asp:Panel>
                    </section>
                </div>
            </div>
            <asp:Panel ID="deleteLevelModal" runat="server" ClientIDMode="Static" CssClass="modal fade" Visible="false" tabindex="-1" aria-labelledby="deleteLevelHeading">
                <div class="modal-dialog modal-dialog-centered"><div class="modal-content">
                    <div class="modal-header"><h2 class="modal-title h5" id="deleteLevelHeading">حذف المستوى</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق"></button></div>
                    <div class="modal-body">هل تريد حذف هذا المستوى؟ ستُزال ارتباطاته بحسابات الموظفين والعملاء.</div>
                    <div class="modal-footer"><button type="button" class="btn btn-label-secondary" data-bs-dismiss="modal">إلغاء</button><asp:Button ID="deleteLevel" runat="server" CssClass="btn btn-danger" Text="تأكيد الحذف" OnClick="DeleteLevel_Click" /></div>
                </div></div>
            </asp:Panel>
        </asp:Panel>
        <asp:PlaceHolder ID="accountTabs" runat="server" Visible="false">
            <nav aria-label="طريقة تحديد المستويات">
                <ul class="nav nav-pills mb-4">
                    <li class="nav-item"><asp:HyperLink ID="singleTab" runat="server" CssClass="nav-link" /></li>
                    <li class="nav-item"><asp:HyperLink ID="groupTab" runat="server" CssClass="nav-link" /></li>
                </ul>
            </nav>
        </asp:PlaceHolder>
        <asp:Panel ID="accountPicker" runat="server" CssClass="card" Visible="false">
            <div class="card-header"><h2 class="card-title mb-0"><asp:Literal ID="pickerHeading" runat="server" /></h2></div>
            <div class="card-body">
                <asp:Panel ID="singlePicker" runat="server" CssClass="mb-3">
                    <asp:Label runat="server" AssociatedControlID="singleAccount" CssClass="form-label" Text="الحساب" />
                    <asp:DropDownList ID="singleAccount" runat="server" ClientIDMode="Static" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="SingleAccount_Changed" />
                </asp:Panel>
                <asp:Panel ID="groupPicker" runat="server">
                <div class="mb-3">
                    <label for="accountSearch" class="form-label">البحث في الحسابات</label>
                    <div class="input-group input-group-merge">
                        <span class="input-group-text"><i class="bx bx-search" aria-hidden="true"></i></span>
                        <input id="accountSearch" type="search" class="form-control" placeholder="الاسم أو رقم الحساب" />
                    </div>
                </div>
                <fieldset aria-describedby="accountsHint">
                    <legend class="form-label">الحسابات</legend>
                    <div id="accountRows" class="overflow-auto border rounded p-2" style="max-height: 16rem">
                        <asp:CheckBoxList ID="accounts" runat="server" ClientIDMode="Static" RepeatLayout="UnorderedList" CssClass="list-unstyled mb-0" />
                    </div>
                </fieldset>
                <p id="accountsHint" class="form-text mb-0"><asp:Literal ID="pickerHint" runat="server" /></p>
                <p id="accountSearchEmpty" class="form-text mb-0" role="status" hidden>لا توجد حسابات مطابقة للبحث.</p>
                </asp:Panel>
                <asp:Panel ID="emptyAccounts" runat="server" CssClass="text-muted">لا توجد حسابات متاحة.</asp:Panel>
            </div>
        </asp:Panel>
        <asp:Panel ID="assignment" runat="server" CssClass="card mt-3" Visible="false">
            <div class="card-header" id="accountLevels"><h2 class="card-title mb-0"><asp:Literal ID="targetHeading" runat="server" Mode="Encode" /></h2></div>
            <div class="card-body">
                <p class="text-muted"><asp:Literal ID="assignmentHint" runat="server" /></p>
                <fieldset class="mb-3">
                    <legend class="form-label">المستويات</legend>
                    <asp:CheckBoxList ID="choices" runat="server" RepeatLayout="UnorderedList" CssClass="guide-level-choices list-unstyled row row-cols-1 row-cols-md-2 g-2 mb-0" />
                </fieldset>
                <asp:Panel ID="noChoices" runat="server" CssClass="alert alert-info">أضف مستوى أولًا من <a href="Levels.aspx">إدارة مستويات الدليل</a>.</asp:Panel>
            </div>
            <asp:Panel ID="assignmentFooter" runat="server" CssClass="card-footer border-top">
                <asp:Button ID="saveAssignment" runat="server" CssClass="btn btn-primary" Text="حفظ المستويات" OnClick="SaveAssignment_Click" />
            </asp:Panel>
        </asp:Panel>
    </div>
    <script>
        document.addEventListener('DOMContentLoaded', function () {
            const single = document.getElementById('singleAccount');
            if (single && window.jQuery && jQuery.fn.select2) {
                // Initialize after the shared template's jQuery ready handlers.
                jQuery(function () {
                    const field = jQuery(single);
                    field.wrap('<div class="position-relative"></div>').select2({
                        width: '100%',
                        dir: 'rtl',
                        dropdownParent: field.parent(),
                        minimumResultsForSearch: 0,
                        placeholder: 'ابحث بالاسم أو رقم الحساب',
                        language: { noResults: () => 'لا توجد نتائج مطابقة' }
                    });
                });
            }
            const rows = document.querySelectorAll('#accountRows li');
            const search = document.getElementById('accountSearch');
            if (!rows.length || !search) return;
            const empty = document.getElementById('accountSearchEmpty');
            const normalize = text => text.toLowerCase().replace(/[\u064b-\u065f\u0670\u0640]/g, '').replace(/[أإآ]/g, 'ا').trim();
            search.addEventListener('input', () => {
                const query = normalize(search.value);
                let matched = false;
                for (const row of rows) {
                    const matches = normalize(row.textContent).includes(query);
                    row.hidden = !matches;
                    matched = matched || matches;
                }
                empty.hidden = matched;
            });
            search.addEventListener('keydown', event => {
                if (event.key === 'Enter') event.preventDefault();
            });
        });
    </script>
    <script>
        if (window.parent !== window && new URLSearchParams(location.search).has('embedded')) {
            document.documentElement.classList.add('guide-embedded-editor');
        }
    </script>
    <script>
        document.addEventListener('click', function (event) {
            const link = event.target.closest('a[href*="edit="]');
            if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey ||
                event.metaKey || event.shiftKey || event.altKey || window.parent !== window) return;
            if (typeof HTMLDialogElement === 'undefined' || !HTMLDialogElement.prototype.showModal) return;
            event.preventDefault();

            // Keep the editor's own Web Forms state, including attachment controls and validation.
            const dialog = document.createElement('dialog');
            dialog.className = 'guide-edit-dialog';
            dialog.setAttribute('aria-label', link.title || 'تعديل المستوى');
            const close = document.createElement('button');
            close.type = 'button';
            close.className = 'btn btn-label-secondary';
            close.textContent = 'إغلاق';
            close.addEventListener('click', () => dialog.close());
            const frame = document.createElement('iframe');
            frame.title = dialog.getAttribute('aria-label');
            frame.addEventListener('load', () => {
                const url = new URL(frame.contentWindow.location.href);
                if (url.searchParams.has('edit')) {
                    const content = frame.contentDocument;
                    content.documentElement.classList.add('guide-embedded-editor');
                    const level = content.querySelector('#guideLevelEditor');
                    if (level) level.scrollIntoView({ block: 'start' });
                }
                if (url.searchParams.has('saved')) {
                    dialog.close();
                    window.location.assign(url.href);
                }
            });
            dialog.append(close, frame);
            dialog.addEventListener('close', () => {
                dialog.remove();
                link.focus();
            }, { once: true });
            const editorUrl = new URL(link.href);
            editorUrl.searchParams.set('embedded', '1');
            frame.src = editorUrl.href;
            link.closest('.guide-admin').append(dialog);
            dialog.showModal();
        });
    </script>
</asp:Content>
