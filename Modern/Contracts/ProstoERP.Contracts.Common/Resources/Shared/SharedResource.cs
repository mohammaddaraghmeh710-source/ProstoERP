using System.Globalization;
using System.Resources;

namespace ProstoERP.Contracts.Common.Resources.Shared;

public static class SharedResource
{
    private static readonly ResourceManager Manager = new(typeof(SharedResource));

    private static string Get(string key) =>
        Manager.GetString(key, CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException(key);

    public static string LookupTranslations => Get(nameof(LookupTranslations));
    public static string LookupMissing => Get(nameof(LookupMissing));
    public static string LookupForbidden => Get(nameof(LookupForbidden));
    public static string OrganizationName => Get(nameof(OrganizationName));
    public static string AllRightsReserved => Get(nameof(AllRightsReserved));
    public static string CreatedAt => Get(nameof(CreatedAt));
    public static string For => Get(nameof(For));
    public static string ElapsedTime => Get(nameof(ElapsedTime));
    public static string DateAndTime => Get(nameof(DateAndTime));
    public static string Hour_One => Get(nameof(Hour_One));
    public static string Hour_Other => Get(nameof(Hour_Other));
    public static string Minute_One => Get(nameof(Minute_One));
    public static string Minute_Other => Get(nameof(Minute_Other));
    public static string Hour_One_Ago => Get(nameof(Hour_One_Ago));
    public static string Hour_Other_Ago => Get(nameof(Hour_Other_Ago));
    public static string Minute_One_Ago => Get(nameof(Minute_One_Ago));
    public static string Minute_Other_Ago => Get(nameof(Minute_Other_Ago));
    public static string BrandAccessDenied => Get(nameof(BrandAccessDenied));
    public static string DeviceApprovalRequired => Get(nameof(DeviceApprovalRequired));
    public static string DeviceRequestLimit => Get(nameof(DeviceRequestLimit));
    public static string ServerError => Get(nameof(ServerError));
    public static string AuthenticationFailed => Get(nameof(AuthenticationFailed));
    public static string HttpsRequired => Get(nameof(HttpsRequired));
    public static string SessionInvalid => Get(nameof(SessionInvalid));
    public static string InvalidRequest => Get(nameof(InvalidRequest));
    public static string PageIndex => Get(nameof(PageIndex));
    public static string PageSize => Get(nameof(PageSize));
    public static string PageOffset => Get(nameof(PageOffset));
    public static string SearchUnsupported => Get(nameof(SearchUnsupported));
    public static string Required => Get(nameof(Required));
    public static string FilterUnsupported => Get(nameof(FilterUnsupported));
    public static string SortUnsupported => Get(nameof(SortUnsupported));
    public static string UserId => Get(nameof(UserId));
    public static string SignedDocumentRequired => Get(nameof(SignedDocumentRequired));
    public static string NoSignatures => Get(nameof(NoSignatures));
    public static string PartialSignature => Get(nameof(PartialSignature));
    public static string InvalidSignature => Get(nameof(InvalidSignature));
    public static string InvalidCertificate => Get(nameof(InvalidCertificate));
    public static string VerificationError => Get(nameof(VerificationError));
    public static string DocumentRequired => Get(nameof(DocumentRequired));
    public static string TooManyRequests => Get(nameof(TooManyRequests));
    public static string HashError => Get(nameof(HashError));
}
