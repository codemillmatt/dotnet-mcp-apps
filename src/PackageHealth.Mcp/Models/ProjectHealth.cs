namespace PackageHealth.Mcp.Models;

// The data the dashboard draws. The tools send this to the UI as structuredContent.
public record ProjectHealth(
    string ProjectPath,
    string ProjectName,
    IReadOnlyList<FrameworkStatus> Frameworks,
    IReadOnlyList<PackageStatus> Packages);

public record FrameworkStatus(
    string TargetFramework,
    string SupportPhase,
    string? EndOfLife,
    bool IsSupported,
    string? RecommendedFramework);

public record PackageStatus(
    string Id,
    string RequestedVersion,
    string ResolvedVersion,
    string? LatestVersion,
    IReadOnlyList<Vulnerability> Vulnerabilities)
{
    public bool IsOutdated => LatestVersion is not null && LatestVersion != ResolvedVersion;
    public bool IsVulnerable => Vulnerabilities.Count > 0;
}

public record Vulnerability(string Severity, string AdvisoryUrl);
