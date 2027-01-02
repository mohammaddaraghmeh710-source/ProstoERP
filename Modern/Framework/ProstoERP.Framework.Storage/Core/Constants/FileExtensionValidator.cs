namespace ProstoERP.Framework.Storage.Core.Constants;

/// <summary>
///     Validates file extensions against a blacklist of dangerous/executable file types
/// </summary>
public static class FileExtensionValidator
{
    // Comprehensive list of dangerous/executable file extensions that should be blocked
    private static readonly HashSet<string> _blockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        // Windows Executables
        ".exe", // Executable file
        ".dll", // Dynamic Link Library
        ".com", // DOS Command file
        ".bat", // Batch file
        ".cmd", // Windows Command Script
        ".msi", // Windows Installer Package
        ".scr", // Screen Saver (can be executable)
        ".vbs", // Visual Basic Script
        ".vbe", // VBScript Encoded Script
        ".js", // JavaScript (can be executed by Windows Script Host)
        ".jse", // JScript Encoded Script
        ".wsf", // Windows Script File
        ".wsh", // Windows Script Host Settings
        ".ps1", // PowerShell Script
        ".ps1xml", // PowerShell XML Document
        ".ps2", // PowerShell Script
        ".ps2xml", // PowerShell XML Document
        ".psc1", // PowerShell Console File
        ".psc2", // PowerShell Console File
        ".msh", // Monad Script
        ".msh1", // Monad Script
        ".msh2", // Monad Script
        ".mshxml", // Monad Script XML
        ".msh1xml", // Monad Script XML
        ".msh2xml", // Monad Script XML
        ".reg", // Registry File
        ".application", // ClickOnce Application
        ".gadget", // Windows Gadget
        ".msp", // Windows Installer Patch
        ".mst", // Windows Installer Transform
        ".pif", // Program Information File
        ".inf", // Setup Information File
        ".ins", // Internet Naming Service
        ".isp", // Internet Communication Settings
        ".cpl", // Control Panel Extension
        ".sys", // System File/Driver

        // Unix/Linux Executables
        ".sh", // Shell Script
        ".bash", // Bash Script
        ".ksh", // Korn Shell Script
        ".csh", // C Shell Script
        ".tcsh", // TC Shell Script
        ".zsh", // Z Shell Script
        ".fish", // Fish Shell Script
        ".run", // Linux Executable
        ".bin", // Binary Executable
        ".elf", // Executable and Linkable Format
        ".out", // Compiled Executable
        ".app", // macOS Application Bundle
        ".deb", // Debian Package
        ".rpm", // Red Hat Package Manager
        ".pkg", // Package File
        ".dmg", // macOS Disk Image

        // Cross-platform Script Files
        ".py", // Python Script
        ".pyc", // Compiled Python
        ".pyo", // Optimized Python
        ".pyw", // Python GUI Script
        ".rb", // Ruby Script
        ".pl", // Perl Script
        ".pm", // Perl Module
        ".php", // PHP Script
        ".phtml", // PHP HTML
        ".jsp", // Java Server Pages
        ".asp", // Active Server Pages
        ".aspx", // ASP.NET
        ".cer", // Certificate (can contain code)
        ".crt", // Certificate
        ".der", // Certificate

        // Java Executables
        ".jar", // Java Archive
        ".war", // Web Application Archive
        ".ear", // Enterprise Archive
        ".class", // Java Class File

        // Android
        ".apk", // Android Package
        ".dex", // Dalvik Executable

        // Archives that commonly contain malware
        ".rar", // RAR Archive (can auto-extract)
        ".7z", // 7-Zip Archive
        ".ace", // ACE Archive
        ".arj", // ARJ Archive
        ".cab", // Cabinet Archive
        ".gz", // Gzip Archive
        ".tar", // Tar Archive
        ".tgz", // Tar Gzip
        ".bz2", // Bzip2 Archive
        ".iso", // ISO Disk Image
        ".img", // Disk Image
        ".vhd", // Virtual Hard Disk
        ".vmdk", // Virtual Machine Disk

        // Other Dangerous Extensions
        ".hta", // HTML Application
        ".url", // Internet Shortcut
        ".lnk", // Windows Shortcut
        ".scf", // Windows Explorer Command
        ".action", // Automator Action
        ".workflow", // Automator Workflow
        ".command", // macOS Terminal Command
        ".caction", // Automator Action
        ".service", // Linux Service File
        ".desktop", // Linux Desktop Entry
        ".xbe", // Xbox Executable
        ".xlm", // Excel 4.0 Macro (can contain malicious code)
        ".docm", // Word Macro-Enabled Document
        ".xlsm", // Excel Macro-Enabled Workbook
        ".pptm", // PowerPoint Macro-Enabled Presentation
        ".dotm", // Word Macro-Enabled Template
        ".xltm", // Excel Macro-Enabled Template
        ".potm", // PowerPoint Macro-Enabled Template
        ".ppam", // PowerPoint Macro-Enabled Add-In
        ".ppsm", // PowerPoint Macro-Enabled Slide Show
        ".sldm" // PowerPoint Macro-Enabled Slide
    };

    /// <summary>
    ///     Validates if a file extension is safe to upload
    /// </summary>
    /// <param name="extension">The file extension (with or without leading dot)</param>
    /// <returns>True if the extension is safe, False if it's blocked</returns>
    public static bool IsExtensionSafe(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        // Ensure the extension starts with a dot
        if (!extension.StartsWith("."))
            extension = "." + extension;

        // Check if the extension is in the blocked list
        return !_blockedExtensions.Contains(extension);
    }

    /// <summary>
    ///     Gets the list of all blocked file extensions
    /// </summary>
    /// <returns>Read-only collection of blocked extensions</returns>
    public static IReadOnlyCollection<string> GetBlockedExtensions()
    {
        return _blockedExtensions.ToList().AsReadOnly();
    }

    /// <summary>
    ///     Checks if a file extension is specifically blocked
    /// </summary>
    /// <param name="extension">The file extension to check</param>
    /// <returns>True if the extension is blocked, False otherwise</returns>
    public static bool IsExtensionBlocked(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        // Ensure the extension starts with a dot
        if (!extension.StartsWith("."))
            extension = "." + extension;

        return _blockedExtensions.Contains(extension);
    }

    /// <summary>
    ///     Validates a full filename for dangerous extensions
    /// </summary>
    /// <param name="fileName">The filename to validate</param>
    /// <returns>True if the file is safe, False if it has a blocked extension</returns>
    public static bool IsFileNameSafe(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        var extension = Path.GetExtension(fileName);
        return IsExtensionSafe(extension);
    }
}
