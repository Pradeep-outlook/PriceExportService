# `GraphSharePointFileUploader` — what it does

Source: `src/PriceExportService.Infrastructure/SharePoint/GraphSharePointFileUploader.cs`

This class is the **Infrastructure adapter** for SharePoint upload. Application only knows `ISharePointFileUploader`; this type talks to Microsoft Graph.

Related: [04-sharepoint-file-upload.md](04-sharepoint-file-upload.md) · [14-entra-app-registration.md](14-entra-app-registration.md) · [01-what-is-microsoft-graph.md](01-what-is-microsoft-graph.md)

---

## Role in the pipeline

```
ExportRunner (Application)
  → writes CSV to tmp/exports
  → calls ISharePointFileUploader.UploadAsync(...)
       ↓
GraphSharePointFileUploader (Infrastructure)
  → token (client credentials)
  → Graph: site → drive → PUT file content
       ↓
SharePoint: Exports/Talabat/ or Exports/Instashop/
```

| Layer | Type |
|-------|------|
| Application (port) | `ISharePointFileUploader` |
| Infrastructure (adapter) | `GraphSharePointFileUploader` |
| Config | `SharePointOptions` + user secrets |

---

## Constructor — build an authenticated Graph client

Runs once when DI creates the singleton.

### 1. Load options

```csharp
_options = options.Value;
```

Reads `SharePoint:*` from config. Locally:

| Key | Typical source |
|-----|----------------|
| `TenantId`, `ClientId`, `ClientSecret` | User secrets |
| `SiteUrl`, folders | `appsettings.json` |

### 2. Fail fast if secrets / site missing

If TenantId, ClientId, ClientSecret, or SiteUrl are empty → `InvalidOperationException` at startup (or first resolve), not a vague Graph 401 later.

### 3. `ClientSecretCredential`

```csharp
var credential = new ClientSecretCredential(
    _options.TenantId,
    _options.ClientId,
    _options.ClientSecret);
```

From **Azure.Identity**. Implements app-only OAuth (client credentials): no interactive user login.

### 4. `GraphServiceClient`

```csharp
_graph = new GraphServiceClient(
    credential,
    ["https://graph.microsoft.com/.default"]);
```

| Piece | Meaning |
|-------|---------|
| `credential` | How to get tokens |
| `.default` scope | “Give this app the **application** permissions that were admin-consented” (e.g. `Sites.ReadWrite.All`) |

The SDK attaches `Authorization: Bearer …` on each Graph call.

---

## `UploadAsync` — one file into a folder

Called by `ExportRunner` after each CSV write.

### Parameters

| Parameter | Example | Meaning |
|-----------|---------|---------|
| `content` | File stream | Bytes of the CSV |
| `fileName` | `Talabat_SITE001_….csv` | Name in SharePoint |
| `folderRelativePath` | `Exports/Talabat` | Path under the **Documents** library root |
| `cancellationToken` | from Worker | Cancel if host stops |

### Step A — Validate inputs

Empty file name / folder / null stream → throw early.

### Step B — Resolve the SharePoint **site**

```csharp
var siteIdentifier = ToGraphSiteIdentifier(_options.SiteUrl);
var site = await _graph.Sites[siteIdentifier].GetAsync(...);
```

Graph does not use the browser `AllItems.aspx` URL. It needs a **site identifier** (see helper below).

Our POC: `https://pradeeprao17outlook.sharepoint.com` → site id for the root communication site.

### Step C — Resolve the default **drive**

```csharp
var drive = await _graph.Sites[site.Id!].Drive.GetAsync(...);
```

**Drive** ≈ document library. Default drive is usually **Documents** (`Shared Documents` in browser URLs).

### Step D — Upload with small-file PUT

```csharp
var itemPath = $"{folderRelativePath.Trim('/')}/{fileName}";

await _graph.Drives[drive.Id!]
    .Root
    .ItemWithPath(itemPath)
    .Content
    .PutAsync(content, ...);
```

Roughly equivalent HTTP:

```http
PUT /drives/{drive-id}/root:/Exports/Talabat/file.csv:/content
Authorization: Bearer {token}

<file bytes>
```

| SDK piece | Meaning |
|-----------|---------|
| `Drives[drive.Id]` | That library |
| `Root` | Library root |
| `ItemWithPath(...)` | File path under root (folders must exist for this simple path) |
| `Content.PutAsync` | Upload/replace file body |

Good for small CSVs. Large files later → upload session (Phase 5+ / later hardening).

---

## `ToGraphSiteIdentifier` — URL → Graph site key

```csharp
// Root site:
//   https://pradeeprao17outlook.sharepoint.com
//   → pradeeprao17outlook.sharepoint.com:

// Site under /sites/Name:
//   https://contoso.sharepoint.com/sites/PriceExports
//   → contoso.sharepoint.com:/sites/PriceExports
```

Graph’s “get site by path” form is `{hostname}:` or `{hostname}:/{server-relative-path}`.

---

## What this class does *not* do

| Not here | Where / later |
|----------|----------------|
| Read Oracle / format CSV | `ExportRunner`, formatters, `ICsvFileWriter` |
| Choose Talabat vs Instashop folder | `ExportRunner` builds `Exports/{AggregatorName}` |
| Retries on 429 / transient errors | Phase 5 — done in this class; **unit tests still TODO** (see [11-smoke-tests.md](11-smoke-tests.md)) |
| Create missing folders automatically | Folders created manually in Step 0 (or add later) |
| Mapped network drives | Never — Graph only |

---

## Mental model (short)

1. **Credential** = app identity (tenant + client id + secret).  
2. **Graph client** = HTTP helper that uses that identity.  
3. **Site** = which SharePoint site.  
4. **Drive** = which library (Documents).  
5. **Put content** = write the CSV bytes at `folder/fileName`.
