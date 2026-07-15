# File naming, SharePoint conflict, and local backup

Design note (discussed after Phase 4). Implementation follows this doc in small steps.

Related: [13-export-output-paths.md](13-export-output-paths.md) · [04-sharepoint-file-upload.md](04-sharepoint-file-upload.md) · [15-graph-sharepoint-file-uploader.md](15-graph-sharepoint-file-uploader.md)

---

## Goals

1. **Stable delivery name** on SharePoint (e.g. `Talabat_SITE001.csv`) so partners always pick up the same file name.  
2. **Configurable conflict behavior** if the client later wants history on SharePoint (`replace` vs `rename` vs `fail`) — change **config**, not rewrite upload logic.  
3. **Local backup** so we can answer: “Was a file generated at ~12:00?” even if SharePoint was overwritten or the working copy was deleted.  
4. **Clean working folder**: after a successful upload, remove/replace the staging file under `tmp/exports` so it does not grow forever.

---

## Three different places (don’t mix them)

| Place | Role | Typical naming |
|-------|------|----------------|
| **Staging** (`tmp/exports`) | File just written, then uploaded | Stable name matching SharePoint, e.g. `Talabat_SITE001.csv` |
| **Backup** (`tmp/exports/backup` or separate path) | Proof / audit copy | **Timestamped** always, e.g. `Talabat_SITE001_20260715T080000Z.csv` |
| **SharePoint** (`Exports/Talabat/…`) | What the client consumes | Stable name + conflict mode from config |

**Important:** Backup is how we keep history locally. SharePoint `replace` means the client folder only has the latest file — that is OK if backup exists.

```
Format → write staging CSV
      → copy to backup (timestamped)     ← optional, config
      → upload to SharePoint (stable name + conflict mode)
      → delete staging file              ← after successful upload
```

---

## SharePoint conflict modes (config)

| Config value | Behavior |
|--------------|----------|
| `replace` | Overwrite same path (default for “one current file”) |
| `rename` | Keep old file; new becomes `file 1.csv`, etc. (SharePoint history in library) |
| `fail` | Error if file already exists |

Today’s simple `Content.PutAsync` already **replaces**.  
For `rename` / `fail` we should use Graph **`@microsoft.graph.conflictBehavior`** (typically via **createUploadSession**, or an equivalent request option), driven by config — not a new hardcoded branch per aggregator.

Suggested config key:

```json
"SharePoint": {
  "ConflictBehavior": "replace",
  "Folders": { ... }
}
```

---

## Local backup strategy (recommended)

| Setting | Purpose |
|---------|---------|
| `Export:BackupEnabled` | On/off |
| `Export:BackupDirectory` | e.g. `tmp/exports/backup` (used by **disk** adapter) |
| Timestamp in backup file name | Always unique so history accumulates |

**When to copy to backup:** after staging write succeeds, **before** upload, so a Graph failure still leaves a backup of what we tried to send.

**Retention (later / Phase 5+):** delete backups older than N days (config). Not required for first implementation.

**Not in git:** keep `tmp/` and backups under `.gitignore` (already).

### Port: `IExportBackupStore` (swap disk ↔ Blob later)

Same pattern as `ISharePointFileUploader`:

| Layer | Type |
|-------|------|
| Application (port) | `IExportBackupStore` |
| Infrastructure now | `LocalFileExportBackupStore` (disk under `BackupDirectory`) |
| Infrastructure Phase 7 | e.g. `BlobExportBackupStore` — **new class + DI line only** |

`ExportRunner` calls the port; it does **not** know disk vs Blob.

```csharp
Task SaveAsync(Stream content, string backupFileName, CancellationToken cancellationToken = default);
```

- If `BackupEnabled` is false → no-op implementation or skip call in runner.  
- Phase 7: register Blob adapter; `ExportRunner` unchanged.

---

## Staging file lifecycle

| Step | Action |
|------|--------|
| Write | Overwrite staging path if it already exists (`Talabat_SITE001.csv`) |
| Backup | Copy staging → backup with timestamp |
| Upload | Stream staging (or backup) to SharePoint |
| Cleanup | **Delete staging** only if upload succeeded |

If upload fails: keep staging + backup for retry/debug; do not delete staging.

---

## What stays in code vs config

| In code | In config |
|---------|-----------|
| Pipeline order (write → backup → upload → delete staging) | `ConflictBehavior` |
| Backup name pattern with UTC timestamp | `BackupEnabled`, `BackupDirectory` |
| Lookup folder by `AggregatorName` | `Folders` map |
| Formatter / CSV shape for a new aggregator | New aggregator still needs a formatter class |

---

## Client asks later

| Client says | What you change |
|-------------|-----------------|
| “Keep versions in SharePoint” | `"ConflictBehavior": "rename"` |
| “Only one file, always latest” | `"ConflictBehavior": "replace"` (default) |
| “Did 12:00 run produce a file?” | Look under **backup** folder for timestamp ≈ 12:00 |
| “Stop keeping backups” | `"BackupEnabled": false` |

---

## Implementation order (when coding)

1. Document + config keys (this file + `appsettings`).  
2. Backup copy after CSV write (`ExportRunner` or small helper).  
3. Delete staging after successful upload.  
4. Wire `ConflictBehavior` into `GraphSharePointFileUploader` (`replace` via PUT or session; `rename`/`fail` via conflict behavior).  
5. Smoke: run twice — SharePoint has one file (replace); backup has two timestamped files.

---

## Azure Functions / Phase 7

Disk under the Function is ephemeral. Keep `IExportBackupStore`; swap to Blob (or Azure Files). Staging may move to memory later; backup port stays.

## Out of scope for first pass

- Uploading backup folder to SharePoint  
- Central logging DB of runs (Phase 5 can add richer run logs)  
- Blob adapter code (Phase 7 — port is ready now)
