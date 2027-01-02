using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ProstoERP.Framework.Docs.PanDoc;

public class PanDocManager
{
    private readonly string _pandocPath;

    public PanDocManager()
    {
        // Determine the platform and set the Pandoc executable path
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            _pandocPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PanDoc", "Windows", "pandoc.exe");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            _pandocPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PanDoc", "Linux", "sbin", "pandoc");
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            _pandocPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PanDoc", "Mac", "sbin", "pandoc");
        else
            throw new PlatformNotSupportedException("Unsupported platform");

        if (!File.Exists(_pandocPath)) throw new FileNotFoundException("Pandoc executable not found", _pandocPath);
    }

    public async Task<MemoryStream> ConvertToFileAsync(Stream inputStream, string fromFormat, string toFormat)
    {
        if (inputStream == null)
            throw new ArgumentNullException(nameof(inputStream));

        var outputStream = new MemoryStream();

        await RunPandocAsync(inputStream, outputStream, fromFormat, toFormat);
        outputStream.Position = 0;
        return outputStream;
    }

    public async Task<string> ConvertAsync(Stream inputStream, string fromFormat, string toFormat)
    {
        if (inputStream == null)
            throw new ArgumentNullException(nameof(inputStream));

        using (var outputStream = new MemoryStream())
        {
            await RunPandocAsync(inputStream, outputStream, fromFormat, toFormat);
            outputStream.Position = 0;
            using (var reader = new StreamReader(outputStream))
            {
                return await reader.ReadToEndAsync();
            }
        }
    }

    private async Task RunPandocAsync(Stream inputStream, Stream outputStream, string fromFormat, string toFormat)
    {
        // Create a temporary output file for Pandoc to write the .docx content
        var tempOutputFile = Path.GetTempFileName();

        var startInfo = new ProcessStartInfo
        {
            FileName = _pandocPath,
            Arguments = $"-f {fromFormat} -t {toFormat} -o \"{tempOutputFile}\"",
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (var process = new Process { StartInfo = startInfo })
        {
            process.Start();

            // Write to Pandoc's standard input
            inputStream.Position = 0;
            await inputStream.CopyToAsync(process.StandardInput.BaseStream);
            process.StandardInput.Close();

            // Wait for the process to complete
            var error = await process.StandardError.ReadToEndAsync();
            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new Exception($"Pandoc conversion failed with exit code {process.ExitCode}: {error}");

            // Read the output file into the provided outputStream
            using (var fileStream = new FileStream(tempOutputFile, FileMode.Open, FileAccess.Read))
            {
                await fileStream.CopyToAsync(outputStream);
            }
        }

        // Clean up the temporary output file
        if (File.Exists(tempOutputFile)) File.Delete(tempOutputFile);
    }
}
