# Export output folder (`tmp/exports`)

Phase 3 writes CSV files to the path in config:

```json
"Export": {
  "OutputDirectory": "tmp/exports"
}
```

`tmp/` and `*.csv` are in `.gitignore` — exports stay local and are not committed.

---

## Relative vs absolute

| Config value | Meaning |
|--------------|---------|
| `tmp/exports` | **Relative** to the process **current working directory (cwd)** |
| `C:\Code\...\tmp\exports` | **Absolute** — always the same folder |

In `Worker`, relative paths are resolved with:

```csharp
Path.GetFullPath(outputDir)
```

So the real folder is: `{cwd}\tmp\exports`.

---

## Where files land in this project

### F5 / Launch Worker (Cursor)

`.vscode/launch.json` sets:

```json
"cwd": "${workspaceFolder}/src/PriceExportService.Worker"
```

CSVs appear under:

```text
C:\Code\Personal\PriceExportService\src\PriceExportService.Worker\tmp\exports\
```

Example name: `Talabat_SITE001_yyyyMMddHHmmss.csv`

### `dotnet run` from repo root

```powershell
cd C:\Code\Personal\PriceExportService
dotnet run --project src\PriceExportService.Worker
```

cwd is often the **repo root**, so CSVs may appear under:

```text
C:\Code\Personal\PriceExportService\tmp\exports\
```

Always trust the log line:

```text
Wrote Talabat CSV (...): {full path}
```

---

## Pin a single folder (optional)

To avoid cwd confusion, use an absolute path in `appsettings.Development.json` or user secrets:

```json
"Export": {
  "SiteId": "SITE001",
  "OutputDirectory": "C:\\Code\\Personal\\PriceExportService\\tmp\\exports"
}
```

Or set only for local Dev and keep `tmp/exports` as the default in `appsettings.json`.

---

## Who creates the folder?

`CsvFileWriter` calls `Directory.CreateDirectory(outputDirectory)` before writing — you do not need to create `tmp/exports` by hand.

---

## Smoke check

1. Run Worker (F5 or `dotnet run`).
2. Read the logged full path.
3. Open the CSV — expect header `sku,barcode,price,active` for Talabat.

See also: [06-oracle-data-and-formatting.md](06-oracle-data-and-formatting.md), [11-smoke-tests.md](11-smoke-tests.md), [phases.md](phases.md).
