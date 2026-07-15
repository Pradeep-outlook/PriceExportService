# `.gitkeep` and user secrets vs `appsettings.*.json`

---

## `.gitkeep`

Git does **not** track empty folders. A `.gitkeep` file is an empty (or nearly empty) placeholder so a folder exists in the repo before real code arrives.

| Fact | Detail |
|------|--------|
| Special to Git? | No — naming convention only |
| Typical use | Empty folders like `Persistence/`, `Csv/`, `tests/...` in Phase 0 |
| When to delete | When the folder has real files (`.cs`, `.sql`, etc.) |

Not the same as `.gitignore` (which lists paths Git should **ignore**).

---

## Configuration layers (Worker)

`Host.CreateApplicationBuilder` loads config in order. **Later wins** for the same key:

1. `appsettings.json`
2. `appsettings.{Environment}.json` (e.g. `Development`, `SIT`, `UAT`, `Production`)
3. **User secrets** (only when environment is Development, by default)
4. Environment variables
5. Command-line args

Environment name comes from `DOTNET_ENVIRONMENT` or `ASPNETCORE_ENVIRONMENT` (e.g. `Development`, `SIT`).

Nested JSON key `Oracle:ConnectionString` as an env var: `Oracle__ConnectionString` (double underscore).

---

## `appsettings.json` vs `appsettings.{Env}.json` vs user secrets

| | `appsettings.json` | `appsettings.{Env}.json` | User secrets |
|---|--------------------|--------------------------|--------------|
| In git? | Yes | Yes (if non-secret) | **No** |
| Scope | All environments (defaults) | One environment | **Local Dev machine only** |
| Use for | Shape, empty placeholders, shared defaults | Non-secret overrides (log level, `SiteId`, URLs without passwords) | Passwords, connection strings, API keys |
| SIT/UAT/Prod? | Base defaults | Yes — `appsettings.SIT.json`, etc. | No — use env vars / Key Vault / pipeline secrets |

### When to use what

| Situation | Prefer |
|-----------|--------|
| Local Docker Oracle password | **User secrets** |
| Dev-only `Export:SiteId` or Debug logging | `appsettings.Development.json` |
| Empty `Oracle:ConnectionString` placeholder | `appsettings.json` |
| SIT connection string | Env var / pipeline secret + optional `appsettings.SIT.json` for non-secrets |
| Sharing a password via git | **Never** |

You can use **both** Development.json and secrets: non-secrets in the file, password in secrets. Secrets override the same key if both set it.

---

## User secrets — commands

Secrets are tied to the Worker project via `UserSecretsId` in the `.csproj` (Worker template adds this).

Files live **outside** the repo, e.g.:

`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`

### From the Worker project folder

```powershell
cd C:\Code\Personal\PriceExportService\src\PriceExportService.Worker

# Set (creates/updates)
dotnet user-secrets set "Oracle:ConnectionString" "User Id=price_export;Password=PriceExport1;Data Source=localhost:1521/XEPDB1"

# SharePoint / Graph (Phase 4) — never commit these
dotnet user-secrets set "SharePoint:TenantId" "YOUR-TENANT-ID"
dotnet user-secrets set "SharePoint:ClientId" "YOUR-CLIENT-ID"
dotnet user-secrets set "SharePoint:ClientSecret" "YOUR-CLIENT-SECRET-VALUE"

# List
dotnet user-secrets list

# Remove one key
dotnet user-secrets remove "Oracle:ConnectionString"

# Clear all secrets for this project
dotnet user-secrets clear
```

### Init (only if `.csproj` has no `UserSecretsId`)

```powershell
dotnet user-secrets init
```

### Example local value for this POC

```text
User Id=price_export;Password=PriceExport1;Data Source=localhost:1521/XEPDB1
```

---

## `appsettings.{Environment}.json` examples

**Development** (non-secrets only if you also use secrets for the password):

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "Export": {
    "SiteId": "SITE001"
  }
}
```

**SIT / UAT** (committed file = non-secrets; inject connection string at deploy time):

```json
{
  "Export": {
    "SiteId": "SITE001"
  },
  "Oracle": {
    "ConnectionString": ""
  }
}
```

Run as that environment:

```powershell
$env:DOTNET_ENVIRONMENT = "SIT"
dotnet run --project src\PriceExportService.Worker
```

On a server, set the secret without putting it in the JSON file:

```powershell
$env:Oracle__ConnectionString = "User Id=...;Password=...;Data Source=..."
```

---

## Contrast (one screen)

```
appsettings.json              → committed defaults / placeholders
appsettings.Development.json  → committed Dev non-secrets
appsettings.SIT.json          → committed SIT non-secrets
user secrets                  → local Dev secrets only (not in git)
env vars / Key Vault          → SIT, UAT, Prod secrets
.gitkeep                      → keep empty folders in git (unrelated to config)
```

See also: [08-glossary.md](08-glossary.md), [09-dotnet-sdk-and-cli.md](09-dotnet-sdk-and-cli.md), [11-smoke-tests.md](11-smoke-tests.md).
