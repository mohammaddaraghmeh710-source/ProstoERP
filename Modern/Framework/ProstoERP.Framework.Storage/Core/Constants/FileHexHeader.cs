namespace ProstoERP.Framework.Storage.Core.Constants;

public class FileHexHeader
{
    // Extensions that share the same hex header (ZIP-based: 50 4B 03 04)
    private static readonly HashSet<string> _zipBasedExtensions = new()
    {
        ".zip", ".docx", ".xlsx", ".pptx", ".odt", ".ods", ".odp",
        ".jar", ".apk", ".epub", ".xlsm", ".pptm", ".docm"
    };

    private static readonly Dictionary<string, string> _hexHeaders = new()
    {
        // ==================== Document Files ====================
        { ".pdf", "25 50 44 46" }, // PDF document (%PDF)
        { ".doc", "D0 CF 11 E0 A1 B1 1A E1" }, // Microsoft Office 97-2003
        { ".docx", "50 4B 03 04" }, // Office Open XML (ZIP-based)
        { ".xls", "D0 CF 11 E0 A1 B1 1A E1" }, // Microsoft Excel 97-2003
        { ".xlsx", "50 4B 03 04" }, // Office Open XML (ZIP-based)
        { ".ppt", "D0 CF 11 E0 A1 B1 1A E1" }, // Microsoft PowerPoint 97-2003
        { ".pptx", "50 4B 03 04" }, // Office Open XML (ZIP-based)
        { ".rtf", "7B 5C 72 74 66 31" }, // Rich Text Format ({\rtf1)
        { ".odt", "50 4B 03 04" }, // OpenDocument Text (ZIP-based)
        { ".ods", "50 4B 03 04" }, // OpenDocument Spreadsheet (ZIP-based)
        { ".odp", "50 4B 03 04" }, // OpenDocument Presentation (ZIP-based)

        // ==================== Image Files ====================
        { ".jpg", "FF D8 FF" }, // JPEG image
        { ".jpeg", "FF D8 FF" }, // JPEG image
        { ".png", "89 50 4E 47 0D 0A 1A 0A" }, // PNG image
        { ".gif", "47 49 46 38" }, // GIF image (GIF8)
        { ".bmp", "42 4D" }, // Bitmap image (BM)
        { ".tif", "49 49 2A 00" }, // TIFF image (little-endian)
        { ".tiff", "49 49 2A 00" }, // TIFF image (little-endian)
        { ".ico", "00 00 01 00" }, // Icon file
        { ".webp", "52 49 46 46" }, // WebP image (RIFF)
        { ".psd", "38 42 50 53" }, // Adobe Photoshop (8BPS)
        { ".svg", "3C 3F 78 6D 6C" }, // SVG (<?xml)

        // ==================== Video Files ====================
        { ".mp4", "00 00 00 18 66 74 79 70" }, // MP4 video
        { ".avi", "52 49 46 46" }, // AVI video (RIFF)
        { ".mov", "00 00 00 14 66 74 79 70" }, // QuickTime/MOV
        { ".wmv", "30 26 B2 75 8E 66 CF 11" }, // Windows Media Video
        { ".flv", "46 4C 56 01" }, // Flash Video (FLV)
        { ".mkv", "1A 45 DF A3" }, // Matroska video
        { ".webm", "1A 45 DF A3" }, // WebM video
        { ".3gp", "00 00 00 14 66 74 79 70" }, // 3GPP video
        { ".mpeg", "00 00 01 BA" }, // MPEG video
        { ".mpg", "00 00 01 BA" }, // MPEG video

        // ==================== Audio Files ====================
        { ".mp3", "FF FB" }, // MP3 audio (MPEG-1 Layer 3)
        { ".wav", "52 49 46 46" }, // WAV audio (RIFF)
        { ".flac", "66 4C 61 43" }, // FLAC audio (fLaC)
        { ".aac", "FF F1" }, // AAC audio
        { ".ogg", "4F 67 67 53" }, // Ogg audio (OggS)
        { ".wma", "30 26 B2 75 8E 66 CF 11" }, // Windows Media Audio
        { ".m4a", "00 00 00 20 66 74 79 70" }, // M4A audio
        { ".aif", "46 4F 52 4D" }, // AIFF audio (FORM)
        { ".aiff", "46 4F 52 4D" }, // AIFF audio (FORM)
        { ".mid", "4D 54 68 64" }, // MIDI audio (MThd)
        { ".midi", "4D 54 68 64" }, // MIDI audio (MThd)

        // ==================== Archive & Compression ====================
        { ".zip", "50 4B 03 04" }, // ZIP archive
        { ".rar", "52 61 72 21 1A 07" }, // RAR archive (Rar!)
        { ".7z", "37 7A BC AF 27 1C" }, // 7-Zip archive
        { ".gz", "1F 8B 08" }, // GZIP archive
        { ".tar", "75 73 74 61 72" }, // TAR archive (ustar)
        { ".bz2", "42 5A 68" }, // BZIP2 archive (BZh)
        { ".cab", "4D 53 43 46" }, // Microsoft Cabinet (MSCF)
        { ".iso", "43 44 30 30 31" }, // ISO image (CD001)

        // ==================== Executable & Binary ====================
        { ".exe", "4D 5A" }, // Windows executable (MZ)
        { ".dll", "4D 5A" }, // Windows DLL (MZ)
        { ".com", "4D 5A" }, // DOS executable (MZ)
        { ".class", "CA FE BA BE" }, // Java class file
        { ".dex", "64 65 78 0A 30 33 35 00" }, // Android DEX (dex.035.)
        { ".apk", "50 4B 03 04" }, // Android APK (ZIP-based)
        { ".jar", "50 4B 03 04" }, // Java Archive (ZIP-based)
        { ".so", "7F 45 4C 46" }, // Linux shared library (ELF)
        { ".elf", "7F 45 4C 46" }, // Executable and Linkable Format

        // ==================== Database Files ====================
        { ".sqlite", "53 51 4C 69 74 65 20 66 6F 72 6D 61 74 20 33 00" }, // SQLite database
        { ".db", "53 51 4C 69 74 65 20 66 6F 72 6D 61 74 20 33 00" }, // SQLite database
        { ".mdb", "00 01 00 00 53 74 61 6E 64 61 72 64 20 4A 65 74 20 44 42" }, // MS Access

        // ==================== Font Files ====================
        { ".ttf", "00 01 00 00 00" }, // TrueType font
        { ".otf", "4F 54 54 4F" }, // OpenType font (OTTO)
        { ".woff", "77 4F 46 46" }, // Web Open Font Format (wOFF)
        { ".woff2", "77 4F 46 32" }, // Web Open Font Format 2 (wOF2)

        // ==================== E-book Files ====================
        { ".epub", "50 4B 03 04" }, // EPUB (ZIP-based)
        { ".mobi", "42 4F 4F 4B 4D 4F 42 49" }, // Mobipocket eBook (BOOKMOBI)
        { ".azw", "42 4F 4F 4B 4D 4F 42 49" }, // Amazon Kindle (BOOKMOBI)

        // ==================== Email Files ====================
        { ".eml", "52 65 63 65 69 76 65 64 3A" }, // Email message (Received:)
        { ".pst", "21 42 44 4E" }, // Outlook PST (!BDN)
        { ".ost", "21 42 44 4E" }, // Outlook OST (!BDN)
        { ".msg", "D0 CF 11 E0 A1 B1 1A E1" }, // Outlook MSG

        // ==================== Certificate & Security ====================
        { ".cer", "30 82" }, // X.509 certificate
        { ".crt", "30 82" }, // X.509 certificate
        { ".der", "30 82" }, // DER certificate
        { ".p12", "30 82" }, // PKCS#12 certificate
        { ".pfx", "30 82" }, // PKCS#12 certificate
        { ".pem", "2D 2D 2D 2D 2D 42 45 47 49 4E" }, // PEM certificate (-----BEGIN)

        // ==================== CAD & 3D Files ====================
        { ".dwg", "41 43 31 30" }, // AutoCAD drawing (AC10)
        { ".dxf", "41 75 74 6F 43 41 44" }, // AutoCAD DXF (AutoCAD)
        { ".stl", "73 6F 6C 69 64" }, // STL 3D model (solid)
        { ".obj", "76 20" }, // Wavefront OBJ (v )
        { ".blend", "42 4C 45 4E 44 45 52" }, // Blender file (BLENDER)

        // ==================== Disk Images ====================
        { ".vmdk", "4B 44 4D" }, // VMware virtual disk (KDM)
        { ".vdi", "3C 3C 3C 20 4F 72 61 63 6C 65 20 56 4D" }, // VirtualBox disk image
        { ".vhd", "63 6F 6E 65 63 74 69 78" }, // Virtual Hard Disk (conectix)
        { ".dmg", "78 01 73 0D 62 62 60" }, // Apple Disk Image

        // ==================== Other Common Files ====================
        { ".swf", "46 57 53" }, // Adobe Flash (FWS)
        { ".torrent", "64 38 3A 61 6E 6E 6F 75 6E 63 65" }, // BitTorrent (d8:announce)
        { ".vcf", "42 45 47 49 4E 3A 56 43 41 52 44" }, // vCard (BEGIN:VCARD)
        { ".xml", "3C 3F 78 6D 6C" }, // XML file (<?xml)
        { ".html", "3C 21 44 4F 43 54 59 50 45 20 68 74 6D 6C" }, // HTML (<!DOCTYPE html)
        { ".htm", "3C 21 44 4F 43 54 59 50 45 20 68 74 6D 6C" }, // HTML (<!DOCTYPE html)
        { ".json", "7B" }, // JSON ({)
        { ".csv", "43 6F 6D 6D 61" }, // CSV (Comma)

        // ==================== System Files ====================
        { ".reg", "52 45 47 45 44 49 54" }, // Windows Registry (REGEDIT)
        { ".lnk", "4C 00 00 00 01 14 02 00" }, // Windows shortcut
        { ".sys", "4D 5A" }, // Windows system file (MZ)
        { ".drv", "4D 5A" }, // Windows driver (MZ)

        // ==================== Backup Files ====================
        { ".bak", "42 41 43 4B 55 50" }, // Generic backup (BACKUP)
        { ".tmp", "54 45 4D 50" }, // Temporary file (TEMP)

        // ==================== Script Files ====================
        { ".ps1", "23 21" }, // PowerShell script (#!)
        { ".sh", "23 21" }, // Shell script (#!)
        { ".bat", "40 65 63 68 6F" }, // Batch file (@echo)
        { ".py", "23 21" } // Python script (#!)
    };

