# Phase 4 UI screenshots (historical)

> **Superseded by Phase 4.1.** These images show the Phase 4 sidebar shell. The current shell is
> the five-area horizontal top bar documented in `docs/screenshots/phase4.1/` and
> `docs/PHASE-4.1-NAVIGATION-REFINEMENT.md`. The page content and dark-theme evidence here remain
> useful history.

All images were captured from the **running** WPF application, not from XAML mockups. They use a
disposable synthetic database created by `tools/SyntheticData` (3 categories, 10 families, 23
synthetic Arabic/English/mixed names). **No real invitation record is shown.**

## Capture method

`tools/capture-window.ps1` brings the application window to the foreground, becomes per-monitor
DPI aware, reads the live window rectangle and captures only that rectangle.

The host is Windows 10 22H2 at **125 % scaling**. Physical pixels map to XAML device-independent
pixels (DIPs) as follows:

| Physical image | XAML size | Test |
|---|---|---|
| 1800 × 1150 | 1440 × 920 | default window, 125 % |
| 1800 × 1125 | 1440 × 900 | 1440 × 900 layout at 125 % |
| 1600 × 900 | 1280 × 720 | 1280 × 720 layout at 125 % |
| 1920 × 1080 | 1536 × 864 | 1920 × 1080 at 125 % |

A true 100 % and a 150 % session were **not** captured: changing the Windows scaling requires a
sign-out, which is outside this work unit. The 1280 × 720 and 1920 × 1080 captures exercise the
same DIP layouts at a different physical size.

The "before" images were captured from a detached worktree at the published Phase 3 commit
`67ca01b`, using the same synthetic database and the same DPI-aware capture method, so the
comparison is not distorted by a cropped screenshot.

## Files

| File | Mode | What it shows |
|---|---|---|
| `before-home-en.png` | English, light | published Phase 3 Home: banner, tab strip, flat metric cards |
| `before-home-ar.png` | Arabic, light | published Phase 3 Home in RTL |
| `before-names-en.png` | English, light | published Phase 3 Names: form block above the grid |
| `before-names-ar.png` | Arabic, light | published Phase 3 Names in RTL |
| `home-en.png` | English, light | grouped navigation rail, page header, metrics, health, quick actions, activity |
| `home-ar.png` | Arabic, light | the same Home, genuinely mirrored: rail on the right, RTL reading order |
| `names-en.png` | English, light | master grid + focused editor, search toolbar, counts, tooltips |
| `names-ar.png` | Arabic, light | Names in RTL with the editor on the left, Arabic column order |
| `home-dark-en.png` | English, dark | dark theme across the shell and Home |
| `names-dark-en.png` | English, dark | dark theme across the grid, editor and checkboxes |
| `home-ar-dark.png` | Arabic, dark | dark theme in RTL |
| `responsive-home-1440x900-ar.png` | Arabic, light | 1440 × 900 layout |
| `responsive-names-1280x720-en.png` | English, light | 1280 × 720 layout; grid headers remain legible, long names use tooltips |
| `responsive-documents-1920x1080-en.png` | English, light | 1920 × 1080 layout |

Additional full captures of every destination in both languages are kept outside Git in
`D:\DawatiForensics\working\ui-phase4\` (`final-<page>-<lang>.png`).
