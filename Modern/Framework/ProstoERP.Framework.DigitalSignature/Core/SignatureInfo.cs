namespace ProstoERP.Framework.DigitalSignature.Core;

/// <summary>
/// Contains information about a digital signature
/// </summary>
public class SignatureInfo
{
    /// <summary>
    /// Name of the signer from the certificate
    /// </summary>
    public required string SignerName { get; init; }

    /// <summary>
    /// The time when the signature was applied
    /// </summary>
    public required DateTime SigningTime { get; init; }

    /// <summary>
    /// Reason for signing
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// Location where signing occurred
    /// </summary>
    public string? Location { get; init; }

    /// <summary>
    /// Contact information
    /// </summary>
    public string? ContactInfo { get; init; }

    /// <summary>
    /// Certificate subject distinguished name
    /// </summary>
    public required string CertificateSubject { get; init; }

    /// <summary>
    /// Certificate issuer distinguished name
    /// </summary>
    public required string CertificateIssuer { get; init; }

    /// <summary>
    /// Certificate serial number
    /// </summary>
    public required string CertificateSerialNumber { get; init; }

    /// <summary>
    /// Certificate validity start date
    /// </summary>
    public required DateTime CertificateValidFrom { get; init; }

    /// <summary>
    /// Certificate validity end date
    /// </summary>
    public required DateTime CertificateValidTo { get; init; }

    /// <summary>
    /// Signature field name in the PDF
    /// </summary>
    public string? SignatureFieldName { get; init; }

    /// <summary>
    /// Whether the signature has a timestamp
    /// </summary>
    public bool HasTimestamp { get; init; }

    /// <summary>
    /// Timestamp time if available
    /// </summary>
    public DateTime? TimestampTime { get; init; }

    /// <summary>
    /// Whether this is a PAdES signature
    /// </summary>
    public bool? IsPAdES { get; init; }

    /// <summary>
    /// PAdES level (e.g., B-B, B-T, B-LT, B-LTA)
    /// </summary>
    public string? PAdESLevel { get; init; }
}