    /// <summary>
    ///     Gets the hex header signature for a given file extension
    /// </summary>
    /// <param name="extension">File extension (e.g., ".pdf")</param>
    /// <returns>Hex header signature or null if not found</returns>
    public static string? GetHexHeaderFromExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        extension = extension.ToLower();
        _hexHeaders.TryGetValue(extension, out var hexHeader);
        return hexHeader;
    }

    /// <summary>
    ///     Validates if a file's byte header matches the expected hex signature for its extension
    /// </summary>
    /// <param name="fileBytes">First bytes of the file</param>
    /// <param name="extension">File extension</param>
    /// <returns>True if the header matches or extension is not in validation list, false if header mismatch</returns>
    public static bool ValidateFileHeader(byte[] fileBytes, string extension)
    {
        if (fileBytes == null || fileBytes.Length == 0)
            return false;

        extension = extension?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!extension.StartsWith('.'))
            extension = $".{extension}";

        if (extension == ".pdf")
        {
            for (var i = 0; i <= fileBytes.Length - 4; i++)
            {
                if (fileBytes[i] == 0x25 && fileBytes[i + 1] == 0x50 && fileBytes[i + 2] == 0x44 && fileBytes[i + 3] == 0x46)
                    return true;
            }
        }

        // Special handling for ZIP-based files (they all share the same header)
        // If it's a ZIP-based extension and has ZIP header, accept it
        if (_zipBasedExtensions.Contains(extension))
        {
            var hexString = BitConverter.ToString(fileBytes).Replace("-", " ");
            // Accept if it has the ZIP signature (50 4B 03 04)
            if (hexString.StartsWith("50 4B 03 04", StringComparison.OrdinalIgnoreCase)) return true;
        }

        var expectedHeader = GetHexHeaderFromExtension(extension);
        // If extension is not in our validation list, allow it (return true)
        // This way we only validate known file types
        if (string.IsNullOrEmpty(expectedHeader))
            return true;

        var actualHexString = BitConverter.ToString(fileBytes).Replace("-", " ");
        return actualHexString.StartsWith(expectedHeader, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Converts hex string to byte array
    /// </summary>
    /// <param name="hexString">Hex string (e.g., "FF D8 FF")</param>
    /// <returns>Byte array</returns>
    public static byte[] HexStringToByteArray(string hexString)
    {
        if (string.IsNullOrWhiteSpace(hexString))
            return Array.Empty<byte>();

        hexString = hexString.Replace(" ", "").Replace("-", "");

        if (hexString.Length % 2 != 0)
            throw new ArgumentException("Hex string must have an even number of characters");

        var bytes = new byte[hexString.Length / 2];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);

        return bytes;
    }

    /// <summary>
    ///     Gets all supported file extensions
    /// </summary>
    /// <returns>List of file extensions</returns>
    public static List<string> GetAllExtensions()
    {
        return _hexHeaders.Keys.ToList();
    }
}
