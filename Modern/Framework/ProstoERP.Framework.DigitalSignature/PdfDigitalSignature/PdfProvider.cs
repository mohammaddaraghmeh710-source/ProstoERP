using ProstoERP.Contracts.Common.Resources.Shared;
using System.Security.Cryptography;
using iText.Kernel.Pdf;
using iText.Signatures;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Framework.DigitalSignature.Core;
using ProstoERP.Framework.DigitalSignature.Interfaces;

namespace ProstoERP.Framework.DigitalSignature.PdfDigitalSignature;

public class PdfProvider : IDigitalSignatureProvider
{
    public async Task<BaseResponse<VerificationResponseData>> VerifySignatureAsync(
        VerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (request.SignedDocument is null or { Length: 0 })
                    return BaseResponse<VerificationResponseData>.Error(SharedResource.SignedDocumentRequired);

                request.SignedDocument!.Position = 0;

                var signatures = new List<SignatureInfo>();
                var messages = new List<string>();

                bool isValid = true;
                bool isDocumentIntact = true;
                bool isCertificateValid = true;
                bool? isCertificateTrusted = null;
                bool? isRevoked = null;
                bool? isTimestampValid = null;

                using (var reader = new PdfReader(request.SignedDocument))
                using (var document = new PdfDocument(reader))
                {
                    var signatureUtil = new SignatureUtil(document);
                    var signatureNames = signatureUtil.GetSignatureNames();

                    if (!signatureNames.Any())
                    {
                        return BaseResponse<VerificationResponseData>.Error(SharedResource.NoSignatures);
                    }

                    foreach (var signatureName in signatureNames)
                    {
                        try
                        {
                            var pkcs7 = signatureUtil.ReadSignatureData(signatureName);

                            // Verify document integrity
                            bool docIntact = signatureUtil.SignatureCoversWholeDocument(signatureName);
                            if (!docIntact)
                            {
                                isDocumentIntact = false;
                                messages.Add(string.Format(SharedResource.PartialSignature, signatureName));
                            }

                            // Verify signature
                            bool sigValid = pkcs7.VerifySignatureIntegrityAndAuthenticity();
                            if (!sigValid)
                            {
                                isValid = false;
                                messages.Add(string.Format(SharedResource.InvalidSignature, signatureName));
                            }

                            // Extract certificate info
                            var cert = pkcs7.GetSigningCertificate();
                            var certSubject = cert.GetSubjectDN().ToString();
                            var certIssuer = cert.GetIssuerDN().ToString();
                            var serialNumber = cert.GetSerialNumber().ToString();

                            // Check certificate validity period
                            var verificationTime = request.VerificationTime ?? pkcs7.GetSignDate();
                            var notBefore = cert.GetNotBefore();
                            var notAfter = cert.GetNotAfter();

                            if (verificationTime < notBefore || verificationTime > notAfter)
                            {
                                isCertificateValid = false;
                                messages.Add(string.Format(SharedResource.InvalidCertificate, signatureName));
                            }

                            var timeStampTokenInfo = pkcs7.GetTimeStampTokenInfo();
                            var signatureInfo = new SignatureInfo
                            {
                                SignerName = ExtractNameFromDn(certSubject ?? ""),
                                SigningTime = pkcs7.GetSignDate(),
                                Reason = pkcs7.GetReason() ?? "",
                                Location = pkcs7.GetLocation() ?? "",
                                ContactInfo = null, // Not available in new API
                                CertificateSubject = certSubject ?? "",
                                CertificateIssuer = certIssuer ?? "",
                                CertificateSerialNumber = serialNumber ?? "",
                                CertificateValidFrom = notBefore,
                                CertificateValidTo = notAfter,
                                SignatureFieldName = signatureName,
                                HasTimestamp = timeStampTokenInfo != null,
                                TimestampTime = timeStampTokenInfo?.GetGenTime(),
                                IsPAdES = null
                            };

                            signatures.Add(signatureInfo);
                        }
                        catch (Exception) when (!cancellationToken.IsCancellationRequested)
                        {
                            isValid = false;
                            messages.Add(SharedResource.VerificationError);
                        }
                    }
                }

                var verificationData = new VerificationResponseData
                {
                    IsValid = isValid,
                    IsDocumentIntact = isDocumentIntact,
                    IsCertificateValid = isCertificateValid,
                    IsCertificateTrusted = isCertificateTrusted,
                    IsRevoked = isRevoked,
                    IsTimestampValid = isTimestampValid,
                    Signatures = signatures,
                    Messages = messages.Any() ? messages : null,
                };

                return BaseResponse<VerificationResponseData>.Success(verificationData);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                return BaseResponse<VerificationResponseData>.Error(SharedResource.VerificationError);
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Calculates SHA256 hash of the PDF document for signing
    /// </summary>
    public async Task<BaseResponse<string>> CalculateHashAsync(
        MemoryStream document,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (document is null or { Length: 0 })
                return BaseResponse<string>.Error(SharedResource.DocumentRequired);

            document!.Position = 0;

            using (var sha256 = SHA256.Create())
            {
                byte[] hashBytes = await sha256.ComputeHashAsync(document, cancellationToken);
                string hashBase64 = Convert.ToBase64String(hashBytes);

                return BaseResponse<string>.Success(hashBase64);
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return BaseResponse<string>.Error(SharedResource.HashError);
        }
    }

    #region Private Helper Methods

    private string ExtractNameFromDn(string distinguishedName)
    {
        // Extract CN (Common Name) from DN
        var parts = distinguishedName.Split(',');
        var cnPart = parts.FirstOrDefault(p => p.Trim().StartsWith("CN=", StringComparison.OrdinalIgnoreCase));

        if (cnPart != null)
        {
            return cnPart.Substring(cnPart.IndexOf('=') + 1).Trim();
        }

        return distinguishedName;
    }

    #endregion
}
