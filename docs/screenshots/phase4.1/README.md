# Phase 4.1 top-navigation screenshots

These are captures of the running WPF application after the navigation refinement. They use the
same disposable synthetic database as Phase 4 (3 categories, 10 families, 23 synthetic names).
**No real record is shown.**

## Capture method

`tools/capture-window.ps1` — per-monitor DPI aware, captures only the application window. The host
is Windows 10 22H2 at **125 %** scaling.

| File | XAML size | What it shows |
|---|---|---|
| `home-en.png`, `home-ar.png` | 1440 × 900 | five primary destinations, brand left/right, utilities, page header |
| `categories-en.png`, `categories-ar.png` | 1440 × 900 | Records area with the contextual Categories/Families/Names selector |
| `names-en-1280.png`, `names-ar-1280.png` | 1280 × 720 | Records/Names at the smaller laptop size; selector and grid remain usable |
| `selection-en-1920.png`, `selection-ar-1920.png` | 1920 × 1080 | Preparation area with Selection/Numbering selector |
| `settings-en-min.png`, `settings-ar-min.png` | 1120 × 720 (minimum) | System area with Backups/Settings selector at the minimum supported width |
| `backups-en.png`, `backups-ar.png` | 1440 × 900 | System/Backups with the same top chrome |

The top bar is the current shell. The Phase 4 sidebar screenshots in
`docs/screenshots/phase4/` are retained as historical evidence of the previous iteration.

## Automated checks run against the running app

- `tools/navigation-probe.ps1`: **10/10** in English and **10/10** in Arabic (nine destinations
  plus the primary visual order).
- `tools/ui-automation-probe.ps1`: **11/11** including navigation persistence and language switch.
- Keyboard: primary focus order `Overview → Records → Preparation → Documents → System` in both
  languages (arrow keys follow the visual direction), then the language buttons; contextual focus
  order `Categories → Families → Names` in both languages.
