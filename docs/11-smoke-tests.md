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

### After CSV / Graph (Phases 3–4 — later)

- CSV file appears with expected headers for one aggregator.
- File shows up in the SharePoint folder (or Graph returns success).

Pass: pipeline produced and delivered a file  
Fail: auth error, empty file, wrong path.

---

## Good smoke-test habits

- One or two checks only — don’t turn a smoke check into a full test suite.
- Know the **expected number** (e.g. 3 rows for `SITE001`) before you run it.
- If smoke fails, **fix that first** before adding more features.
- Keep the commands in scripts/docs so a new chat or teammate can re-run them.

See also: [08-glossary.md](08-glossary.md), [09-dotnet-sdk-and-cli.md](09-dotnet-sdk-and-cli.md), [phases.md](phases.md).
