<%@ Page Title="دليل العمل" Language="VB" Inherits="CRM.SystemGuideLibraryPage" %>
<%@ Register TagPrefix="uc" TagName="GuideReader" Src="~/Controls/SystemGuideReader.ascx" %>
<!doctype html>
<html lang="ar" dir="rtl" class="light-style" data-theme="theme-default" data-assets-path="/assets/">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link rel="stylesheet" href="/assets/vendor/fonts/boxicons.css" />
    <link rel="stylesheet" href="/assets/vendor/css/rtl/core.css" />
    <link rel="stylesheet" href="/assets/vendor/css/rtl/theme-default.css" />
    <link rel="stylesheet" href="/assets/css/crm.css" />
    <link rel="stylesheet" href="/assets/css/crm-list.css" />
    <link rel="stylesheet" href="/assets/vendor/ckeditor5/49.1.0/ckeditor5-content.css" />
    <link rel="stylesheet" href="/assets/css/system-guide-content.css?v=1" />
    <link rel="stylesheet" href="/assets/css/system-guide-reader.css?v=15" />
</head>
<body>
    <form id="libraryGlobalSearch" method="get" action="Library.aspx" role="search"></form>
    <form runat="server">
        <header class="guide-library-bar">
            <div class="container-xxl d-flex flex-wrap gap-2 align-items-center justify-content-between py-2">
                <a class="fw-semibold text-white" href="Library.aspx"><i class="bx bx-book-open me-2" aria-hidden="true"></i>دليل العمل</a>
                <div class="d-flex flex-wrap align-items-center gap-2">
                    <span class="text-break"><%: AccountName %></span>
                    <a class="btn btn-sm btn-label-secondary text-nowrap" href="<%: PortalHomeUrl %>">العودة إلى البوابة</a>
                    <asp:Button runat="server" Text="تسجيل الخروج" CssClass="btn btn-sm btn-label-secondary text-nowrap" OnClick="Logout_Click" />
                </div>
            </div>
        </header>
        <main class="container-xxl py-4 py-md-5 guide-library">
            <div class="guide-library-intro pb-4 mb-4">
                <div class="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-4">
                    <h1 class="h2 guide-library-title mb-0">أهلًا بك</h1>
                    <% If Not String.IsNullOrEmpty(libraryReader.LibraryBackUrl) Then %>
                        <a class="btn btn-label-secondary" href="<%: libraryReader.LibraryBackUrl %>"><i class="bx bx-right-arrow-alt me-1" aria-hidden="true"></i>العودة</a>
                    <% End If %>
                </div>
                <div class="guide-library-notice mb-4">
                    <p class="fw-normal mb-1">يجب على الجميع الالتزام بجميع أحكام دليل التشغيل. وتُعرّض مخالفة أيٍّ منها مرتكبها للمساءلة الإدارية.</p>
                    <p class="text-muted mb-0">مرجع واحد ومعايير موحّدة.</p>
                </div>
                <div class="input-group input-group-merge input-group-lg guide-library-search">
                    <span class="input-group-text"><i class="bx bx-search" aria-hidden="true"></i></span>
                    <input type="search" name="q" form="libraryGlobalSearch" class="form-control" maxlength="150"
                        value="<%: Request.QueryString("q") %>" placeholder="ابحث في دليل العمل" aria-label="البحث العام في دليل العمل" required />
                    <button type="submit" form="libraryGlobalSearch" class="btn btn-primary">بحث</button>
                </div>
            </div>
            <uc:GuideReader ID="libraryReader" runat="server" />
        </main>
    </form>
    <script src="/assets/vendor/js/bootstrap.js"></script>
</body>
</html>
