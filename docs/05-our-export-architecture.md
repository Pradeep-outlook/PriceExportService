# Our export architecture

## Style: Clean Architecture (Onion-style)

We use **Clean Architecture** naming (common in .NET). It follows the same core idea as **Onion Architecture**: dependencies point **inward** toward the Domain. Outer layers know about inner layers; inner layers never know about outer ones.

```
                    ┌─────────────────────────┐
                    │  Worker (host / DI)     │  ← composition root
                    └───────────┬─────────────┘
                                │
              ┌─────────────────┴─────────────────┐
              ▼                                   ▼
    ┌──────────────────┐               ┌──────────────────┐
    │   Application    │◄──────────────│ Infrastructure   │
    │  (use cases /    │  implements   │ (SQL, Graph, CSV)│
    │   formatters)    │   interfaces  └────────┬─────────┘
    └────────┬─────────┘                        │
             │                                  │
             └──────────────┬───────────────────┘
                            ▼
                   ┌─────────────────┐
                   │     Domain      │  ← center (no outward refs)
                   │  (price row…)   │
                   └─────────────────┘
```

### Dependency rules (must follow)

| Project | May reference | Must not reference |
|---------|---------------|--------------------|
| **Domain** | nothing in this solution | Application, Infrastructure, Worker |
| **Application** | Domain | Infrastructure, Worker |
| **Infrastructure** | Application, Domain | Worker |
| **Worker** | Application, Infrastructure (and Domain only if needed for DI) | — (host is outermost) |

### Principles we keep

1. **Domain has no infrastructure** — no SQL, Graph, CSV, or `Microsoft.Extensions.*` hosting in Domain.
2. **Application owns use cases** — export orchestration, aggregator formatters; defines **interfaces** (ports) for “read prices”, “upload file”, etc.
3. **Infrastructure implements those interfaces** — local DB / Oracle, Graph SharePoint upload, CSV writers.
4. **Worker is composition root only** — timers, DI registration, config; no business rules or SQL.
5. **Swap at the edge** — learning table vs Oracle view changes only in Infrastructure (SQL/provider), not in Application/Domain.

Onion vs Clean in one line: same rings and dependency rule; we label projects the Clean / .NET way (`Domain`, `Application`, `Infrastructure`, host).

Longer compare/contrast: [10-clean-vs-onion-architecture.md](10-clean-vs-onion-architecture.md).

## Export flow

```
Oracle view (prod) / local table (learning)
        ↓  per site
Common row model (7 columns)          ← Domain
        ↓  aggregator-specific massaging
CSV bytes                             ← Application formatters + Infrastructure CSV
        ↓  Microsoft Graph
SharePoint folder (per aggregator / site)  ← Infrastructure
```

## Key idea

- **One common read** of price rows for a site
- **Different formatters** per aggregator (rename columns, add/drop fields, other massage)
- **One Graph uploader** shared by all aggregators

## Production swap

Learning:

```sql
SELECT * FROM price_export_rows WHERE fill_stn_id = :siteId
```

Production (same columns, different source):

```sql
SELECT ... FROM your_actual_view WHERE fill_stn_id = :siteId
-- or whatever site filter the real view uses
```

Only the data-access SQL/provider changes; formatters + Graph stay the same.
