using System.ComponentModel;
using ModelContextProtocol.Server;

namespace PackageHealth.Mcp.Ui;

[McpServerResourceType]
public class DashboardResource
{
    [McpServerResource(
        UriTemplate = Tools.PackageHealthTools.DashboardUri,
        Name = "package_health_dashboard",
        MimeType = "text/html;profile=mcp-app")]
    [Description("Interactive dashboard that shows the health of a .NET project.")]
    public static string GetDashboard()
    {
        using var stream = typeof(DashboardResource).Assembly
            .GetManifestResourceStream("PackageHealth.Mcp.Ui.dashboard.html")
            ?? throw new InvalidOperationException("dashboard.html is not embedded in the assembly.");

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
