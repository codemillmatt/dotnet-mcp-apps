# Services: get the data

The tools stay small because these classes do the real work. They have nothing to do with MCP. You could use them in any .NET app.

| File | What it does |
|---|---|
| [`DotnetCli.cs`](DotnetCli.cs) | Runs a `dotnet` command and captures its output |
| [`ProjectScanner.cs`](ProjectScanner.cs) | Lists packages, finds outdated and vulnerable ones, and updates a package |
| [`FrameworkSupport.cs`](FrameworkSupport.cs) | Checks if a target framework is still supported |

## Packages: the dotnet CLI

The .NET SDK can already report on packages, and it can print JSON:

```bash
dotnet package list --project LegacyShop.csproj --format json
dotnet package list --project LegacyShop.csproj --format json --outdated
dotnet package list --project LegacyShop.csproj --format json --vulnerable
```

The CLI does not let you combine `--outdated` and `--vulnerable`. So `ProjectScanner` runs the three commands and merges the results into one row per package.

To update a package, it runs:

```bash
dotnet package add Newtonsoft.Json --version 13.0.4 --project LegacyShop.csproj
```

The CLI restores the project when it needs to, so the server doesn't have to.

## Frameworks: the .NET release feed

`FrameworkSupport` reads the official release feed:

```
https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json
```

For each .NET version, the feed gives the support phase (`active`, `maintenance`, or `eol`) and the end-of-life date. The server suggests the newest LTS version that is still in active support.

If there's no network, the scan still works. The framework shows as `unknown`.

> **Note:** .NET Framework (`net48`) and .NET Standard are not in this feed. The dashboard shows them as `not tracked`.
