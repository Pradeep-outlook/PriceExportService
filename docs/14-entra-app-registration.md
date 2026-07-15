# Entra app registration (how-to)

Step-by-step for **PriceExportService**: register an app so the Worker can call Microsoft Graph and upload CSVs to SharePoint **without a user signing in**.

Related: [03-auth-and-permissions.md](03-auth-and-permissions.md) (concepts + our tenant journey) · [04-sharepoint-file-upload.md](04-sharepoint-file-upload.md) · [12-gitkeep-and-user-secrets.md](12-gitkeep-and-user-secrets.md)

---

## Why register an app?

| Idea | Meaning |
|------|---------|
| **You** (browser) | Sign in with email + password / MFA |
| **Worker** (background service) | Cannot click “Sign in” — it needs its **own identity** |

An **app registration** in Entra ID is that identity:

1. Entra issues an **access token** for the app (client credentials).
2. The Worker calls **Microsoft Graph** with that token.
3. Graph allows upload to SharePoint **if** the app has the right **Application** permission and an admin has **consented**.

```
Worker
  → TenantId + ClientId + ClientSecret
  → token from login.microsoftonline.com
  → Graph API
  → SharePoint library (Exports/Talabat, Exports/Instashop)
```

This is **app-only** auth — not “sign in as Pradeep”.

---

## Which account creates the app?

| Account | Use for registration? |
|---------|------------------------|
| Personal Microsoft account (MSA) | **No** — wrong / incomplete for M365 SharePoint admin story |
| Work/school `user@{tenant}.onmicrosoft.com` | **Yes** — same tenant as SharePoint |

**Rule:** create the app in the **same Entra tenant** as the SharePoint site. Sign into [portal.azure.com](https://portal.azure.com) or [entra.microsoft.com](https://entra.microsoft.com) as the **work admin** (Global Administrator for consent).

Our POC admin: `pradeep.rao@pradeeprao17outlook.onmicrosoft.com`

---

## What you will end up with

| Name | Also called | Secret? | Where you see it |
|------|-------------|---------|------------------|
| **Tenant ID** | Directory (tenant) ID | No | App **Overview** (or Entra Overview) |
| **Client ID** | Application (client) ID | No | App **Overview** |
| **Client secret** | App password / Value | **Yes** | **Certificates & secrets** — copy **Value** once |
| Permission + consent | e.g. `Sites.ReadWrite.All` Granted | — | **API permissions** |

Never commit the client secret. Later: [user secrets](12-gitkeep-and-user-secrets.md).

---

## Step A — Create the app registration

1. Sign in as the **work** admin → [Microsoft Entra admin center](https://entra.microsoft.com) (or Azure Portal → **Microsoft Entra ID**).
2. **App registrations** → **New registration**.
3. Settings:

   | Field | Value for this POC |
   |-------|--------------------|
   | Name | `PriceExportService-Dev` |
   | Supported account types | **Single tenant** (this org only) |
   | Redirect URI | **Leave empty** (no interactive login) |

4. **Register**.
5. On **Overview**, copy **Application (client) ID** and **Directory (tenant) ID** into a private note.

---

## Step B — Create a client secret

1. App → **Certificates & secrets** → **Client secrets** → **New client secret**.
2. Description e.g. `dev-local`, expiry 6–12 months → **Add**.
3. Copy the **Value** immediately (not Secret ID). It is shown **once**.

If you lose it: create a **new** secret and update user secrets; delete the old one when unused.

---

## Step C — Add Graph permission (Application)

1. App → **API permissions** → **Add a permission**.
2. **Microsoft Graph** → **Application permissions**  
   (not Delegated — the Worker has no signed-in user).
3. Search and tick **`Sites.ReadWrite.All`** → **Add permissions**.

| Type | When used |
|------|-----------|
| **Delegated** | App acts **as a signed-in user** |
| **Application** | App acts **as itself** (our Worker) |

`Sites.ReadWrite.All` (Application) = read/write items in all site collections. Broad; OK for a learning tenant. Tighter later: `Sites.Selected`.

Default **User.Read** (Delegated) may already be listed — not required for this Worker; you can leave or remove it.

---

## Step D — Grant admin consent (required)

**Add permissions ≠ grant.** After Step C, status often shows:

> Not granted for Default Directory

“Default Directory” is just the tenant display name.

1. On **API permissions**, click **Grant admin consent for Default Directory**.
2. Confirm **Yes** / **Accept**.
3. Refresh (**F5**). Status should be a **green check**: **Granted for Default Directory**.

You must be **Global Administrator** (or Privileged Role Admin) in that tenant.

### If Grant does nothing

**Admin consent URL** (replace IDs from Overview):

```
https://login.microsoftonline.com/{tenant-id}/adminconsent?client_id={client-id}
```

Sign in as work admin → **Accept** → return to API permissions → refresh.

Or: **Enterprise applications** → your app → **Permissions** → **Grant admin consent**.

---

## Checklist (copy for next machine / next app)

- [ ] Signed in as work admin (same tenant as SharePoint)
- [ ] App registration created (single tenant, no redirect)
- [ ] Tenant ID + Client ID copied
- [ ] Client secret **Value** saved privately
- [ ] `Sites.ReadWrite.All` added as **Application** permission
- [ ] Admin consent **Granted** (green)
- [ ] SharePoint site + folders ready (see [04](04-sharepoint-file-upload.md))

---

## How this maps to our .NET code (later steps)

| Config / code | Comes from |
|---------------|------------|
| `TenantId` | Directory (tenant) ID |
| `ClientId` | Application (client) ID |
| `ClientSecret` | Secret **Value** → user secrets |
| `ClientSecretCredential` + `GraphServiceClient` | Infrastructure (Phase 4 Step 2) |
| `ISharePointFileUploader` | Application port (Phase 4 Step 1) |

Token shape (SDK does this for you):

```http
POST https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token
grant_type=client_credentials
&client_id=...
&client_secret=...
&scope=https://graph.microsoft.com/.default
```

`.default` means: “give this app the application permissions that were consented” — including `Sites.ReadWrite.All`.

---

## Common mistakes we hit

| Mistake | Result |
|---------|--------|
| Register under personal MSA only | Confusion; may not match SharePoint tenant |
| Add permission but skip **Grant admin consent** | Yellow “Not granted”; Graph returns 403 later |
| Choose **Delegated** instead of **Application** | Wrong model for a Worker |
| Paste client secret into git / docs / chat | Security risk — rotate secret if exposed |
| Use AllItems.aspx library URL as “site URL” | Prefer site root, e.g. `https://{tenant}.sharepoint.com` |

More setup story (M365 Basic, VAT, SharePoint URL): [03-auth-and-permissions.md](03-auth-and-permissions.md).
