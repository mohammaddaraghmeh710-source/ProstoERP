namespace ProstoERP.Framework.DigitalSignature.Core;

/// <summary>
/// Represents a request to verify a digitally signed document
/// </summary>
public class VerificationRequest
{
    /// <summary>
    /// The signed document to be verified as a memory stream
    /// </summary>
    public required MemoryStream SignedDocument { get; init; }

    /// <summary>
    /// Specific date/time to verify the signature against (optional)
    /// If not provided, uses the signing time from the signature
    /// </summary>
    public DateTime? VerificationTime { get; init; }
}
