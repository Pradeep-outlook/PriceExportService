# Phases checklist

Work **one phase at a time** (small steps, copy-paste friendly). Do not jump ahead unless you ask to.

## How to resume (same or new chat)

1. Open [phases.md](phases.md) — see what is `[x]` vs `[ ]`.
2. In a **new chat**, say something like:
   - `Continue PriceExportService from Phase 4`
   - or `Start Phase 4`
3. Cursor picks up conventions from `.cursor/rules/` and this checklist; you do not need the old chat history.

When a phase is finished, mark it `[x]` here (ask the agent to update if you want).

---

## Checklist

- [x] **Phase 0** — Project folder, git, docs scaffold, column contract, Cursor rules, folder tree
- [x] **Phase 1** — .NET Worker solution skeleton (projects, Clean Architecture refs, Worker host)
- [x] **Phase 2** — Read Oracle XE data with Dapper (`PriceRow`, `IPriceRowReader`, per-site query, Worker smoke/debug)
- [x] **Phase 3** — Aggregator formatters + CSV generation (Talabat; Instashop mapping later)
- [ ] **Phase 4** — Microsoft Graph auth + SharePoint upload ← **next**
- [ ] **Phase 5** — Orchestration polish, retries, export run logging
- [ ] **Phase 6** — (Later) Point data access at real Oracle view

## Phase 4 sub-steps (next)

| Step | What |
|------|------|
| 0 | Prerequisites: Entra app + SharePoint site/folders (see docs 03 + 04) |
| 1 | Application port `ISharePointFileUploader` |
| 2 | Infrastructure: Graph client (Azure.Identity + Microsoft.Graph) |
| 3 | Upload after CSV write in `ExportRunner` (or upload stream) |
| 4 | Smoke: file appears in SharePoint folder |

## What later phases deliver

| Phase | Outcome |
|-------|---------|
| 4 | Auth + upload CSV to SharePoint via Graph |
| 5 | Retries, richer run logging |
| 6 | Swap SQL source to real Oracle view |
