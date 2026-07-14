# Project structure

Target layout for this repo. Folders marked *(Phase 1+)* get real code in later phases; placeholders exist so the tree is visible in Cursor now.

```
PriceExportService/
├── .cursor/
│   └── rules/                          # Cursor project rules (.mdc)
│       ├── price-export-service.mdc    # always-on project conventions
│       └── learning-docs.mdc           # docs writing conventions
│
├── src/                                # (Phase 1+) application code
│   ├── PriceExportService.Worker/      # Windows Service / Worker host
│   ├── PriceExportService.Application/ # orchestration, formatters
│   ├── PriceExportService.Domain/      # common models (price row, run, etc.)
│   └── PriceExportService.Infrastructure/
│       ├── Persistence/                # local DB / later Oracle
│       ├── SharePoint/                 # Microsoft Graph upload
│       └── Csv/                        # CSV writing helpers
│
├── tests/                              # (Phase 1+) unit / integration tests
│   ├── PriceExportService.UnitTests/
│   └── PriceExportService.IntegrationTests/
│
├── database/                           # SQL scripts (simulate view first)
│   └── 001_simulate_price_view.sql
│
├── docs/                               # learning notes (multiple files)
│   ├── README.md
│   ├── PROJECT_STRUCTURE.md            # this file
│   ├── phases.md
│   └── 01- … 08-*.md
│
├── .gitignore
└── README.md
```

## Layer responsibilities (Clean Architecture)

| Layer | Responsibility |
|-------|----------------|
| Worker | Timer / hosting / DI only (composition root) |
| Application | Export orchestration, aggregator formatters, **ports** (interfaces) |
| Domain | Entities / common price row — **no** I/O or frameworks |
| Infrastructure | SQL, Graph, CSV — **adapters** that implement Application ports |

Allowed project references:

```
Domain          → (none)
Application     → Domain
Infrastructure  → Application, Domain
Worker          → Application, Infrastructure
```

Details: [05-our-export-architecture.md](05-our-export-architecture.md).

## Note

Phase 0: docs + database script + Cursor rules + folder tree.  
Phase 1: solution + projects under `src/` (SDK 10 may create `.slnx` instead of `.sln` — both are fine).
