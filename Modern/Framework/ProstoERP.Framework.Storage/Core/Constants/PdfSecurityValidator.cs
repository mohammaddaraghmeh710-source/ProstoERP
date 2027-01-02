using System.Text;

namespace ProstoERP.Framework.Storage.Core.Constants;

/// <summary>
///     Validates PDF files for security threats like embedded JavaScript and malicious scripts
/// </summary>
public static class PdfSecurityValidator
{
    // PDF keywords that indicate JavaScript presence
    private static readonly string[] _javaScriptKeywords = new[]
    {
        "/JavaScript",
        "/JS",
        "/OpenAction",
        "/AA", // Additional Actions
        "/Launch",
        "/SubmitForm",
        "/ImportData",
        "/GoToR", // Remote GoTo action
        "/GoToE", // Embedded GoTo action
        "/Sound",
        "/Movie",
        "/RichMedia",
        "/3D",
        "/AcroForm"
    };

    // Dangerous script-related patterns
    private static readonly string[] _dangerousPatterns = new[]
    {
        "eval(",
        "unescape(",
        "String.fromCharCode(",
        "app.alert(",
        "this.exportDataObject(",
        "getURL(",
        "submitForm(",
        "importDataObject(",
        "spell.customDictionaryOpen("
    };

    /// <summary>
    ///     Validates if a PDF stream contains JavaScript or potentially malicious scripts
    /// </summary>
    /// <param name="stream">The PDF file stream to validate</param>
    /// <param name="maxBytesToScan">Maximum number of bytes to scan (default: 5MB for performance)</param>
    /// <returns>True if PDF is safe (no JavaScript detected), False if JavaScript is found</returns>
    public static async Task<bool> ValidatePdfSecurity(Stream stream, int maxBytesToScan = 5 * 1024 * 1024)
    {
        if (stream == null || stream.Length == 0)
            return false;

        var originalPosition = stream.Position;
        stream.Position = 0;

        try
        {
            // Read the PDF content (up to maxBytesToScan for performance)
            var bytesToRead = (int)Math.Min(stream.Length, maxBytesToScan);
            var buffer = new byte[bytesToRead];
            var bytesRead = await stream.ReadAsync(buffer, 0, bytesToRead);

            if (bytesRead == 0)
                return false;

            // Convert to string for pattern matching
            // PDFs use ASCII/binary encoding, so we need to be careful
            var content = Encoding.ASCII.GetString(buffer, 0, bytesRead);

            // Check for JavaScript keywords
            foreach (var keyword in _javaScriptKeywords)
                if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return false; // JavaScript keyword found

            // Check for dangerous script patterns
            foreach (var pattern in _dangerousPatterns)
                if (content.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                    return false; // Dangerous pattern found

            return true; // No JavaScript or dangerous patterns detected
        }
        finally
        {
            // Reset stream position
            stream.Position = originalPosition;
        }
    }

    /// <summary>
    ///     Validates if a byte array contains JavaScript or potentially malicious scripts
    /// </summary>
    /// <param name="pdfBytes">The PDF file bytes to validate</param>
    /// <param name="maxBytesToScan">Maximum number of bytes to scan (default: 5MB)</param>
    /// <returns>True if PDF is safe (no JavaScript detected), False if JavaScript is found</returns>
    public static bool ValidatePdfSecurity(byte[] pdfBytes, int maxBytesToScan = 5 * 1024 * 1024)
    {
        if (pdfBytes == null || pdfBytes.Length == 0)
            return false;

        // Scan up to maxBytesToScan for performance
        var bytesToScan = Math.Min(pdfBytes.Length, maxBytesToScan);
        var content = Encoding.ASCII.GetString(pdfBytes, 0, bytesToScan);

        // Check for JavaScript keywords
        foreach (var keyword in _javaScriptKeywords)
            if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return false; // JavaScript keyword found

        // Check for dangerous script patterns
        foreach (var pattern in _dangerousPatterns)
            if (content.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return false; // Dangerous pattern found

        return true; // No JavaScript or dangerous patterns detected
    }

    /// <summary>
    ///     Gets detailed information about what dangerous content was found in the PDF
    /// </summary>
    /// <param name="stream">The PDF file stream to analyze</param>
    /// <param name="maxBytesToScan">Maximum number of bytes to scan</param>
    /// <returns>List of detected threats, empty if safe</returns>
    public static async Task<List<string>> GetDetectedThreats(Stream stream, int maxBytesToScan = 5 * 1024 * 1024)
    {
        var threats = new List<string>();

        if (stream == null || stream.Length == 0)
            return threats;

        var originalPosition = stream.Position;
        stream.Position = 0;

        try
        {
            var bytesToRead = (int)Math.Min(stream.Length, maxBytesToScan);
            var buffer = new byte[bytesToRead];
            var bytesRead = await stream.ReadAsync(buffer, 0, bytesToRead);

            if (bytesRead == 0)
                return threats;

            var content = Encoding.ASCII.GetString(buffer, 0, bytesRead);

            // Check for JavaScript keywords
            foreach (var keyword in _javaScriptKeywords)
                if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    threats.Add($"JavaScript keyword detected: {keyword}");

            // Check for dangerous patterns
            foreach (var pattern in _dangerousPatterns)
                if (content.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                    threats.Add($"Dangerous script pattern detected: {pattern}");

            return threats;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
}
