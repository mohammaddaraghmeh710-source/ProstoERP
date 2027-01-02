namespace ProstoERP.Framework.DigitalSignature.Core;

/// <summary>
/// Represents the data returned after verifying a signed document
/// </summary>
public class VerificationResponseData
{
    /// <summary>
    /// Signature integrity only. Certificate trust, revocation and timestamp validation are not evaluated.
    /// </summary>
    public required bool IsValid { get; init; }

    /// <summary>
    /// Indicates whether the document has been modified after signing
    /// </summary>
    public required bool IsDocumentIntact { get; init; }

    /// <summary>
    /// Indicates whether the certificate is valid
    /// </summary>
    public required bool IsCertificateValid { get; init; }

    /// <summary>
    /// Indicates whether the certificate is trusted
    /// </summary>
    public bool? IsCertificateTrusted { get; init; }

    /// <summary>
    /// Indicates whether the certificate is revoked
    /// </summary>
    public bool? IsRevoked { get; init; }

    /// <summary>
    /// Indicates whether the timestamp is valid (if present)
    /// </summary>
    public bool? IsTimestampValid { get; init; }

    /// <summary>
    /// List of signatures found in the document
    /// </summary>
    public required List<SignatureInfo> Signatures { get; init; }

    /// <summary>
    /// Error messages or warnings
    /// </summary>
    public List<string>? Messages { get; init; }

    /// <summary>
    /// Detailed verification report
    /// </summary>
    public string? DetailedReport { get; init; }
}
