using System.Diagnostics;
using System.Text;

namespace ProstoERP.Framework.Pdf.Services;

public static class RestrictedPdfPreviewRenderer
{
    public static async Task<MemoryStream> RenderAsync(string html, bool landscape, CancellationToken cancellationToken = default)
    {
        var platform = OperatingSystem.IsWindows() ? "Windows" : OperatingSystem.IsMacOS() ? "Mac" : "Linux";
        var binary = OperatingSystem.IsWindows() ? "wkhtmltopdf.exe" : "wkhtmltopdf";
        var relative = Path.Combine("Rotativa", platform, binary);
        var candidates = new[] { Path.Combine(AppContext.BaseDirectory, relative), Path.Combine(Directory.GetCurrentDirectory(), relative),
            Path.Combine(Directory.GetCurrentDirectory(), "Framework", "ProstoERP.Framework.Pdf", relative) };
        var executable = candidates.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException(binary);
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false)
        };
        foreach (var argument in new[] { "--disable-javascript", "--disable-local-file-access", "--disable-plugins",
                     "--proxy", "http://127.0.0.1:9", "--load-error-handling", "abort", "--load-media-error-handling", "abort",
                     "--encoding", "utf-8", "--page-size", "A4", "--orientation", landscape ? "Landscape" : "Portrait", "-", "-" })
            start.ArgumentList.Add(argument);
        start.Environment.Remove("NO_PROXY"); start.Environment.Remove("no_proxy");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var process = Process.Start(start) ?? throw new InvalidOperationException(nameof(Process.Start));
        var pdf = new MemoryStream();
        try
        {
            var output = process.StandardOutput.BaseStream.CopyToAsync(pdf, timeout.Token);
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.StandardInput.WriteAsync(html.AsMemory(), timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            await output;
            var stderr = await errors;
            if (process.ExitCode != 0 || pdf.Length == 0) throw new InvalidOperationException(stderr);
            pdf.Position = 0;
            return pdf;
        }
        catch
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            pdf.Dispose();
            throw;
        }
    }
}
