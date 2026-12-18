# Ui: the MCP App dashboard

The dashboard is **one HTML file**: [`dashboard.html`](dashboard.html). It has inline CSS and plain JavaScript. There is no framework, no npm, and no build step.

[`DashboardResource.cs`](DashboardResource.cs) serves that file as an MCP resource.

## 1. Serve the HTML as a UI resource

A UI resource is a normal MCP resource with two rules:

- The URI starts with `ui://`.
- The MIME type is `text/html;profile=mcp-app`.

```csharp
[McpServerResource(
    UriTemplate = "ui://package-health/dashboard.html",
    Name = "package_health_dashboard",
    MimeType = "text/html;profile=mcp-app")]
public static string GetDashboard() { /* read the embedded dashboard.html */ }
```

The tools point to this URI with `[McpAppUi(ResourceUri = ...)]`. See [Tools](../Tools/README.md).

> **Why one file?** The host runs the UI in a sandboxed iframe with a strict Content Security Policy. By default, it blocks scripts, styles, and network calls to other sites. Inline `<style>` and `<script>` tags are allowed, so one self-contained file just works.

## 2. Talk to the host

The dashboard and the host send each other **JSON-RPC 2.0** messages with `window.postMessage`. That's all an MCP App needs. The `host` object in section 3 of `dashboard.html` is about 40 lines:

| Function | What it does |
|---|---|
| `host.request(method, params)` | Sends a request and returns a promise for the response |
| `host.notify(method, params)` | Sends a one-way notification |
| `host.on(method, handler)` | Runs a handler when the host sends a notification |
| `host.callTool(name, args)` | Shortcut for `host.request("tools/call", ...)` |

> **Tip:** The official [`@modelcontextprotocol/ext-apps`](https://github.com/modelcontextprotocol/ext-apps) package gives you an `App` class that does the same thing. This sample writes the messages by hand so you can see the protocol.

## 3. Start up: the handshake

When the iframe loads, the dashboard does three things (section 5 of `dashboard.html`):

```js
const init = await host.request("ui/initialize", {
  protocolVersion: "2026-01-26",
  appInfo: { name: "Package health dashboard", version: "0.1.0" },
  appCapabilities: {},
});
applyHostContext(init?.hostContext);
host.notify("ui/notifications/initialized");
```

1. It sends `ui/initialize`. The host answers with its **host context**: the theme, style variables, display mode, and more.
2. It applies the host's theme.
3. It sends `ui/notifications/initialized`. The host sends nothing to the dashboard before this.

## 4. Get the tool result

After the handshake, the host sends the result of `scan_project`:

```js
host.on("ui/notifications/tool-input", ({ arguments: args }) => { /* show "Scanning…" */ });
host.on("ui/notifications/tool-result", (result) => showResult(result));
```

- `tool-input` arrives first, with the arguments the model used. The dashboard shows which project it's scanning.
- `tool-result` arrives when the tool finishes. It's the same `CallToolResult` the server returned. The dashboard draws from `result.structuredContent`.

## 5. Call a tool from the UI

The **Update** button calls the app-only `update_package` tool:

```js
const result = await host.callTool("update_package", {
  projectPath,
  packageId: pkg.id,
  version: pkg.latestVersion,
});
render(result.structuredContent);
```

The host sends the call to the server and returns the result to the dashboard. The dashboard redraws from the new scan.

**Scan again** works the same way, but calls `scan_project`.

## 6. Match the host's look

The host can send CSS variables such as `--color-text-primary` and `--font-sans`. The dashboard copies them onto the page:

```js
for (const [name, value] of Object.entries(context.styles?.variables ?? {})) {
  if (value) root.style.setProperty(name, value);
}
```

All the CSS uses these variables. The `:root` block at the top of the file has fallback values for hosts that don't send them. The fallbacks use `light-dark()`, so light and dark themes both work.

When the user changes the theme, the host sends `ui/notifications/host-context-changed`, and the dashboard applies it again.

## 7. Other host features this sample uses

| Message | Why |
|---|---|
| `ui/notifications/size-changed` | A `ResizeObserver` tells the host how tall the dashboard is, so the iframe fits the content. |
| `ui/open-link` | The sandboxed iframe can't open new windows. The **High risk** link asks the host to open the security advisory. |
| `ui/notifications/tool-cancelled` | Shows a message if the scan is cancelled. |

The host can also send requests, such as `ping` or `ui/resource-teardown`. The dashboard has nothing to clean up, so it answers each one with an empty result.

## Next

- Read the [MCP Apps specification](https://github.com/modelcontextprotocol/ext-apps/blob/main/specification/draft/apps.mdx) for the full list of messages.
