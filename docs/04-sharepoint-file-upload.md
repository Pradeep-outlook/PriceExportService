# SharePoint file upload via Graph

## Concepts

```
SharePoint site
  └── Drive (document library, often "Documents")
        └── Folder(s)     e.g. /Exports/Talabat/SITE001/
              └── DriveItem (the CSV file)
```

Graph talks in **sites**, **drives**, and **driveItems** — not mapped drive letters.

## How we will call Graph (Phase 4 plan)

1. Authenticate with **client credentials** (app id + secret).
2. Resolve **site** (by hostname + site path, or by site id).
3. Get default **drive** (or a named library).
4. Upload CSV to a **folder path** (create folder if missing — optional).
5. Prefer **small file upload** (simple PUT) while CSVs stay under ~4 MB; use **upload session** later if files grow.

### Small file upload (concept)

```http
PUT https://graph.microsoft.com/v1.0/sites/{site-id}/drive/root:/Exports/Talabat/SITE001/file.csv:/content
Authorization: Bearer {token}
Content-Type: text/csv

<raw file bytes>
```

SDK equivalent: `GraphServiceClient` → drive item content upload.

## Suggested folder layout (POC)

| Aggregator | Example path under library |
|------------|----------------------------|
| Talabat | `Exports/Talabat/{SiteId}/` |
| Instashop | `Exports/Instashop/{SiteId}/` |

Config-driven paths so SIT/UAT/Prod can differ without code changes.

## Clean Architecture placement

| Piece | Layer |
|-------|--------|
| `ISharePointFileUploader` (port) | Application |
| Graph auth + upload implementation | Infrastructure (`SharePoint/`) |
| Call upload after CSV write (or upload bytes/stream) | `ExportRunner` (Application) |
| Secrets / site ids | Worker config + user secrets |

## Other details we will touch

- Replace vs fail if file name exists (`@microsoft.graph.conflictBehavior`)
- HTTP **429** throttling → retries (Phase 5 can harden this)
- Site id / drive id discovery (one-time Graph explorer or code)

## Prerequisites checklist

See [03-auth-and-permissions.md](03-auth-and-permissions.md). You need a **work/school M365 + SharePoint** target and an **app registration**, not a personal Microsoft account for this Worker design.
