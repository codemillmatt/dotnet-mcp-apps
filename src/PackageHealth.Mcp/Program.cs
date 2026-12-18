using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Extensions.Apps;
using PackageHealth.Mcp.Tools;
using PackageHealth.Mcp.Ui;

var builder = Host.CreateApplicationBuilder(args);

// Send all logs to stderr. Stdout is used for MCP protocol messages.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<PackageHealthTools>()      // scan_project and update_package
    .WithResources<DashboardResource>()   // ui://package-health/dashboard.html
    .WithMcpApps();                       // turns [McpAppUi] into _meta.ui on each tool

await builder.Build().RunAsync();
