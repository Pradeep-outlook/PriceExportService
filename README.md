# PriceExportService

Learning / POC project: read price data (simulating on-prem Oracle view per site) → massage columns per aggregator → upload CSV to SharePoint via Microsoft Graph.

## Working style

- Build in **phases** (small steps, copy-paste friendly)
- Learning notes live under `docs/` (ask to update a specific doc anytime)
- Local table simulates the real **Oracle view**; later we swap the SQL source only

## Source columns (from your environment)

| Column | Notes |
|--------|--------|
| `Fill_stn_id` | Site / fill station id |
| `Fill_Stn_name` | Site name |
| `pos_Srl` | POS / product serial |
| `pos_Descr` | Description |
| `stock_units` | Stock |
| `bar_code` | Barcode |
| `plu_price` | Price |

Production: a **view** runs **per site**. POC: same columns in a local table/query; replace with `SELECT ... FROM your_view WHERE site = :siteId` later.

## Phases (high level)

Track progress in [docs/phases.md](docs/phases.md). Current focus: **Phase 4** (Graph + SharePoint), after optional `ExportRunner` extract.

0. Project + docs scaffold ← done
1. .NET Worker solution skeleton ← done
2. Local/Oracle data access (Dapper) ← done
3. Aggregator formatters (data massaging → CSV) ← done
4. Microsoft Graph auth + SharePoint upload ← **next**
5. End-to-end run + retries + logging
6. (Later) Point data access at real Oracle view

**New chat:** say e.g. `Continue PriceExportService from Phase 4`. The agent should read `docs/phases.md` and Cursor rules.

## Docs

See [docs/README.md](docs/README.md).

## Project structure

See [docs/PROJECT_STRUCTURE.md](docs/PROJECT_STRUCTURE.md).

## Cursor rules

Project AI guidance lives in:

- `.cursor/rules/price-export-service.mdc` (always on)
- `.cursor/rules/learning-docs.mdc` (when editing `docs/`)
