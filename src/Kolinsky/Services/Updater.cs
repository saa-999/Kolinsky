using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Kolinsky.Core;

namespace Kolinsky.Services;

public enum UpdateCheckResult { UpToDate, Available, Failed }

/// <summary>
/// Looks for a newer release on GitHub, downloads it, checks its SHA-256 and swaps the
/// app's files after the app closes.
/// </summary>
public sealed class Updater : IDisposable
{
    private readonly HttpClient _http;

    public Updater()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Kolinsky", CurrentVersion.ToString(3)));
    }

    public static Version CurrentVersion { get; } =
        UpdateInfo.Normalize(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0));

    public static string AppFolder => AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    public UpdateInfo? Latest { get; private set; }

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, UpdateInfo.LatestReleaseApi);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var response = await _http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return UpdateCheckResult.Failed; // private repo or no release
            if (!response.IsSuccessStatusCode) return UpdateCheckResult.Failed;

            var info = UpdateInfo.Parse(await response.Content.ReadAsStringAsync(ct));
            if (info == null) return UpdateCheckResult.Failed;
            Latest = info;
            return info.IsNewerThan(CurrentVersion) ? UpdateCheckResult.Available : UpdateCheckResult.UpToDate;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            return UpdateCheckResult.Failed;
        }
    }

    /// <summary>True when the app can replace its own files (not true under Program Files without admin rights).</summary>
    public static bool CanWriteAppFolder()
    {
        try
        {
            var probe = Path.Combine(AppFolder, ".update-probe");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Downloads and unpacks the update, then starts a small script that waits for this
    /// process to exit, copies the new files over the old ones and starts the app again.
    /// The caller must close the app right after this returns.
    /// </summary>
    public async Task PrepareInstallAsync(UpdateInfo info, IProgress<int> progress, CancellationToken ct)
    {
        if (info.Sha256 == null)
            throw new InvalidOperationException("The release has no SHA-256 checksum, so it cannot be installed automatically.");
        if (!UpdateInfo.IsGitHubUrl(info.ZipUrl))
            throw new InvalidOperationException("The download is not on GitHub.");

        var work = Path.Combine(Path.GetTempPath(), "Kolinsky-update", info.Tag);
        if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
        Directory.CreateDirectory(work);
        var zipPath = Path.Combine(work, info.ZipName);

        // download
        using (var response = await _http.GetAsync(info.ZipUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength;
            await using var source = await response.Content.ReadAsStreamAsync(ct);
            await using var target = File.Create(zipPath);
            var buffer = new byte[81920];
            long done = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, ct)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, read), ct);
                done += read;
                if (total > 0) progress.Report((int)(done * 100 / total.Value));
            }
        }

        // checksum
        string actual;
        await using (var file = File.OpenRead(zipPath))
            actual = Convert.ToHexString(await SHA256.HashDataAsync(file, ct)).ToLowerInvariant();
        if (actual != info.Sha256)
            throw new InvalidDataException("The downloaded file does not match its checksum.");

        // unpack (ExtractToDirectory refuses paths that leave the folder)
        var unpacked = Path.Combine(work, "files");
        ZipFile.ExtractToDirectory(zipPath, unpacked);
        var exe = Directory.EnumerateFiles(unpacked, "Kolinsky.exe", SearchOption.AllDirectories).FirstOrDefault()
                  ?? throw new InvalidDataException("The update does not contain Kolinsky.exe.");
        var newFiles = Path.GetDirectoryName(exe)!;

        // swap script, kept outside the work folder so it can delete the folder
        var script = Path.Combine(Path.GetTempPath(), $"Kolinsky-update-{info.Tag}.cmd");
        var pid = Environment.ProcessId;
        var folderForPowerShell = AppFolder.TrimEnd('\\').Replace("'", "''");
        var lines = new[]
        {
            "@echo off",
            "chcp 65001 >nul",
            ":wait",
            $"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul && (timeout /t 1 /nobreak >nul & goto wait)",
            // An MCP client may still run Kolinsky.Mcp.exe from this folder, which locks the file.
            "powershell -NoProfile -NonInteractive -Command \"Get-Process Kolinsky.Mcp -ErrorAction SilentlyContinue | " +
                $"Where-Object {{ $_.Path -like '{folderForPowerShell}\\*' }} | Stop-Process -Force\" >nul 2>nul",
            $"robocopy \"{newFiles}\" \"{AppFolder}\" /E /R:10 /W:1 /NFL /NDL /NJH /NJS /NP >nul",
            // robocopy returns 8 or more when some files could not be copied. The app shows this note on its next start.
            $"if errorlevel 8 echo robocopy exit code %errorlevel% > \"{AppPaths.UpdateErrorFile}\"",
            $"start \"\" \"{Path.Combine(AppFolder, "Kolinsky.exe")}\"",
            $"rd /s /q \"{work}\"",
            "(goto) 2>nul & del \"%~f0\"",
        };
        await File.WriteAllTextAsync(script, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false), ct);

        Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{script}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        });
    }

    public static void OpenPage(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    public void Dispose() => _http.Dispose();
}
