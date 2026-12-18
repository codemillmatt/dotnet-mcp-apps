# LegacyShop: a sample to scan

LegacyShop is a small console app that is **out of date on purpose**. Use it to try the Package Health dashboard.

| Problem | Details |
|---|---|
| Target framework out of support | `net8.0` reached end of support on November 10, 2026 |
| Vulnerable packages | `Newtonsoft.Json` 12.0.1 and `System.Text.Json` 8.0.4 have known high-severity vulnerabilities |
| Outdated packages | All five packages have new major versions |

> **Note:** The "latest" versions and the vulnerability list come from your NuGet package source, and they change over time. Your dashboard might not match this table exactly.

## Try it

In the GitHub Copilot app, ask:

> Check the health of the samples/LegacyShop project.

Then click **Update** on a package and look at the change in [`LegacyShop.csproj`](LegacyShop.csproj).

## Reset it

To put the old versions back, run this from the repo root:

```bash
git checkout samples/LegacyShop
```

## Build it

```bash
dotnet build samples/LegacyShop
```

The code logs one fake order with Serilog and prints it as JSON. It is only here so the packages are real dependencies.

> **Note:** To *run* it, you need the .NET 8 runtime. .NET 8 is out of support, so you probably don't have it. That is the point of the sample.
