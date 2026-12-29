<%@ Page Language="vb" AutoEventWireup="false" CodeBehind="Login.aspx.vb" Inherits="CRM.Login" %>
<!doctype html>
<html lang="ar" dir="rtl" class="light-style customizer-hide" data-theme="theme-default" data-assets-path="/assets/">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>تسجيل الدخول | مايوركا</title>
    <link rel="icon" href="/assets/img/Prosto/Fav-Red.png" />
    <link rel="stylesheet" href="/assets/vendor/fonts/boxicons.css" />
    <link rel="stylesheet" href="/assets/vendor/css/rtl/core.css" />
    <link rel="stylesheet" href="/assets/vendor/css/rtl/theme-default.css" />
    <link rel="stylesheet" href="/assets/css/demo.css" />
    <link rel="stylesheet" href="/assets/vendor/css/pages/page-auth.css" />
    <link rel="stylesheet" href="/assets/css/erp-theme.css?v=20260906" />
    <style>
        @media (min-width: 768px) {
            .erp-ui .authentication-basic .authentication-inner::before,
            .erp-ui .authentication-basic .authentication-inner::after { display: block; pointer-events: none; }
        }
    </style>
    <% If Not IsPostBack Then %>
    <link rel="stylesheet" href="/Modules/Splash/splash.css?v=2" />
    <script id="splashBeforeLogin" src="/Modules/Splash/view.js?v=5" defer></script>
    <% End If %>
</head>
<body class="erp-ui">
    <main class="authentication-wrapper authentication-basic container-p-y px-3">
        <div class="authentication-inner py-4">
            <div class="card">
                <div class="card-body">
                    <div class="app-brand justify-content-center">


                        <div class="app-brand-link gap-2">
                            <span class="app-brand-logo"><img src="/assets/img/Prosto/Logo_Circle.png" width="48" height="48" alt="مايوركا" /></span>
                            <%--<span class="app-brand-text h3 mb-0 fw-bold">مايوركا</span>--%>
                        </div>
                    </div>
                    <h1 class="h4 mb-2">تسجيل الدخول</h1>
                    <p class="text-muted mb-4">اختر نوع الحساب وأدخل بياناتك للمتابعة.</p>

                    <form id="formAuthentication" runat="server" class="mb-3">
                        <asp:Panel ID="pnlAlert" runat="server" CssClass="alert alert-danger" Visible="false" role="alert"><asp:Label ID="lblAlert" runat="server" /></asp:Panel>
                        <asp:Panel ID="pnlInfo" runat="server" CssClass="alert alert-info" Visible="false" role="status"><asp:Label ID="lblInfo" runat="server" /></asp:Panel>
                        <div class="mb-3">
                            <asp:Label runat="server" AssociatedControlID="ddlAccountKind" CssClass="form-label" Text="نوع الحساب" />
                            <asp:DropDownList ID="ddlAccountKind" runat="server" CssClass="form-select">
                                <asp:ListItem Value="admin" Text="مدير نظام" />
                                <asp:ListItem Value="employee" Text="موظف" Selected="True" />
                                <asp:ListItem Value="customer" Text="عميل" />
                            </asp:DropDownList>
                        </div>
                        <div class="mb-3">
                            <asp:Label runat="server" AssociatedControlID="txtUserName" CssClass="form-label" Text="اسم المستخدم" />
                            <asp:TextBox ID="txtUserName" runat="server" CssClass="form-control" MaxLength="100" autocomplete="username" />
                        </div>
                        <div class="mb-3 form-password-toggle">
                            <div class="d-flex justify-content-between align-items-baseline gap-2">
                                <asp:Label runat="server" AssociatedControlID="txtPassword" CssClass="form-label" Text="كلمة المرور" />
                                <a href="/ForgotPassword.aspx"><small>نسيت كلمة المرور؟</small></a>
                            </div>
                            <div class="input-group input-group-merge">
                                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control" MaxLength="128" autocomplete="current-password" />
                                <button type="button" id="togglePwd" class="input-group-text cursor-pointer" aria-label="إظهار كلمة المرور" aria-pressed="false"><i class="bx bx-hide" aria-hidden="true"></i></button>
                            </div>
                        </div>
                        <asp:Button ID="btnLogin" runat="server" OnClick="btnLogin_Click" CssClass="btn btn-primary d-grid w-100" Text="تسجيل الدخول" />
                    </form>
                    <p class="text-center text-muted small mb-0">لإنشاء حساب عميل، تواصل مع مدير النظام.</p>
                </div>
            </div>
        </div>
    </main>
    <script>
        const toggle = document.getElementById('togglePwd');
        const password = document.getElementById('<%= txtPassword.ClientID %>');
        toggle.addEventListener('click', function () {
            const show = password.type === 'password';
            password.type = show ? 'text' : 'password';
            toggle.setAttribute('aria-pressed', String(show));
            toggle.setAttribute('aria-label', show ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور');
            toggle.querySelector('i').className = show ? 'bx bx-show' : 'bx bx-hide';
        });
    </script>
</body>
</html>
