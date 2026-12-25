using System.Security.Cryptography;
using System.Text.Json;

namespace BrightPAS.Setup.Install;

/// <summary>Fetches files from the internet. Replaceable so the steps can be tested without a network.</summary>
public interface IDownloader
{
    Task<string> GetStringAsync(string url, CancellationToken ct);
    Task DownloadFileAsync(string url, string path, CancellationToken ct);
}

/// <summary>Real downloader (uses the server's proxy settings; TLS 1.2+ only, as the TLS step allows).</summary>
public sealed class HttpDownloader : IDownloader, IDisposable
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(30) };

    public HttpDownloader(string version)
    {
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"BrightPAS-Setup/{version}");
    }

    public Task<string> GetStringAsync(string url, CancellationToken ct) => _http.GetStringAsync(url, ct);

    public async Task DownloadFileAsync(string url, string path, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var temp = path + ".part";
        await using (var source = await response.Content.ReadAsStreamAsync(ct))
        await using (var target = File.Create(temp))
            await source.CopyToAsync(target, ct);
        File.Move(temp, path, overwrite: true);
    }

    public void Dispose() => _http.Dispose();
}

/// <summary>Where Setup gets missing software from, and how each download is checked before it runs (0.38).</summary>
public static class Dependencies
{
    /// <summary>Microsoft's official .NET 10 release list (gives the latest Hosting Bundle link and its SHA-512).</summary>
    public const string DotNetReleasesUrl = "https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json";

    /// <summary>Microsoft's SQL Server Express download (the link on microsoft.com/sql-server/sql-server-downloads).</summary>
    public const string SqlExpressUrl = "https://go.microsoft.com/fwlink/p/?linkid=2216019";

    /// <summary>Microsoft's permanent link to the latest Visual C++ Redistributable (x64).</summary>
    public const string VcRedistUrl = "https://aka.ms/vs/17/release/vc_redist.x64.exe";

    /// <summary>Returned by Dependencies.ParseHostingBundle.</summary>
    public sealed record HostingBundleInfo(string Version, string Url, string Sha512);

    /// <summary>Reads the newest Hosting Bundle from releases.json (newest release is listed first).</summary>
    public static HostingBundleInfo? ParseHostingBundle(string releasesJson)
    {
        using var doc = JsonDocument.Parse(releasesJson);
        if (!doc.RootElement.TryGetProperty("releases", out var releases)) return null;
        foreach (var release in releases.EnumerateArray())
        {
            if (!release.TryGetProperty("aspnetcore-runtime", out var asp) || !asp.TryGetProperty("files", out var files)) continue;
            var version = asp.TryGetProperty("version", out var v) ? v.GetString() : null;
            if (version is null || version.Contains('-', StringComparison.Ordinal)) continue; // previews and release candidates are never installed
            foreach (var f in files.EnumerateArray())
            {
                var name = f.TryGetProperty("name", out var n) ? n.GetString() : null;
                var url = f.TryGetProperty("url", out var u) ? u.GetString() : null;
                var hash = f.TryGetProperty("hash", out var h) ? h.GetString() : null;
                if (string.Equals(name, "dotnet-hosting-win.exe", StringComparison.OrdinalIgnoreCase) && url is not null && hash is not null
                    && url.StartsWith("https://", StringComparison.Ordinal))
                    return new HostingBundleInfo(version, url, hash);
            }
        }
        return null;
    }

    public static string DownloadFolder() => Path.Combine(Path.GetTempPath(), "BrightPASSetup", "Downloads");

    public static string Sha512Of(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA512.HashData(stream));
    }

    /// <summary>
    /// Downloads a file, checks its SHA-512 (when Microsoft publishes one) and that it is signed by Microsoft,
    /// and returns its path. Any problem returns an error and the file is deleted – nothing unchecked is ever run.
    /// </summary>
    public static async Task<(string? Path, string? Error)> FetchAsync(InstallContext c, string what, string url, string fileName, string? sha512, CancellationToken ct)
    {
        if (c.Downloader is null) return (null, "downloads are turned off (--offline)");
        var dir = DownloadFolder();
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, fileName);
        c.Log.Info($"  Downloading {what} from Microsoft. This can take several minutes…");
        c.Log.Debug($"Download: {url} -> {path}");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        try { await c.Downloader.DownloadFileAsync(url, path, ct); }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException or UnauthorizedAccessException)
        {
            c.Log.Error($"Download of {what} failed: {ex.Message}", ex);
            return (null, $"the download failed ({ex.Message}). Check this server can reach the internet (and any proxy), or copy the installer next to Setup.exe");
        }
        var size = new FileInfo(path).Length;
        c.Log.Detail($"Downloaded {what}: {size / 1024.0 / 1024.0:0.#} MB in {watch.Elapsed.TotalSeconds:0}s.");
        if (sha512 is not null)
        {
            var actual = Sha512Of(path);
            if (!string.Equals(actual, sha512, StringComparison.OrdinalIgnoreCase))
            {
                TryDelete(path);
                c.Log.Error($"{what}: SHA-512 mismatch. Expected {sha512}, got {actual}.");
                return (null, "the downloaded file did not match Microsoft's published checksum and was deleted");
            }
            c.Log.Detail($"{what}: checksum matches Microsoft's published SHA-512.");
        }
        var sig = await c.Processes.RunPowerShellAsync(PowerShellScripts.VerifyMicrosoftSignature(path), ct);
        c.Log.Block("Signature check", sig.Output);
        if (sig.ExitCode != 0)
        {
            TryDelete(path);
            return (null, "the downloaded file is not validly signed by Microsoft and was deleted");
        }
        return (path, null);
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
