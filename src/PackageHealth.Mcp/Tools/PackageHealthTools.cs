using System.ComponentModel;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Extensions.Apps;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using PackageHealth.Mcp.Models;
using PackageHealth.Mcp.Services;

namespace PackageHealth.Mcp.Tools;

[McpServerToolType]
public class PackageHealthTools
{
    public const string DashboardUri = "ui://package-health/dashboard.html";

    // Visible to the model AND linked to the dashboard.
    // When the host supports MCP Apps, it shows the dashboard and sends it this tool's result.
    [McpServerTool(Name = "scan_project", ReadOnly = true)]
    [Description("Checks the health of a .NET project: the target framework support status, outdated NuGet packages, and vulnerable NuGet packages. Shows an interactive dashboard.")]
    [McpAppUi(ResourceUri = DashboardUri)]
    public static async Task<CallToolResult> ScanProject(
        [Description("Full path to a .csproj file, or to a folder that contains one .csproj file.")] string projectPath,
        CancellationToken cancellationToken)
    {
        try
        {
            var health = await ProjectScanner.ScanAsync(projectPath, cancellationToken);
            return ToResult(health);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            return Error(ex.Message);
        }
    }

    // Visible ONLY to the dashboard (Visibility = App). The model can't call it.
    // The user clicks "Update" in the UI, and the UI calls this tool.
    [McpServerTool(Name = "update_package", Destructive = true)]
    [Description("Updates one NuGet package in a project to a new version, then scans the project again.")]
    [McpAppUi(ResourceUri = DashboardUri, Visibility = [McpUiToolVisibility.App])]
    public static async Task<CallToolResult> UpdatePackage(
        [Description("Full path to the .csproj file.")] string projectPath,
        [Description("The NuGet package ID, for example Newtonsoft.Json.")] string packageId,
        [Description("The version to update to, for example 13.0.4.")] string version,
        CancellationToken cancellationToken)
    {
        try
        {
            await ProjectScanner.UpdatePackageAsync(projectPath, packageId, version, cancellationToken);

            // Send back a fresh scan so the dashboard can redraw with one round trip.
            var health = await ProjectScanner.ScanAsync(projectPath, cancellationToken);
            return ToResult(health, $"Updated {packageId} to {version}.");
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            return Error(ex.Message);
        }
    }

    // Every result has two parts:
    //  - Content: a short text summary. The model reads it, and hosts without MCP Apps show it.
    //  - StructuredContent: the full data. The dashboard uses it to draw the UI.
    private static CallToolResult ToResult(ProjectHealth health, string? headline = null) => new()
    {
        Content = [new TextContentBlock { Text = Summarize(health, headline) }],
        StructuredContent = JsonSerializer.SerializeToElement(health, JsonSerializerOptions.Web),
    };

    private static CallToolResult Error(string message) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = message }],
    };

    private static string Summarize(ProjectHealth health, string? headline)
    {
        var text = new StringBuilder();
        if (headline is not null)
        {
            text.AppendLine(headline);
        }

        text.AppendLine($"Project: {health.ProjectName} ({health.ProjectPath})");

        foreach (var framework in health.Frameworks)
        {
            var support = framework.IsSupported
                ? $"supported ({framework.SupportPhase})"
                : $"OUT OF SUPPORT since {framework.EndOfLife}. Recommended: {framework.RecommendedFramework}";
            text.AppendLine($"Target framework {framework.TargetFramework}: {support}");
        }

        var outdated = health.Packages.Count(p => p.IsOutdated);
        var vulnerable = health.Packages.Count(p => p.IsVulnerable);
        text.AppendLine($"Packages: {health.Packages.Count} total, {outdated} outdated, {vulnerable} vulnerable.");

        foreach (var package in health.Packages.Where(p => p.IsOutdated || p.IsVulnerable))
        {
            var latest = package.IsOutdated ? $" -> {package.LatestVersion}" : "";
            var risk = package.IsVulnerable
                ? $" [{string.Join(", ", package.Vulnerabilities.Select(v => v.Severity))} vulnerability]"
                : "";
            text.AppendLine($"- {package.Id} {package.ResolvedVersion}{latest}{risk}");
        }

        return text.ToString().TrimEnd();
    }
}
