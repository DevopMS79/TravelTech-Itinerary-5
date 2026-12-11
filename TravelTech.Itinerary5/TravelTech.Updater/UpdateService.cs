using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TravelTech.Updater;

/// <summary>
/// Contents of update.json hosted on the web server, e.g.
/// {
///   "version": "1.9.1",
///   "downloadUrl": "https://travelportkuwait.com/tt5/TT5-Setup-1.9.1.exe",
///   "sha256": "optional hex hash of the installer",
///   "releaseNotes": "optional text"
/// }
/// </summary>
public sealed class UpdateManifest
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("downloadUrl")]
    public string DownloadUrl { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string? Sha256 { get; set; }

    [JsonPropertyName("releaseNotes")]
    public string? ReleaseNotes { get; set; }
}

public enum UpdateStatus
{
    UpToDate,
    UpdateAvailable,
    Failed
}

public sealed class UpdateCheckResult
{
    public UpdateStatus Status { get; init; }
    public Version CurrentVersion { get; init; } = new(0, 0, 0);
    public Version? LatestVersion { get; init; }
    public UpdateManifest? Manifest { get; init; }
    public string? Error { get; init; }
}

public static class UpdateService
{
    /// <summary>Location of the version file on the web server.</summary>
    public static string ManifestUrl { get; set; } =
        "https://travelportkuwait.com/tt5/update.json";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.CacheControl =
            new CacheControlHeaderValue { NoCache = true, NoStore = true };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("TravelTechItinerary5-Updater/1.0");
        return client;
    }

    public static async Task<UpdateCheckResult> CheckForUpdateAsync(
        Version currentVersion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));

            var json = await Http.GetStringAsync(ManifestUrl, timeout.Token);

            var manifest = JsonSerializer.Deserialize<UpdateManifest>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (manifest == null || !TryParseVersion(manifest.Version, out var latest))
            {
                return Failed(currentVersion, "The update information on the server is not valid.");
            }

            if (latest > Normalize(currentVersion))
            {
                return new UpdateCheckResult
                {
                    Status = UpdateStatus.UpdateAvailable,
                    CurrentVersion = Normalize(currentVersion),
                    LatestVersion = latest,
                    Manifest = manifest
                };
            }

            return new UpdateCheckResult
            {
                Status = UpdateStatus.UpToDate,
                CurrentVersion = Normalize(currentVersion),
                LatestVersion = latest,
                Manifest = manifest
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failed(currentVersion, "The update server did not respond in time.");
        }
        catch (Exception ex)
        {
            return Failed(currentVersion, ex.Message);
        }
    }

    /// <summary>
    /// Downloads the installer to %TEMP%\TravelTech\Update and returns its path.
    /// Verifies the SHA-256 hash when the manifest provides one.
    /// </summary>
    public static async Task<string> DownloadInstallerAsync(
        UpdateManifest manifest,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(manifest.DownloadUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("The download address on the server is not a secure (https) link.");
        }

        var fileName = Path.GetFileName(uri.LocalPath);

        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = "TT5-Setup-" + manifest.Version + ".exe";
        }

        var folder = Path.Combine(Path.GetTempPath(), "TravelTech", "Update");
        Directory.CreateDirectory(folder);

        var target = Path.Combine(folder, fileName);

        using (var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
        {
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var destination = new FileStream(
                target, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

            var buffer = new byte[81920];
            long done = 0;
            int read;

            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                done += read;

                if (total.HasValue && total.Value > 0)
                {
                    progress?.Report(done * 100.0 / total.Value);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(manifest.Sha256))
        {
            string actual;

            await using (var stream = File.OpenRead(target))
            {
                actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
            }

            if (!actual.Equals(manifest.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(target); } catch { }

                throw new InvalidOperationException(
                    "The downloaded file failed its integrity check and was discarded.");
            }
        }

        return target;
    }

    private static UpdateCheckResult Failed(Version current, string error) => new()
    {
        Status = UpdateStatus.Failed,
        CurrentVersion = Normalize(current),
        Error = error
    };

    // "v1.9.0-alpha" -> 1.9.0
    private static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0, 0);

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        text = text.Trim().TrimStart('v', 'V');

        var dash = text.IndexOf('-');

        if (dash >= 0)
        {
            text = text.Substring(0, dash);
        }

        if (!Version.TryParse(text, out var parsed))
        {
            return false;
        }

        version = Normalize(parsed);
        return true;
    }

    private static Version Normalize(Version v) =>
        new(Math.Max(v.Major, 0), Math.Max(v.Minor, 0), Math.Max(v.Build, 0));
}