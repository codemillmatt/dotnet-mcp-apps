# Package Health: an MCP App built with .NET

This repo goes with a blog post about building **MCP Apps** with .NET.

An MCP App is an MCP server that also sends an **interactive UI**. The host (here, the [GitHub Copilot app](https://github.com/features/copilot)) shows the UI right in the chat. The user can click around, and the UI can call tools on the server.

**Package Health** checks a .NET project and shows a dashboard with:

- the project's **target framework**, and whether it is still supported
- each NuGet package, and whether it is **outdated** or **vulnerable**
- an **Update** button for each outdated package

When you click **Update**, the dashboard calls the server, the server changes the `.csproj` file, and the dashboard redraws. The model does not make that change. You do.

## Why does this need a UI?

A text answer can tell you that five packages are outdated. A dashboard lets you see them all at once, check which ones are major version jumps, open the security advisory, and update them one at a time. You stay in control of each change.

## What you need

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later.
- The [GitHub Copilot app](https://github.com/features/copilot).

## Quick start

1. Clone this repo.

   ```bash
   git clone https://github.com/codemillmatt/dotnet-mcp-apps.git
   ```

2. Open the repo folder in the GitHub Copilot app. When the app asks, trust the repository.

   The repo's [`.mcp.json`](.mcp.json) tells Copilot to build and run the server from source:

   ```json
   {
     "mcpServers": {
       "package-health": {
         "type": "local",
         "command": "dotnet",
         "args": ["run", "--project", "src/PackageHealth.Mcp"],
         "tools": ["*"]
       }
     }
   }
   ```

   You don't need to start the server in a separate terminal.

3. In a new session, ask:

   > Check the health of the samples/LegacyShop project.

   The dashboard opens in the chat.

4. Click **Update** on a package. Then open `samples/LegacyShop/LegacyShop.csproj` and look at the new version.

> **Tip:** To reset the sample, run `git checkout samples/LegacyShop`.

## How it works

```mermaid
sequenceDiagram
    participant You
    participant Host as GitHub Copilot app
    participant UI as Dashboard (iframe)
    participant Server as PackageHealth.Mcp

    You->>Host: "Check the health of LegacyShop"
    Host->>Server: tools/call scan_project
    Server-->>Host: text summary + structuredContent
    Host->>Server: resources/read ui://package-health/dashboard.html
    Host->>UI: show the HTML, send the tool result
    You->>UI: click "Update"
    UI->>Host: tools/call update_package
    Host->>Server: tools/call update_package
    Server-->>UI: new scan result
    UI->>UI: redraw
```

1. The model calls `scan_project`. That tool says "show my results with `ui://package-health/dashboard.html`".
2. The host reads that HTML from the server and shows it in a sandboxed iframe.
3. The host sends the tool result to the dashboard. The dashboard draws the table.
4. When you click **Update**, the dashboard asks the host to call `update_package`. The model can't see this tool. Only the UI can call it.

## Explore the code

Each part has its own README:

| Part | What you learn |
|---|---|
| [`src/PackageHealth.Mcp`](src/PackageHealth.Mcp/README.md) | How the server registers the tools and embeds the dashboard |
| [`src/PackageHealth.Mcp/Tools`](src/PackageHealth.Mcp/Tools/README.md) | How a tool links to a UI, and how to make a tool that only the UI can call |
| [`src/PackageHealth.Mcp/Ui`](src/PackageHealth.Mcp/Ui/README.md) | How the HTML dashboard talks to the host, with no framework and no build step |
| [`src/PackageHealth.Mcp/Services`](src/PackageHealth.Mcp/Services/README.md) | How the server gets package and framework data from the `dotnet` CLI |
| [`samples/LegacyShop`](samples/LegacyShop/README.md) | A small app with old packages to try the dashboard on |

## Learn more

- [MCP Apps overview](https://modelcontextprotocol.io/extensions/apps/overview)
- [MCP Apps in the C# SDK](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/apps/apps.html)
- [MCP Apps specification](https://github.com/modelcontextprotocol/ext-apps/blob/main/specification/draft/apps.mdx)
- [MCP Apps in the GitHub Copilot app](https://github.blog/changelog/2026-12-16-mcp-apps-in-ghcp-app-public-preview/)
