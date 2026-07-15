# Smoke tests

A **smoke test** (smoke check) is a **quick, shallow** check after a change: “Does the basics work?” — not full correctness.

Borrowed from hardware: power on and see if anything **smokes**. If it starts cleanly, continue; if not, stop and fix.

---

## Smoke vs deeper tests

| | Smoke | Unit / integration |
|---|--------|---------------------|
| Question | Did it start / connect / return something obvious? | Is every rule and edge case correct? |
| Time | Seconds | Minutes+ |
| When | Right after setup or a small change | As features grow (Phase 2+) |

---

## Examples in this project

### After creating the solution (Phase 1)

```powershell
dotnet build
dotnet run --project src\PriceExportService.Worker
```

Pass: build succeeds; Worker logs something like `Worker running at: …`  
Fail: compile errors, or process exits immediately.

### After Oracle user + seed (Phase 2 DB)

```sql
SELECT COUNT(*) FROM price_export_rows;                 -- expect 5
SELECT * FROM price_export_rows WHERE fill_stn_id = 'SITE001';  -- expect 3 rows
```

Pass: counts match seed  
Fail: table missing, wrong schema, or 0 rows.

### After Dapper reader (Phase 2 code — later)

- App starts with a connection string.
- Logs (or a one-off call) show 3 rows for `SITE001`.

Pass: can open Oracle + map columns  
Fail: ORA- errors, empty result, wrong mapping.

### After CSV / Graph (Phases 3–4)

- CSV file appears with expected headers for one aggregator.
- File shows up in the SharePoint folder (or Graph returns success).

Pass: pipeline produced and delivered a file  
Fail: auth error, empty file, wrong path.

### After Phase 5 (logging + retries)

Manual smoke (happy path):

- Serilog shows: run start → rows → per aggregator (staging → backup → upload → success) → host cycle OK.
- Files still appear in SharePoint; staging deleted after upload.

Pass: rich logs + upload works  
Fail: silent Worker loop, missing run/aggregator logs, or upload without backup.

**Do not rely on temporary debug throws** (e.g. forced `HttpRequestException` in `UploadOnceAsync`) for ongoing verification — remove those after a one-off check. Cover retries with automated tests instead (below).

---

## Required automated tests (TODO — not written yet)

Phase 5 behaviour should get **unit/integration tests** so we do not keep fake failures in production code. Track as a follow-up (xUnit + mocks; no live Graph required for most of these).

| # | Case | Why |
|---|------|-----|
| 1 | **Transient Graph failure then success** | First attempt throws transient (e.g. `HttpRequestException` / simulated 429); second succeeds → upload OK; warning logged; backoff applied |
| 2 | **Exhausted retries** | All attempts transient → final failure after `MaxRetryAttempts`; staging kept (ExportRunner) |
| 3 | **Non-transient fails fast** | e.g. 401/403-style / `InvalidOperationException` → **no** retry |
| 4 | **Stream reset between attempts** | Seekable stream `Position` reset to 0 before each attempt (retry must re-read CSV bytes) |
| 5 | **Per-aggregator isolation** | One aggregator fails upload → other aggregators still run; `ExportRunResult.Outcomes` reflects partial success |
| 6 | **Backup skip / save** | `BackupEnabled=false` skips; `true` writes under `BackupDirectory` |

Suggested shape later: extract or mock around `UploadOnceAsync` / inject a test double for Graph calls; assert attempt count + delays (fake `TimeProvider` or injectable delay). Prefer this over debugger-only checks.

---

## Good smoke-test habits

- One or two checks only — don’t turn a smoke check into a full test suite.
- Know the **expected number** (e.g. 3 rows for `SITE001`) before you run it.
- If smoke fails, **fix that first** before adding more features.
- Keep the commands in scripts/docs so a new chat or teammate can re-run them.

See also: [08-glossary.md](08-glossary.md), [09-dotnet-sdk-and-cli.md](09-dotnet-sdk-and-cli.md), [phases.md](phases.md).
