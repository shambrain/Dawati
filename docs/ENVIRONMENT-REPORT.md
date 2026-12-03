# Build and run environment — verified report

Status: **measured on this machine on 2026-12-03**. Every value below was read from the
installed tool or the registry, not recalled. Anything not verified is marked **NOT TESTED**.

## 1. Operating system and display

| Item | Value | How read |
|---|---|---|
| OS | Windows 10 Pro, version 10.0.19045 | `Win32_OperatingSystem` |
| Primary screen | 1536 × 960 device-independent pixels | `System.Windows.Forms.Screen.PrimaryScreen.Bounds` |
| Physical panel | 1920 × 1200 at 125 % scaling | display settings; matches the 1536 × 960 DIPs above |
| Account | standard user, no administrator elevation | observed during installs |

The UI is designed for a minimum window of 1120 × 720 DIPs (see `MainWindow.xaml`
`MinWidth`/`MinHeight`) and was screenshotted at the 1536 × 960 DIP working area.

## 2. .NET

| Item | Value |
|---|---|
| SDK | **10.0.404**, installed per-user at `%LOCALAPPDATA%\Microsoft\dotnet\sdk` |
| `Microsoft.NETCore.App` | 10.0.15 |
| `Microsoft.WindowsDesktop.App` | 10.0.15 |
| `Microsoft.AspNetCore.App` | 10.0.15 |
| .NET Framework release key | `533325` (≈ 4.8.1 runtime) |
| .NET Framework targeting packs | v4.0, 4.5, 4.5.1, 4.5.2, 4.6, 4.6.1, 4.7.2, 4.8, 4.X |

There is **no 4.8.1 targeting pack**. This does not affect DawatiHub, which targets
`net10.0` / `net10.0-windows` only.

`dotnet` is user-scoped, so a shell that does not already have it on `PATH` must prepend
`%LOCALAPPDATA%\Microsoft\dotnet`:

```powershell
$env:PATH = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:PATH"
```

## 3. Visual Studio and Blend

| Item | Value |
|---|---|
| Product | Visual Studio Community 2026 |
| Version | **18.12.1** (`18.12.12412.261`), release channel `VisualStudio.18.Release` |
| Install path | `C:\Program Files\Microsoft Visual Studio\18\Community` |
| `devenv.exe` | `…\Common7\IDE\devenv.exe` |
| `Blend.exe` | `…\Common7\IDE\Blend.exe` — **present** |
| MSBuild | **18.12.3.55912** at `…\MSBuild\Current\Bin\MSBuild.exe` |
| Workload | .NET desktop / Managed Desktop |

`DawatiHub.sln` is a normal Visual Studio solution and opens with `devenv.exe DawatiHub.sln`.

### Blend: what is and is not proven

Blend is installed. **Opening the `net10.0-windows` WPF project in Blend and editing a XAML
file has not been executed as an automated check**, so this report does not claim that the
Blend designer loads a .NET 10 WPF project. To verify it in one step:

1. Launch `C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\Blend.exe`.
2. Open `DawatiHub.sln`, then `src\DawatiHub.Desktop\MainWindow.xaml`.
3. Confirm the design surface renders and that a trivial edit (for example a margin) can be
   saved and rebuilt.

If Blend refuses the .NET 10 project, XAML remains fully editable in Visual Studio's own
designer and as text; no framework change is implied or proposed. The shell decision is
recorded in `docs/adr/0001-wpf-desktop-shell.md`.

## 4. PDF rendering path

| Item | Value |
|---|---|
| Microsoft Edge | **158.0.4370.45** at `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` |
| WebView2 | used by `PreviewWindow` for on-screen preview; runtime resolved at run time |
| PDF writer | headless Edge `--print-to-pdf` (see `docs/PDF-ENGINE-DECISION.md`) |

No PDF rasteriser (`pdftoppm`, Ghostscript, ImageMagick, MuPDF) is installed, so automated
pixel comparison of a PDF page is not available on this machine. Page geometry is measured
from the PDF `/MediaBox` instead (see `docs/PRINT-PARITY-REPORT.md`).

## 5. Build and test commands actually run

```powershell
# from the repository root, with dotnet on PATH
dotnet build DawatiHub.sln -v q
dotnet test  DawatiHub.sln --logger "console;verbosity=minimal"
```

Last measured result: **build 0 warnings / 0 errors**, **71 tests passed, 0 failed,
0 skipped** (see `docs/TEST-EVIDENCE.md`).

The desktop executable produced by the build is
`src\DawatiHub.Desktop\bin\Debug\net10.0-windows\DawatiHub.exe`. A running `DawatiHub.exe`
locks the output DLLs, so stop it before rebuilding:

```powershell
Get-Process DawatiHub -ErrorAction SilentlyContinue | Stop-Process -Force
```

## 6. Repository tooling

| Item | Value |
|---|---|
| Git | MinGit at `C:\Users\User\AppData\Local\Programs\MinGit\cmd\git.exe` (not on `PATH`) |
| Repository state at this report | branch `main`, working tree committed per change |
| SQL Anywhere ODBC driver | 32-bit; run forensic queries under `%SystemRoot%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe` |

The legacy database is **never** opened by the build or the test suite. Tests use synthetic
SQLite fixtures; the real data lives only in the sealed forensic workspace
(`D:\DawatiForensics\`), outside Git.

## 7. What this report does not establish

- Blend designer support for .NET 10 WPF — **NOT TESTED** (steps above).
- macOS/Linux build or run — **NOT SUPPORTED** by the WPF shell, **NOT TESTED**.
- Packaging, installer, code signing — **NOT IMPLEMENTED**.
- Physical printer calibration — **BLOCKED** on hardware and owner participation.
