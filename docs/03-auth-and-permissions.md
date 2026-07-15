# Auth and permissions

**Hands-on app registration (why / how / consent):** see [14-entra-app-registration.md](14-entra-app-registration.md).

## Personal Microsoft account vs what this POC needs

| What you have | What it gives you | Enough for Phase 4 (app → SharePoint)? |
|---------------|-------------------|----------------------------------------|
| Personal Microsoft account + **Azure Portal** | Entra directory, app registrations, often a free Azure sub | **Not by itself** — no SharePoint site to upload to |
| Personal **OneDrive** | Consumer files | Poor fit for **client credentials** Worker (needs **delegated** user login; not our target design) |
| **Work/school M365** or **M365 Developer sandbox** | SharePoint + Entra | **Yes** — this is what we want |

**Important:** Azure Portal ≠ Microsoft 365 SharePoint. Creating an app in Azure does not give you a SharePoint library.

### Recommended free path (no company account)

1. Join the **[Microsoft 365 Developer Program](https://developer.microsoft.com/microsoft-365/dev-program)** (personal Microsoft account is OK to sign up).
2. Create a **free developer subscription** (sandbox tenant, often includes SharePoint).
3. In that **dev tenant’s** Entra ID, create the **app registration** + client secret.
4. Create a SharePoint site in that sandbox and use it for uploads.

That gives you a real org-style tenant for learning Graph + SharePoint without a company admin.

### If Developer Program is blocked

- Temporary: **mock** `ISharePointFileUploader` that only logs “would upload” (keeps Phase 4 code shape).
- Or short **Microsoft 365 trial** if offered in your region.
- Avoid redesigning the Worker around personal OneDrive + interactive login unless you explicitly want that experiment.

### Path we actually used (personal → M365 Basic + SharePoint)

Learning notes from setting up a **solo / individual** tenant (not a company IT account). Pain points took ~1 day — worth remembering.

#### What went wrong at first

| Pain | Why |
|------|-----|
| Azure Portal worked with a **personal** email | Portal access ≠ work/school M365 admin |
| **Microsoft 365 admin center** blocked personal login | Admin center needs a **work or school** account in an Entra tenant |
| No SharePoint until a license existed | App registration alone does not create `*.sharepoint.com` |

#### What fixed it

1. In the Azure / Entra tenant, a **work-style user** was created / name edited so the UPN looked like:
   - `pradeep.rao@pradeeprao17outlook.onmicrosoft.com`
   - Pattern: `{user}@{tenant-name}.onmicrosoft.com`
2. After that, **both** could sign into Azure Portal:
   - personal Microsoft account (guest / linked style access — limited for M365 admin)
   - the new `*.onmicrosoft.com` user (real work/school identity)
3. Only the **work/school** user could open **Microsoft 365 admin center**.
4. Purchased **Microsoft 365 Basic** and assigned the license to that work user.
5. SharePoint home for the tenant:
   - `https://pradeeprao17outlook.sharepoint.com/`
   - Pattern: `https://{tenant-name}.sharepoint.com/`

#### VAT / billing gotcha (individual purchase)

Checkout asked for a **VAT registration number**. As a private individual you often **do not** have a company VAT ID.

- In this case, entering a placeholder like `0000000` allowed the purchase to complete (region / form–dependent).
- Prefer checking Microsoft’s billing help for your country if purchase is blocked; placeholders are a last resort and may not be valid everywhere.
- Keep the invoice / confirmation email; license assignment can take a few minutes after purchase.

#### After license: how to “find” SharePoint

1. Confirm the license is **Assigned** on the user in M365 admin → **Users**.
2. Wait a short while (propagation).
3. Open `https://{tenant-name}.sharepoint.com/` in a browser while signed in as the **licensed work account**.
4. Or: [office.com](https://www.office.com) → app launcher → **SharePoint**.

#### Useful habits for next time

| Tip | Why it helps |
|-----|----------------|
| Decide **one primary admin account** (`*.onmicrosoft.com`) and use it for admin center, Entra app reg, and SharePoint | Avoids “works in Portal, fails in Admin” confusion |
| Treat **personal MSA** and **work/school** as different identities | Same human, different capabilities |
| Write down: Tenant name, Tenant ID, primary admin UPN, SharePoint root URL | Needed for Graph site resolution and app registration |
| Create app registration **in the same tenant** as SharePoint | Client credentials must match the site’s directory |
| Assign license **before** expecting Teams/SharePoint/OneDrive icons | Unlicensed users often see empty or access errors |
| Prefer a dedicated **Team site** under `/sites/...` for the POC (not only the root) | Cleaner folders; easier to grant `Sites.Selected` later |
| Never put client secrets in docs or chat history long-term | Use user secrets / password manager |

#### Our tenant cheat-sheet (POC)

| Item | Value (learning tenant) |
|------|-------------------------|
| Work admin UPN | `pradeep.rao@pradeeprao17outlook.onmicrosoft.com` |
| SharePoint **site** URL (for Graph) | `https://pradeeprao17outlook.sharepoint.com` |
| Document library | Default **Documents** (`Shared Documents` in URLs) |
| Folder layout | Flat: `Exports/Talabat/`, `Exports/Instashop/` — **no** folder per filling station |
| Product used | Microsoft 365 Basic (includes SharePoint Online) |

Browser links like `.../Shared%20Documents/Forms/AllItems.aspx?id=...` are **library UI** URLs. For the Worker/Graph we store the **site** URL above + folder paths, not the AllItems.aspx link.

Update Tenant ID / Client ID in the checklist below once the app registration exists. Do **not** store Client Secret here.

## Do you need a “Microsoft 365 account”?


| Kind | Needed? |
|------|---------|
| Personal Outlook.com / consumer Microsoft account | **No** (not for app-only Graph → SharePoint) |
| **Work/school Microsoft 365 + SharePoint** tenant | **Yes** — somewhere to upload (company tenant, or a free/dev tenant for learning) |
| Interactive user login in the Worker | **No** — we use **app-only** (client credentials) |

The Worker is a background service: it authenticates as an **app registration**, not as you clicking “Sign in”.

## What you need for Phase 4

1. Access to an **Entra ID (Azure AD)** tenant (same org as SharePoint, or a [Microsoft 365 Developer](https://developer.microsoft.com/microsoft-365/dev-program) tenant).
2. Permission to create an **App registration** (or an admin who can).
3. A **SharePoint site** + document library + folders (e.g. per aggregator: `Talabat/`, `Instashop/`).
4. Admin consent for Graph application permissions (or `Sites.Selected` granted to that site).

## Auth model for this project

- **Flow:** OAuth 2.0 **client credentials**  
  (`tenant` + `clientId` + `clientSecret` → token → call Graph)
- **Not used:** delegated user login, device code, ROPC

### Secrets (never commit)

Store in **user secrets** (local) / Key Vault or env vars (SIT/UAT/Prod):

- `TenantId`
- `ClientId`
- `ClientSecret`
- SharePoint site id / drive id / folder path (non-secret ids can live in `appsettings`)

## Permissions (Graph)

| Approach | Permission | Notes |
|----------|------------|--------|
| Fast POC | `Sites.ReadWrite.All` (Application) | Broad — needs admin consent; OK for learning tenant |
| Tighter (better later) | `Sites.Selected` | App only sees sites explicitly granted |

Also common: resolve site → drive → upload as drive item.

## Token call (concept)

```http
POST https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token
Content-Type: application/x-www-form-urlencoded

client_id=...
&client_secret=...
&scope=https://graph.microsoft.com/.default
&grant_type=client_credentials
```

Then:

```http
Authorization: Bearer {access_token}
```

on every Graph request. In .NET we usually use **Azure.Identity** (`ClientSecretCredential`) + **Microsoft.Graph** SDK so we do not hand-roll tokens.

## Open for your tenant

- [x] Tenant id — in user secrets (`SharePoint:TenantId`)  
- [x] App registration created — `PriceExportService-Dev`  
- [x] Client secret created — in user secrets (`SharePoint:ClientSecret`; never commit)  
- [x] Admin consent granted — `Sites.ReadWrite.All` (Application)  
- [x] Target SharePoint site URL — `https://pradeeprao17outlook.sharepoint.com`  
- [x] Folder layout — flat `Exports/Talabat/` + `Exports/Instashop/` (all files per aggregator; no per-site folders)  

