# Issues and resolutions

Running log. Ask to append whenever we hit something.

---

### 2026-07-14 — `create_project` MCP failed on git init

- **Symptom:** `Failed to initialize git repository: spawn /bin/sh ENOENT`
- **Cause:** MCP helper expected a Unix shell on Windows
- **Fix:** Created `C:\Code\Personal\PriceExportService` manually and ran `git init` in PowerShell
- **Lesson:** On Windows, fallback to local shell if MCP bootstrap fails
