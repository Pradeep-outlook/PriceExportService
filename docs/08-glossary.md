# Glossary

| Term | Meaning |
|------|---------|
| Clean Architecture | Layers with dependencies pointing inward (Domain at center). Same idea as Onion. |
| Onion Architecture | Rings around Domain; outer = infrastructure. We follow this rule under Clean naming. |
| Port / adapter | Port = interface in Application; adapter = Infrastructure implementation |
| Composition root | Worker: where DI wires interfaces to concrete types |
| Microsoft Graph | Unified API for Microsoft 365 |
| Entra ID | Azure AD — identity tenant for app registration |
| Personal Microsoft account (MSA) | Consumer identity (Outlook.com / live.com). Can open Azure Portal sometimes; **not** enough alone for M365 admin + SharePoint app-only |
| Work or school account | Entra member user, often `user@{tenant}.onmicrosoft.com` — required for M365 admin center and licensed SharePoint |
| `*.onmicrosoft.com` | Default cloud domain for a tenant when you have no custom domain |
| Tenant name | Short name in SharePoint/Exchange URLs, e.g. `pradeeprao17outlook` → `https://pradeeprao17outlook.sharepoint.com` |
| Client credentials | App-only auth (no user signed in) — good for Windows services |
| Site / Drive / DriveItem | SharePoint site → document library → file or folder |
| Aggregator | External channel (e.g. Talabat, Instashop) with its own CSV shape |
| Formatter / massaging | Transform common rows into aggregator-specific CSV |
| View (Oracle) | DB object we SELECT from per site in production |
| Smoke test / smoke check | Quick “does it basically work?” check — see [11-smoke-tests.md](11-smoke-tests.md) |
| `.gitkeep` | Placeholder so Git keeps an empty folder — see [12-gitkeep-and-user-secrets.md](12-gitkeep-and-user-secrets.md) |
| User secrets | Local Dev secrets outside git (`dotnet user-secrets`) — see [12-gitkeep-and-user-secrets.md](12-gitkeep-and-user-secrets.md) |
