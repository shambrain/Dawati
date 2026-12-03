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

**Supported target vs this host.** The agreed development target is **Windows 11**. This machine
is Windows 10 22H2 (build 19045). Visual Studio 2026 and .NET 10 run here, but the Windows 10 host
plus VS 2026 combination is **outside the declared Windows 11 target** and is recorded rather than
presented as the supported configuration. No Windows 11 run has been performed.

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

### Blend: measured result

Blend 18.12.12412.261 opens `DawatiHub.sln`, but Solution Explorer reports **all seven projects
as `(unloaded)`**. Opening `MainWindow.xaml` directly shows the XAML **source editor only** — no
design surface, and no `DawatiHub*.dll` loaded into the Blend process. A first-run sign-in dialog
and a "normalize line endings" prompt were both declined; the XAML hash was unchanged.

This is a Blend/VS 2026 project-loading limitation, not an application defect. `dotnet build`
and `dotnet run` work normally, and the UI was driven end-to-end through UI Automation. Full
record: `docs/BLEND-WPF-VERIFICATION.md`. Evidence screenshot (outside Git):
`D:\DawatiForensics\working\ui-evidence\blend-2026-unloaded-projects.png`.

The shell decision is recorded in `docs/adr/0001-wpf-desktop-shell.md`; Blend does not drive it.

## 3a. Microsoft Office (measured 2026-12-03)

| Item | Value |
|---|---|
| Word | Microsoft Word 2021, `16.0.15601.20142`, `C:\Program Files\Microsoft Office\root\Office16\WINWORD.EXE` |
| COM automation | `New-Object -ComObject Word.Application` succeeds; `Visible=$false`, `DisplayAlerts=0` |
| PDF import | Word opens a PDF and reflows it (13-page PDF → 21-page document) |
| PDF export | `ExportAsFixedFormat(…, 17)` produced a 30-page A4 landscape PDF from the index DOCX |
| Text layer from Word | 53/53 Arabic mappings to base letters, **0 presentation forms** |

Word is therefore available for the DOCX round-trip and as a measured alternative PDF backend.
It is **not** adopted as the product's PDF path: that would require desktop Word on every machine
and is an owner decision. See `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.

## 4. PDF rendering path

| Item | Value |
|---|---|
| Microsoft Edge | **158.0.4370.45** at `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` |
| WebView2 | used by `PreviewWindow` for on-screen preview; runtime resolved at run time |
| PDF writer | headless Edge `--print-to-pdf` (see `docs/PDF-ENGINE-DECISION.md`) |
| PDF structure reader | `tools/PdfDiagnostics` (own code, no dependencies) |
| Independent extractor | `tools/PdfExtract` (PdfPig 0.1.16); NuGet reachable during restore |
| PDF import / alternative writer | Microsoft Word 2021 (see §3a) |

No PDF rasteriser (`pdftoppm`, Ghostscript, ImageMagick, MuPDF) and no LibreOffice, Python,
`pdftotext`, `mutool`, `qpdf` or Java is installed. Automated **pixel** comparison is therefore
not available; page geometry is measured from the PDF `/MediaBox` and text from the `/ToUnicode`
CMap and two independent extractors. Measurements are in
`docs/PDF-TEXT-LAYER-DIAGNOSIS.md` and `docs/PRINT-PARITY-REPORT.md`.

## 5. Build and test commands actually run

```powershell
# from the repository root, with dotnet on PATH
dotnet build DawatiHub.sln -v q
dotnet test  DawatiHub.sln --logger "console;verbosity=minimal"
```

Last measured result: **build 0 warnings / 0 errors**, **102 test cases passed, 0 failed,
0 skipped** (see `docs/TEST-EVIDENCE.md`).

## 5a. Phase 4.1 desktop UI

| Item | Value |
|---|---|
| Host scaling | **125 %** (1920 × 1200 physical; 1536 × 960 XAML DIPs) |
| Default window | 1440 × 920 XAML DIPs = 1800 × 1150 physical |
| Navigation | five-area horizontal top bar with contextual sub-navigation |
| Responsive captures | 1440 × 900, 1280 × 720, 1920 × 1080 and 1120 × 720 minimum (see `docs/screenshots/phase4.1/`) |
| Theme | native WPF Light/Dark token dictionaries, selected in Settings and persisted |
| Label fonts | Simplified Arabic, Arial and Segoe UI installed; **Monotype Koufi** and **MCS Arafat S_U normal.** are not installed |
| Print catalogue | `tools/PrintCatalogue` → `docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md` (24 DataWindows) |
| Toolkit evaluation | WPF UI 4.3.0 (MIT, net10) in `tools/WpfUiSpike`; native WPF chosen (ADR 0005) |
| Screenshot tool | `tools/capture-window.ps1`, per-monitor DPI aware |
| Synthetic fixture | `tools/SyntheticData` (3 categories / 10 families / 23 names) |

A **100 %** or **150 %** session was not captured: changing the Windows scaling requires a
sign-out. The 1280 × 720 and 1920 × 1080 captures exercise the same XAML layouts at different
physical sizes. High-contrast mode is also **NOT TESTED**.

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

Non-shipping evidence tools (not in `DawatiHub.sln`; see `tools/README.md`):

| Tool | Purpose |
|---|---|
| `tools/PblInventory` | read-only PowerBuilder 6 library reader (297 objects) |
| `tools/DwSpec` | parse `.srd` DataWindow print specification |
| `tools/ObjectDisposition` | join inventory + rules; fail on an unaccounted object |
| `tools/PdfDiagnostics` | structural `/ToUnicode` and font inspection |
| `tools/PrintCatalogue` | recovered DataWindow metadata → print-reference catalogue |
| `tools/PdfExtract` | independent PdfPig text extraction |
| `tools/SyntheticData` | disposable synthetic SQLite fixture |
| `tools/WpfUiSpike` | bounded WPF UI 4.3.0 evaluation (not shipped) |
| `tools/capture-window.ps1` | DPI-aware window screenshot |
| `tools/ui-automation-probe.ps1` | drive the WPF text fields through UI Automation |
| `tools/word-roundtrip.ps1` | PDF import and DOCX → PDF through Word COM |

The legacy database is **never** opened by the build or the test suite. Tests use synthetic
SQLite fixtures; the real data lives only in the sealed forensic workspace
(`D:\DawatiForensics\`), outside Git.

## 7. What this report does not establish

- A Windows 11 run — the host is Windows 10 22H2; Windows 11 remains the declared target.
- macOS/Linux build or run — **NOT SUPPORTED** by the WPF shell, **NOT TESTED**.
- Packaging, installer, code signing — **NOT IMPLEMENTED**.
- Physical printer calibration — **BLOCKED** on hardware and owner participation.
- Blend visual editing — **FAIL** (projects unloaded), see `docs/BLEND-WPF-VERIFICATION.md`.
- Arabic IME composition and screen-reader narration — **NOT TESTED**.
