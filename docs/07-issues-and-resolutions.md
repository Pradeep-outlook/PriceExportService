# Issues and resolutions

Running log. Ask to append whenever we hit something.

---

### 2026-07-14 — `create_project` MCP failed on git init

- **Symptom:** `Failed to initialize git repository: spawn /bin/sh ENOENT`
- **Cause:** MCP helper expected a Unix shell on Windows
- **Fix:** Created `C:\Code\Personal\PriceExportService` manually and ran `git init` in PowerShell
- **Lesson:** On Windows, fallback to local shell if MCP bootstrap fails

---

### 2026-07-15 — Personal Azure login ≠ M365 admin / SharePoint

- **Symptom:** Could use Azure Portal with a personal Microsoft account, but Microsoft 365 admin center required a work or school account; no usable SharePoint for app-only upload
- **Cause:** Azure Portal access does not mean you have a licensed work/school identity with SharePoint. Admin center and SharePoint need an Entra **member** user (e.g. `user@tenant.onmicrosoft.com`) plus an M365 license
- **Fix:** Created/used work UPN `pradeep.rao@pradeeprao17outlook.onmicrosoft.com`, purchased Microsoft 365 Basic, assigned license to that user, opened `https://pradeeprao17outlook.sharepoint.com/`
- **Lesson:** For Graph → SharePoint POC, standardize on one work admin account; keep personal MSA only as a backup sign-in, not as the SharePoint identity. Full narrative: [03-auth-and-permissions.md](03-auth-and-permissions.md) (“Path we actually used”)

---

### 2026-07-15 — M365 Basic purchase blocked on VAT number (individual)

- **Symptom:** Checkout for Microsoft 365 Basic asked for a VAT registration number; as an individual there is no company VAT ID
- **Cause:** Billing form geared toward businesses in that region
- **Fix:** Placeholder `0000000` allowed purchase to succeed in this case (may vary by country)
- **Lesson:** Individuals often lack VAT IDs; try Microsoft billing help for your locale first; if a placeholder works, keep the receipt and still assign the license in admin center afterward

---

### 2026-07-15 — NU1605 package downgrade after adding Options 10.0.10

- **Symptom:** Build failed with `NU1605` — `Microsoft.Extensions.DependencyInjection.Abstractions` downgrade 10.0.10 → 10.0.9
- **Cause:** Application referenced `Microsoft.Extensions.Options` 10.0.10; Infrastructure still pinned Extensions packages at 10.0.9
- **Fix:** Bump Infrastructure (and Worker Hosting) Microsoft.Extensions.* packages to **10.0.10** to match
- **Lesson:** When adding a newer Extensions package in one project, align sibling projects to the same patch version

---

### 2026-07-15 — `Sites.ReadWrite.All` stayed “Not granted”

- **Symptom:** Permission listed as Application, but Status remained **Not granted for Default Directory** after add/re-add
- **Cause:** **Add a permission** only declares what the app wants; **Grant admin consent** is a separate action. “Default Directory” is the tenant display name, not an error
- **Fix:** As Global Admin, click **Grant admin consent for Default Directory** → Yes/Accept → refresh. Fallback: `https://login.microsoftonline.com/{tenantId}/adminconsent?client_id={clientId}`
- **Lesson:** Yellow “Not granted” until consent succeeds; full how-to in [14-entra-app-registration.md](14-entra-app-registration.md)
