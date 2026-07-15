# Secrets vs certificates · Worker vs Azure Timer Functions

Notes from architecture discussion after Phase 4. Applies when thinking about **real deployment** (especially on‑prem Oracle + Graph → SharePoint).

Related: [14-entra-app-registration.md](14-entra-app-registration.md) · [03-auth-and-permissions.md](03-auth-and-permissions.md) · [05-our-export-architecture.md](05-our-export-architecture.md)

---

## 1) Client secrets expire — what then?

**Yes.** A client secret has an expiry (e.g. 6 or 12 months). Before that date you must:

1. Create a new secret in Entra (or rotate).
2. Update the running service config (user secrets locally; env / Key Vault / secure config on server).
3. Remove the old secret when unused.

If you forget → token acquisition fails → no SharePoint uploads.

There is **no** secure “set credentials once and never touch again” model. The goal is to **rotate less painfully** and avoid long-lived passwords in config files.

### Options

| Approach | On‑prem Worker? | Still rotate? | Notes |
|----------|-----------------|---------------|--------|
| **Client secret** (current POC) | Yes | Every N months | Simple for learning; awkward if updated by hand in prod |
| **Certificate** (`ClientCertificateCredential`) | **Yes — preferred for on‑prem** | When cert expires (often 1–2 years) | App registration trusts a cert; Windows **certificate store** can hold it; config has thumbprint, not a password string |
| **Managed Identity** | Not by itself | Azure issues tokens | Needs workload **in Azure** (or Azure Arc). Ideal in cloud, not a plain on‑prem box |
| **Secret in Key Vault** (+ optional auto-rotation) | If server can reach Key Vault | Yes, but can be automated | Extra components; secret still exists |

### Practical recommendation (on‑prem Windows Service)

1. Keep the same Entra app registration.  
2. Move from client secret → **certificate credential**.  
3. Install cert on the server; app uses thumbprint / cert store.  
4. Document renewal (similar to TLS cert ops).

POC can stay on secrets; production on‑prem should plan for **certs**.

---

## 2) Azure Timer Function instead of Worker?

**Timer Function** = CRON schedule in Azure (“run daily at 02:00”). Convenient hosting and scheduling.

**The hard problem is not the timer — it is reaching on‑prem Oracle from Azure.**

```
Azure Function  ── hybrid network ──►  On-prem Oracle
                 (VPN / ExpressRoute /
                  Hybrid Connection / etc.)
```

Without that path, the Function **cannot** query Oracle.

SharePoint upload via Graph is usually fine from Azure **or** on‑prem (outbound HTTPS).

### Comparison

| | On‑prem **Worker** (this project) | **Azure Timer Function** |
|--|-----------------------------------|---------------------------|
| Schedule | Loop / Task Scheduler / service timer | Timer trigger (CRON) — excellent |
| Oracle next to DB | Easy (same network) | Needs hybrid connectivity |
| Ops | Patch/monitor the server | Azure monitors the function app |
| Cold start / timeouts | N/A | Consumption plan can limit long jobs |
| Identity to Graph | Secret or **cert** | Managed Identity is nicer in Azure |
| Enterprise fit if DB stays on‑prem | **Very common; often best** | Good **if** hybrid network already exists |

### Is Function the “better enterprise” approach?

- **Cloud-first org + hybrid network already live** → Timer Function (or Container Apps Job / similar) can be better: Managed Identity, central logging, no Windows service to babysit.  
- **Oracle stays on‑prem and hybrid is hard** → **Worker/service next to the DB** is often the **better** enterprise choice: fewer network failure modes; Graph upload stays outbound-only.  
- **Common hybrid pattern:** small **on‑prem agent** reads Oracle → uploads to SharePoint/Blob; Azure may only schedule or monitor. This POC already looks like that agent.

**Rule of thumb:** choose hosting based on **where the database lives** and **what network you already have**, not only on “Functions are more modern.”

---

## 3) What we use in this learning project

| Topic | Choice now | Later option |
|-------|------------|--------------|
| Auth to Graph | Client secret + user secrets | Certificate for on‑prem prod; Managed Identity if host is Azure |
| Host | .NET Worker | **Phase 7 (later):** Azure Timer Function |
| DB | Local Oracle XE sim | Phase 6: real on‑prem view — **DB stays on‑prem** (not moved to Azure) |

---

## 4) Decision (for later — after Phase 5)

**Direction we want eventually**

- **Database:** remains **on‑prem** (Oracle).  
- **Code / schedule:** move to **Azure** (Timer Function) so we are not patching an app Windows server.  
- **When:** after Phase 5 (and typically after Phase 6 has real Oracle access clear). Tracked as **Phase 7** in [phases.md](phases.md).

**What that implies**

```
Azure Timer Function  ── hybrid ──►  on-prem Oracle
         │
         └── Graph HTTPS ──► SharePoint (already works from anywhere outbound)
```

Likely hybrid starting point for learning: **Hybrid Connection** (or VPN/VNet if the company already has it).

**Local Dev while learning Phase 7**

- `func start` + connection string to **local Oracle XE** (same app code).  
- Prod Function settings → on‑prem Oracle via hybrid.

**Not doing now:** don’t build Functions or hybrid until Phases 5 (and likely 6) are done; current Worker POC stays the learning host.

---

## One-line takeaways

1. **Secrets expire** → for on‑prem Worker, prefer **certificates**; in Azure Functions later, prefer **Managed Identity** where possible.  
2. **DB on‑prem + code in Azure** is a valid enterprise path → needs **hybrid networking** (Phase 7), not “Function alone.”  
3. **Do Phase 5 first**; Phase 7 is a later hosting move, not a rewrite of the export/Graph ideas.
