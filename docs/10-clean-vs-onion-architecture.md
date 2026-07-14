# Clean Architecture vs Onion Architecture

Short notes for this POC. We **follow Clean Architecture naming** in projects, with the **Onion dependency rule** (dependencies point inward).

---

## Shared idea (the important part)

Both say:

1. **Business rules sit in the center** (entities / domain).
2. **Dependencies point inward** — outer layers depend on inner layers; inner layers do **not** know about outer ones.
3. **Infrastructure is replaceable** — DB, HTTP, file systems, Graph, etc. live at the edge.
4. **UI / host is outermost** — for us, the Worker (timer + DI), not a web UI.

If you only remember one rule for this repo:

> Domain never references Application, Infrastructure, or Worker.

---

## Onion Architecture

Popularized by **Jeffrey Palermo**. Drawn as **concentric rings**:

```
┌─────────────────────────────────────────┐
│  Infrastructure / UI / tests (outer)    │
│  ┌───────────────────────────────────┐  │
│  │  Application services             │  │
│  │  ┌─────────────────────────────┐  │  │
│  │  │  Domain services            │  │  │
│  │  │  ┌───────────────────────┐  │  │  │
│  │  │  │  Domain model         │  │  │  │
│  │  │  │  (entities)           │  │  │  │
│  │  │  └───────────────────────┘  │  │  │
│  │  └─────────────────────────────┘  │  │
│  └───────────────────────────────────┘  │
└─────────────────────────────────────────┘
```

| Ring | Typical contents |
|------|------------------|
| Domain model | Entities, value objects, core rules |
| Domain services | Domain logic that does not fit on one entity |
| Application services | Use-case orchestration (“export prices for site X”) |
| Outer | DB, Graph, CSV, messaging, Worker/UI |

**Interfaces** often live toward the inside; **implementations** sit in the outer ring and plug in (dependency inversion).

---

## Clean Architecture

Popularized by **Uncle Bob (Robert C. Martin)**. Same dependency rule; often drawn as rings with slightly different labels:

```
┌─────────────────────────────────────────┐
│  Frameworks & drivers                   │  ← DB, Graph SDK, Worker host
│  ┌───────────────────────────────────┐  │
│  │  Interface adapters               │  ← controllers, presenters, gateways
│  │  ┌─────────────────────────────┐  │  │
│  │  │  Application business rules │  ← use cases / interactors
│  │  │  ┌───────────────────────┐  │  │  │
│  │  │  │  Enterprise business  │  │  │  │
│  │  │  │  rules (Entities)     │  │  │  │
│  │  │  └───────────────────────┘  │  │  │
│  │  └─────────────────────────────┘  │  │
│  └───────────────────────────────────┘  │
└─────────────────────────────────────────┘
```

| Clean term | Rough meaning |
|------------|----------------|
| Entities | Core enterprise / domain model |
| Use cases | Application-specific business rules |
| Interface adapters | Convert data between use cases and outer world |
| Frameworks & drivers | EF/Dapper, Graph, ASP.NET / Worker, etc. |

**Ports & adapters** language is common: Application defines a **port** (interface); Infrastructure provides an **adapter** (implementation).

---

## Compare and contrast

| | **Onion** | **Clean** |
|---|-----------|-----------|
| Core rule | Dependencies toward center | Same (“dependency rule”) |
| Picture | Concentric onion rings | Concentric rings / “screaming architecture” |
| Famous labels | Domain model → domain services → app services → infra | Entities → use cases → adapters → frameworks |
| Emphasis | Domain model + domain services rings | Use cases as first-class; entities independent of app |
| Ports/adapters | Yes (interfaces inward) | Yes (often named explicitly) |
| Conflict? | No — same family of ideas | No — same family of ideas |

### Similarities

- Inward dependencies only  
- Domain/business core free of frameworks  
- Outer layer implements details (SQL, Graph, files)  
- Host/UI is a detail, not the center  

### Differences (mostly vocabulary & emphasis)

| Topic | Onion tends to… | Clean tends to… |
|-------|-----------------|-----------------|
| Naming | Domain services vs application services | Entities vs use cases |
| “Domain services” ring | More visible in diagrams | Often folded into domain or use cases |
| Teaching style | Rings around the domain | Use cases + dependency rule + testability |
| .NET folders | Often `Domain` / `Application` / `Infrastructure` | Same folder names in practice |

For day-to-day coding, **choosing Onion vs Clean does not change our folders**. The project layout is the usual .NET Clean-style split.

---

## How this maps to PriceExportService

| Our project | Onion ring | Clean layer |
|-------------|------------|-------------|
| `PriceExportService.Domain` | Domain model | Entities |
| `PriceExportService.Application` | Application services | Use cases (+ ports) |
| `PriceExportService.Infrastructure` | Outer (infra) | Frameworks + adapters |
| `PriceExportService.Worker` | Outer (host/UI) | Frameworks & drivers (composition root) |

### Allowed references (both styles)

```
Domain          → (none)
Application     → Domain
Infrastructure  → Application, Domain
Worker          → Application, Infrastructure
```

### Examples that would violate either style

- Domain calling Microsoft Graph or opening SQL connections  
- Application referencing Infrastructure types directly (e.g. `GraphUploader` class) instead of an interface  
- Putting aggregator formatting SQL inside Infrastructure **per aggregator** when Application formatters should own the differences  

### Examples that follow the rule

- Domain: `PriceRow` with the 7 common columns  
- Application: `IPriceRowReader`, `ISharePointUploader`, export orchestrator, aggregator formatters  
- Infrastructure: SQLite/LocalDB reader, Graph upload client, CSV writer implementing those interfaces  
- Worker: `AddHostedService`, register interfaces → implementations, read config  

---

## One-line summary

**Onion** and **Clean** are siblings: same dependency-inward rule. We say **Clean Architecture** in docs/folders, and we keep the **Onion** discipline that Domain stays pure and Infrastructure stays at the edge.

See also: [05-our-export-architecture.md](05-our-export-architecture.md), [PROJECT_STRUCTURE.md](PROJECT_STRUCTURE.md).
