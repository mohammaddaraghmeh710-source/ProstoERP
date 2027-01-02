using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Framework.DigitalSignature.Core;

namespace ProstoERP.Framework.DigitalSignature.Interfaces;

/// <summary>
/// Interface for digital signature providers
/// </summary>
public interface IDigitalSignatureProvider
{
    /// <summary>
    /// Verifies the signature of a signed document
    /// </summary>
    /// <param name="request">The verification request containing the signed document</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>BaseResponse with verification results</returns>
    Task<BaseResponse<VerificationResponseData>> VerifySignatureAsync(
        VerificationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates SHA256 hash of the document for signing
    /// </summary>
    /// <param name="document">The document stream</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>BaseResponse with Base64 encoded SHA256 hash</returns>
    Task<BaseResponse<string>> CalculateHashAsync(
        MemoryStream document,
        CancellationToken cancellationToken = default);
}
