namespace ProstoERP.Framework.ReCaptcha.Core.Contracts;

/// <summary>
///     Action names minted by the portals and verified server-side. Keep in sync with
///     <c>ReCaptchaAction</c> in each client-app's <c>common/utils/recaptcha/googleReCaptcha.ts</c>.
/// </summary>
public static class ReCaptchaActions
{
    public const string Login = "Login";
    public const string EstablishmentLogin = "EstablishmentLogin";
    public const string ForgotPassword = "ForgotPassword";
    public const string Signup = "Signup";
}
