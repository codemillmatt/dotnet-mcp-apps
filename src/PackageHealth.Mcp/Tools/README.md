# Tools: link a tool to a UI

[`PackageHealthTools.cs`](PackageHealthTools.cs) has two tools:

| Tool | Who can call it | What it does |
|---|---|---|
| `scan_project` | The model and the UI | Scans a project. The host shows the dashboard. |
| `update_package` | Only the UI | Updates one package, then scans again. |

## 1. Link a tool to the dashboard

Add `[McpAppUi]` to the tool and give it the URI of the UI resource:

```csharp
[McpServerTool(Name = "scan_project", ReadOnly = true)]
[Description("Checks the health of a .NET project ... Shows an interactive dashboard.")]
[McpAppUi(ResourceUri = DashboardUri)]
public static async Task<CallToolResult> ScanProject(string projectPath, CancellationToken cancellationToken)
```

`WithMcpApps()` in `Program.cs` turns the attribute into tool metadata. The host sees this in `tools/list`:

```json
{
  "name": "scan_project",
  "_meta": { "ui": { "resourceUri": "ui://package-health/dashboard.html" } }
}
```

When the model calls `scan_project`, the host:

1. reads `ui://package-health/dashboard.html` from the server
2. shows it in a sandboxed iframe
3. sends the tool result to the dashboard

## 2. Make a tool that only the UI can call

Set `Visibility` to `App`:

```csharp
[McpServerTool(Name = "update_package", Destructive = true)]
[McpAppUi(ResourceUri = DashboardUri, Visibility = [McpUiToolVisibility.App])]
public static async Task<CallToolResult> UpdatePackage(string projectPath, string packageId, string version, CancellationToken cancellationToken)
```

The metadata now has `"visibility": ["app"]`. The host does not give this tool to the model. Only the dashboard can call it.

This is a good fit for actions a person should approve. The model can find problems. A person clicks **Update** to fix them.

| `Visibility` | Who can call the tool |
|---|---|
| not set (default) | The model and the UI |
| `[McpUiToolVisibility.Model]` | Only the model |
| `[McpUiToolVisibility.App]` | Only the UI |

> **Note:** `update_package` returns a new scan. The dashboard redraws from that result, so one click needs only one round trip.

## 3. Return text for the model and data for the UI

Each tool returns a `CallToolResult` with two parts:

```csharp
private static CallToolResult ToResult(ProjectHealth health, string? headline = null) => new()
{
    Content = [new TextContentBlock { Text = Summarize(health, headline) }],
    StructuredContent = JsonSerializer.SerializeToElement(health, JsonSerializerOptions.Web),
};
```

- **`Content`** is a short text summary. The model reads it. Hosts that don't support MCP Apps show it instead of the dashboard, so the tool still works everywhere.
- **`StructuredContent`** is the full data as JSON. The dashboard uses it to draw the table.

For example, the model gets this text:

```text
Project: LegacyShop (/path/to/LegacyShop.csproj)
Target framework net8.0: OUT OF SUPPORT since 2026-11-10. Recommended: net10.0
Packages: 5 total, 5 outdated, 1 vulnerable.
- Newtonsoft.Json 12.0.1 -> 13.0.4 [High vulnerability]
...
```

## 4. Return errors as results

If the path is wrong or `dotnet` fails, the tool returns `IsError = true` and a clear message. It does not throw. The model can read the message and try again, and the dashboard can show it.

## Next

- [Ui](../Ui/README.md): how the dashboard gets these results and calls `update_package`
