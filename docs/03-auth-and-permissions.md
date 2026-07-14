# Auth and permissions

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

- [ ] Tenant id  
- [ ] App registration created  
- [ ] Client secret created  
- [ ] Admin consent granted  
- [ ] Target SharePoint site URL  
- [ ] Folder layout (per aggregator / per site?)  
