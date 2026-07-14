# .NET SDK update + CLI scaffolding

Notes from Phase 1 setup (Windows / PowerShell). Run commands from the repo root unless noted:

```powershell
cd C:\Code\Personal\PriceExportService
```

---

## Check what you have

```powershell
dotnet --version          # default SDK (the one `dotnet` uses)
dotnet --list-sdks        # all installed SDKs
dotnet --list-runtimes    # runtimes only (no compile tools)
```

You can have several SDKs side by side (e.g. 8 and 10). The newest usually becomes the default.

---

## Update to the latest .NET SDK

### Preferred (winget)

List available SDK packages:

```powershell
winget search Microsoft.DotNet.SDK
```

Install the current **stable LTS** (as of Jul 2026: **.NET 10**):

```powershell
winget install Microsoft.DotNet.SDK.10 --accept-package-agreements --accept-source-agreements
```

| Package id | What it is |
|------------|------------|
| `Microsoft.DotNet.SDK.10` | Latest stable LTS (recommended for this POC) |
| `Microsoft.DotNet.SDK.9` | .NET 9 STS |
| `Microsoft.DotNet.SDK.8` | .NET 8 LTS (older) |
| `Microsoft.DotNet.SDK.Preview` | Preview (e.g. .NET 11) — not for production learning unless you want it |

After install: **close and reopen the terminal** (or restart Cursor), then:

```powershell
dotnet --version
dotnet --list-sdks
```

### Alternative

Download the installer from [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).

### Note

Installing a new SDK does **not** remove older SDKs. Both stay under `C:\Program Files\dotnet\sdk\`.

---

## Create solution + Worker (CLI)

These are the Phase 1 Step 1 commands for this repo (`net10.0`).

### 1. Solution file (`.sln` or `.slnx`)

```powershell
dotnet new sln -n PriceExportService -o .
```

On **.NET 10**, this may create `PriceExportService.slnx` (XML solution format) instead of classic `.sln`. Both work with `dotnet build` / `dotnet sln`.

| Flag | Long form | Meaning |
|------|-----------|---------|
| `-n` | `--name` | Solution/project name → `PriceExportService.sln` or `.slnx` |
| `-o` | `--output` | Folder to write into (`.` = current directory) |

### 2. Worker project

```powershell
dotnet new worker -n PriceExportService.Worker -o src\PriceExportService.Worker --framework net10.0
```

| Flag / arg | Meaning |
|------------|---------|
| `worker` | Template: background Worker Service (timer / hosted service) |
| `-n` / `--name` | Project name (and default namespace) |
| `-o` / `--output` | Folder for the `.csproj` and source files |
| `--framework` | Target framework moniker (TFM), e.g. `net10.0`, `net8.0` |

Other useful templates later:

```powershell
dotnet new classlib -n MyLib -o src\MyLib --framework net10.0   # class library
dotnet new xunit -n MyTests -o tests\MyTests --framework net10.0 # unit tests
dotnet new list                                                   # all templates
```

### 3. Add project to the solution

```powershell
dotnet sln PriceExportService.sln add src\PriceExportService.Worker\PriceExportService.Worker.csproj
```

| Part | Meaning |
|------|---------|
| `dotnet sln … add` | Register a `.csproj` inside the `.sln` so `dotnet build` builds it |
| path to `.csproj` | Exact project file to include |

Remove later if needed: `dotnet sln … remove path\to\Project.csproj`.

### 4. Project references (preview — Phase 1 Step 2)

When Domain / Application / Infrastructure exist:

```powershell
dotnet add src\PriceExportService.Worker\PriceExportService.Worker.csproj reference src\PriceExportService.Application\PriceExportService.Application.csproj
```

| Part | Meaning |
|------|---------|
| `dotnet add … reference` | Project A depends on project B (compile + copy outputs) |
| first path | The project that **needs** the dependency |
| second path | The project being **referenced** |

---

## Smoke test

```powershell
dotnet build
dotnet run --project src\PriceExportService.Worker
```

| Command / flag | Meaning |
|----------------|---------|
| `dotnet build` | Compile the solution (or current project) |
| `dotnet run` | Build (if needed) and start the app |
| `--project` | Which `.csproj` to run (needed when the folder has no single project, or you are at the solution root) |

Expect Worker log lines like `Worker running at: …`. Stop with `Ctrl+C`.

Useful extras:

```powershell
dotnet build --no-restore          # skip NuGet restore if packages already restored
dotnet run --project … --no-build  # run without rebuilding
dotnet clean                       # delete bin/obj
```

---

## Quick cheat sheet

| Flag | Means |
|------|--------|
| `-n` / `--name` | Name of solution or project |
| `-o` / `--output` | Output folder |
| `--framework` | TFM (`net10.0`, …) |
| `--project` | Path to `.csproj` for `run` / `build` / `add` |
| `-c` / `--configuration` | `Debug` (default) or `Release` |

```powershell
dotnet build -c Release
```

---

## What “SDK” vs “framework” means

| Term | Role |
|------|------|
| **SDK** | Tools on your machine (`dotnet` CLI, compilers) — e.g. SDK 10.0.301 |
| **Target framework (`net10.0`)** | What the **project** compiles against (set in `.csproj` / `--framework`) |

You need an SDK **≥** the TFM you target (SDK 10 can create `net10.0` projects).
