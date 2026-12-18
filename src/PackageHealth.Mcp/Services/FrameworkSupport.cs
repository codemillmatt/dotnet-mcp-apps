using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using PackageHealth.Mcp.Models;

namespace PackageHealth.Mcp.Services;

// Answers "is this target framework still supported?" using the official .NET release feed.
public static partial class FrameworkSupport
{
    private const string ReleasesIndexUrl =
        "https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json";

    private static readonly HttpClient Http = new();
    private static JsonArray? releases;

    public static async Task<FrameworkStatus> CheckAsync(string targetFramework, CancellationToken cancellationToken = default)
    {
        // "net8.0" and "net8.0-windows" map to the "8.0" channel. "netcoreapp3.1" maps to "3.1".
        var match = ModernTfm().Match(targetFramework);
        if (!match.Success)
        {
            // .NET Framework (net48) and .NET Standard are not in the .NET release feed.
            return new FrameworkStatus(targetFramework, "not tracked", null, IsSupported: true, null);
        }

        var channel = match.Groups["version"].Value;
        var all = await GetReleasesAsync(cancellationToken);
        if (all is null)
        {
            return new FrameworkStatus(targetFramework, "unknown", null, IsSupported: true, null);
        }

        var release = all.FirstOrDefault(r => (string?)r?["channel-version"] == channel);
        var phase = (string?)release?["support-phase"] ?? "unknown";
        var endOfLife = (string?)release?["eol-date"];
        var isSupported = phase is "active" or "maintenance" or "preview" or "go-live";

        // Recommend the newest LTS release that is still in active support.
        var latestLts = all.FirstOrDefault(r =>
            (string?)r?["release-type"] == "lts" && (string?)r?["support-phase"] == "active");
        var recommended = latestLts is null ? null : $"net{latestLts["channel-version"]}";

        return new FrameworkStatus(
            targetFramework,
            phase,
            endOfLife,
            isSupported,
            isSupported ? null : recommended);
    }

    private static async Task<JsonArray?> GetReleasesAsync(CancellationToken cancellationToken)
    {
        if (releases is not null)
        {
            return releases;
        }

        try
        {
            var json = await Http.GetStringAsync(ReleasesIndexUrl, cancellationToken);
            releases = JsonNode.Parse(json)?["releases-index"]?.AsArray();
        }
        catch (HttpRequestException)
        {
            // No network? Show the framework without support details instead of failing the scan.
        }

        return releases;
    }

    [GeneratedRegex(@"^net(coreapp)?(?<version>\d+\.\d+)")]
    private static partial Regex ModernTfm();
}
