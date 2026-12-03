using System.Diagnostics;
using System.Text;

namespace DawatiHub.Documents;

public interface IPdfExporter
{
    Task<string> ExportAsync(string html, string outputPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// PDF export through headless Microsoft Edge. The browser lays out the same HTML
/// used for preview, keeps Arabic as real Unicode text (selectable and searchable)
/// and writes a true vector PDF.
/// </summary>
public sealed class EdgePdfExporter : IPdfExporter
{
    private static readonly string[] CandidatePaths =
    {
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft", "Edge", "Application", "msedge.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Edge", "Application", "msedge.exe")
    };

    private readonly string _edgePath;

    public EdgePdfExporter(string? edgePath = null)
    {
        _edgePath = edgePath
                    ?? Environment.GetEnvironmentVariable("DAWATI_EDGE_PATH")
                    ?? CandidatePaths.FirstOrDefault(File.Exists)
                    ?? throw new FileNotFoundException("Microsoft Edge was not found. Set DAWATI_EDGE_PATH.");
    }

    public string EdgePath => _edgePath;

    public async Task<string> ExportAsync(string html, string outputPath, CancellationToken cancellationToken = default)
    {
        var fullOutput = Path.GetFullPath(outputPath);
        var directory = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var work = Path.Combine(Path.GetTempPath(), "dawati-pdf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        var htmlPath = Path.Combine(work, "document.html");
        var profile = Path.Combine(work, "profile");
        Directory.CreateDirectory(profile);

        try
        {
            await File.WriteAllTextAsync(htmlPath, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
            if (File.Exists(fullOutput))
            {
                File.Delete(fullOutput);
            }

            var arguments = new List<string>
            {
                "--headless=new",
                "--disable-gpu",
                "--no-sandbox",
                "--no-pdf-header-footer",
                "--disable-extensions",
                "--run-all-compositor-stages-before-draw",
                "--virtual-time-budget=3000",
                "--user-data-dir=" + profile,
                "--print-to-pdf=" + fullOutput,
                new Uri(htmlPath).AbsoluteUri
            };

            var startInfo = new ProcessStartInfo
            {
                FileName = _edgePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo)
                                ?? throw new InvalidOperationException("Could not start Microsoft Edge.");

            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(90));

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // ignored
                }

                throw new TimeoutException("Microsoft Edge did not finish writing the PDF within 90 seconds.");
            }

            _ = await stderr;
            _ = await stdout;

            if (!File.Exists(fullOutput))
            {
                throw new InvalidOperationException($"Edge exited with code {process.ExitCode} without writing a PDF.");
            }

            await using var stream = File.OpenRead(fullOutput);
            var header = new byte[5];
            var read = await stream.ReadAsync(header, cancellationToken);
            if (read < 5 || Encoding.ASCII.GetString(header, 0, 4) != "%PDF")
            {
                throw new InvalidOperationException("The generated file is not a PDF.");
            }

            return fullOutput;
        }
        finally
        {
            try
            {
                Directory.Delete(work, recursive: true);
            }
            catch
            {
                // ignored
            }
        }
    }
}
