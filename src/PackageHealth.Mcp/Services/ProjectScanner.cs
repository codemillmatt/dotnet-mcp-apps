using System.Text.Json.Nodes;
using PackageHealth.Mcp.Models;

namespace PackageHealth.Mcp.Services;

// Builds a ProjectHealth report with `dotnet package list` and updates packages with `dotnet package add`.
public static class ProjectScanner
{
    public static async Task<ProjectHealth> ScanAsync(string path, CancellationToken cancellationToken = default)
    {
        var project = ResolveProjectFile(path);

        // The CLI can't combine --outdated and --vulnerable, so we ask three questions
        // one at a time. The first call also restores the project if needed.
        var all = await ListPackagesAsync(project, null, cancellationToken);
        var outdated = await ListPackagesAsync(project, "--outdated", cancellationToken);
        var vulnerable = await ListPackagesAsync(project, "--vulnerable", cancellationToken);

        var frameworks = new List<FrameworkStatus>();
        foreach (var framework in all.Keys)
        {
            frameworks.Add(await FrameworkSupport.CheckAsync(framework, cancellationToken));
        }

        // Merge the three answers into one row per package.
        var packages = all.Values
            .SelectMany(list => list.OfType<JsonNode>())
            .DistinctBy(p => p["id"]!.GetValue<string>())
            .Select(p =>
            {
                var id = p["id"]!.GetValue<string>();
                var latest = FindPackage(outdated, id)?["latestVersion"]?.GetValue<string>();
                var vulnerabilities = FindPackage(vulnerable, id)?["vulnerabilities"]?.AsArray()
                    .Select(v => new Vulnerability(
                        v!["severity"]!.GetValue<string>(),
                        v["advisoryurl"]!.GetValue<string>()))
                    .ToList() ?? [];

                return new PackageStatus(
                    id,
                    p["requestedVersion"]?.GetValue<string>() ?? "",
                    p["resolvedVersion"]?.GetValue<string>() ?? "",
                    latest,
                    vulnerabilities);
            })
            .OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ProjectHealth(project, Path.GetFileNameWithoutExtension(project), frameworks, packages);
    }

    public static async Task UpdatePackageAsync(string path, string packageId, string version, CancellationToken cancellationToken = default)
    {
        var project = ResolveProjectFile(path);

        var result = await DotnetCli.RunAsync(
            ["package", "add", packageId, "--version", version, "--project", project],
            cancellationToken);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not update {packageId} to {version}.{Environment.NewLine}{result.Output}{result.Error}".Trim());
        }
    }

    // Accept a .csproj file or a folder that contains exactly one .csproj file.
    public static string ResolveProjectFile(string path)
    {
        var fullPath = Path.GetFullPath(path);

        if (File.Exists(fullPath) && fullPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return fullPath;
        }

        if (Directory.Exists(fullPath))
        {
            var projects = Directory.GetFiles(fullPath, "*.csproj");
            return projects.Length switch
            {
                1 => projects[0],
                0 => throw new FileNotFoundException($"No .csproj file found in '{fullPath}'."),
                _ => throw new InvalidOperationException(
                    $"'{fullPath}' has more than one .csproj file. Pass the path to one of them."),
            };
        }

        throw new FileNotFoundException($"'{fullPath}' is not a .csproj file or a folder.");
    }

    // Returns the top-level packages for each target framework, keyed by framework.
    private static async Task<Dictionary<string, JsonArray>> ListPackagesAsync(
        string project, string? filter, CancellationToken cancellationToken)
    {
        List<string> arguments = ["package", "list", "--project", project, "--format", "json"];
        if (filter is not null)
        {
            arguments.Add(filter);
        }

        var result = await DotnetCli.RunAsync(arguments, cancellationToken);

        JsonNode? json;
        try
        {
            json = JsonNode.Parse(result.Output);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new InvalidOperationException(
                $"'dotnet package list' failed.{Environment.NewLine}{result.Output}{result.Error}".Trim());
        }

        var frameworks = json?["projects"]?[0]?["frameworks"]?.AsArray() ?? [];

        return frameworks.ToDictionary(
            f => f!["framework"]!.GetValue<string>(),
            f => f!["topLevelPackages"]?.AsArray() ?? []);
    }

    private static JsonNode? FindPackage(Dictionary<string, JsonArray> packagesByFramework, string id) =>
        packagesByFramework.Values
            .SelectMany(list => list.OfType<JsonNode>())
            .FirstOrDefault(p => p["id"]!.GetValue<string>() == id);
}
