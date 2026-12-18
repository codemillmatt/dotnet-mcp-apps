# PackageHealth.Mcp: the server

PackageHealth.Mcp is an MCP server with an **MCP App** dashboard. It checks a .NET project for:

- a target framework that is out of support
- outdated NuGet packages
- vulnerable NuGet packages

It is a normal .NET console app. It uses the [MCP C# SDK](https://csharp.sdk.modelcontextprotocol.io/) and the stdio transport.

## Run it

You need the .NET 10 SDK or later. The GitHub Copilot app reads [`.mcp.json`](../../.mcp.json) and runs this command from the repo root:

```bash
dotnet run --project src/PackageHealth.Mcp
```

If you run the command yourself, the server waits for MCP messages on stdin. To see the dashboard in Copilot, follow the [quick start](../../README.md#quick-start) instead.

## How the project is set up

```
PackageHealth.Mcp/
├── Program.cs                 ← starts the server
├── PackageHealth.Mcp.csproj   ← references the MCP SDK and embeds the UI
├── Tools/                     ← the MCP tools (see Tools/README.md)
├── Ui/                        ← the MCP App dashboard (see Ui/README.md)
├── Services/                  ← talks to the dotnet CLI (see Services/README.md)
└── Models/                    ← the data the tools return
```

The project started from the MCP server template:

```bash
dotnet new mcpserver -n PackageHealth.Mcp -f net10.0 --self-contained false
dotnet add package ModelContextProtocol.Extensions.Apps
```

### 1. Add the MCP Apps package

MCP Apps support is in its own package, `ModelContextProtocol.Extensions.Apps`. It is experimental, so the project turns off the `MCPEXP003` warning:

```xml
<NoWarn>$(NoWarn);MCPEXP003</NoWarn>
```

### 2. Register tools, the UI resource, and MCP Apps

[`Program.cs`](Program.cs) is short:

```csharp
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<PackageHealthTools>()      // scan_project and update_package
    .WithResources<DashboardResource>()   // ui://package-health/dashboard.html
    .WithMcpApps();                       // turns [McpAppUi] into _meta.ui on each tool
```

- `WithTools` adds the tools the model and the UI can call.
- `WithResources` adds the HTML dashboard as an MCP resource.
- `WithMcpApps` does two things:
  - It tells the host that this server supports MCP Apps (the `io.modelcontextprotocol/ui` extension).
  - It reads each `[McpAppUi]` attribute and adds the UI link to the tool's metadata.

> **Note:** Send logs to stderr, not stdout. Stdout carries the MCP messages. The template already does this.

### 3. Embed the HTML in the DLL

The dashboard is one HTML file. The `.csproj` embeds it in the assembly:

```xml
<EmbeddedResource Include="Ui\dashboard.html" LogicalName="PackageHealth.Mcp.Ui.dashboard.html" />
```

When Copilot requests the dashboard, [`DashboardResource.cs`](Ui/DashboardResource.cs) reads the HTML from the assembly. If you edit the HTML or C# code, restart the MCP server so `dotnet run` rebuilds it.

## Next

- [Tools](Tools/README.md): how a tool shows a UI
- [Ui](Ui/README.md): how the dashboard works
