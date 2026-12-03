# Blend / WPF designer verification

**Date:** 2026-12-03.
**Question:** can the existing WPF shell be opened and edited in Blend on this machine?
**Answer:** Blend starts and reads the solution, but **every project is left unloaded**, so the
WPF designer cannot be used to edit the UI. The application itself builds and runs normally with
`dotnet build`. This is a tooling limitation, not a defect in the application.

This record exists because "Blend must not drive framework choice" was a stated constraint:
the result below is the evidence for keeping that constraint.

## Environment

| Item | Value |
|---|---|
| Blend | `C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\Blend.exe` |
| Blend version | 18.12.12412.261 (Visual Studio 2026, Community) |
| Project | `src\DawatiHub.Desktop\DawatiHub.Desktop.csproj` — WPF, `net10.0-windows`, `UseWPF=true` |
| Solution | `DawatiHub.sln`, seven projects |
| Build tool | `dotnet build` (.NET 10) — succeeds, 0 warnings, 0 errors |

## What was actually done

1. `Blend.exe DawatiHub.sln`
   - First-run dialog "Sign in to Visual Studio" was dismissed with *Skip and add accounts later.*
   - Window title became `DawatiHub - CategoryService.cs - Microsoft Blend for Visual Studio`,
     i.e. the solution opened.
2. `Blend.exe src\DawatiHub.Desktop\MainWindow.xaml`
   - Blend warned *"The line endings in the following file are not consistent. Do you want to
     normalize the line endings?"*. **No** was chosen so the file was not rewritten.
   - SHA-256 of `MainWindow.xaml` before and after:
     `2296F36DBCE77E94270AAA4DB0BBF11C691B428ABC53927C3AE227C63D80F855` — unchanged.
   - The file opened in the **XAML source editor only**. No Design surface appeared and no
     `DawatiHub*.dll` was loaded into the Blend process.
3. `Blend.exe src\DawatiHub.Desktop\DawatiHub.Desktop.csproj`
   - Window title `DawatiHub - Microsoft Blend for Visual Studio`.
   - Solution Explorer, read through Windows UI Automation, reported:

```
Solution 'DawatiHub'
DawatiHub.Application (unloaded)
DawatiHub.Desktop (unloaded)
DawatiHub.Documents (unloaded)
DawatiHub.Domain (unloaded)
DawatiHub.Infrastructure (unloaded)
DawatiHub.Migration (unloaded)
DawatiHub.Tests (unloaded)
```

Evidence screenshot (outside Git):
`D:\DawatiForensics\working\ui-evidence\blend-2026-unloaded-projects.png`.

## Result

| Check | Result |
|---|---|
| Blend 2026 installed and launches | **PASS** |
| Solution opens in Blend | **PASS** |
| Projects load in Blend | **FAIL** — all seven report `(unloaded)` |
| XAML opens in the designer | **FAIL** — source editor only, no design surface |
| Application builds with `dotnet build` | **PASS** |
| Application runs and is automatable | **PASS** — see `docs/RTL-UI-AUDIT.md` |
| Blend modified any file | **PASS (none)** — hash unchanged |

**Interpretation.** Blend 18.12 does not load these SDK-style .NET 10 WPF projects, so visual
editing is unavailable. The XAML remains hand-editable text and compiles cleanly. No framework
change is implied or required by this result; Windows 11 + WPF + .NET 10 stays the target.

**Not tested.** Whether an older Blend/Visual Studio version loads the projects, and whether a
future Blend update fixes `.NET 10` project loading. Neither was attempted.

## Data safety

No file was normalized, reformatted or saved by Blend. The only persistent artifacts are this
record and the screenshot, both outside the repository's data area.
