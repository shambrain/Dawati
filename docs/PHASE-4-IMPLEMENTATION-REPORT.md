# Phase 4 — modern desktop UI implementation report

> **Phase 4.1 revision.** The permanent navigation rail described in this report was replaced by
> the approved five-area horizontal top bar with contextual sub-navigation. See
> `docs/PHASE-4.1-NAVIGATION-REFINEMENT.md` and `docs/screenshots/phase4.1/`. The page content,
> design system, themes, accessibility work, tests and document-safety statements below remain
> accurate; the sidebar screenshots in `docs/screenshots/phase4/` are historical.

**Baseline:** `67ca01bb158d95360956b6ea7ec7284df4903159`
**Branch:** `work/phase4-modern-ui`
**Status:** implementation complete; release gates below separate what is proven from what is
still blocked.

This is an execution report, not a design proposal. Every screenshot referenced here comes from the
running WPF application with synthetic data.

---

## 1. What changed

The old presentation was a navy banner, a nine-tab strip and default WPF controls. It has been
replaced with:

- a **grouped navigation rail** (Overview, Directory, Preparation, Documents, Data protection,
  Preferences) that mirrors to the right in Arabic;
- a **page header** with a localized title, a contextual description, a Ready badge and a selected
  count;
- a **shared design system** (`Resources/Theme/`) using one token contract for light and dark;
- **modern page layouts** for all nine destinations, with the Names screen rebuilt as a
  master-detail workspace;
- a persistent **language switch** and a **Light/Dark theme** choice;
- a status bar that reports readiness and the selected count without competing with the work.

The code-behind workflows, control names, event handlers, validation and service calls are
preserved. The document-generation projects were not modified.

## 2. Toolkit decision

WPF UI 4.3.0 (MIT, `net10.0-windows`) was evaluated in `tools/WpfUiSpike`. RTL mirroring worked,
but with the standard theme dictionaries the primary button and `DataGrid` rows did not render
reliably on the Windows 10 test host. The bounded spike did not justify adopting a second UI
library. The application uses a native WPF design system instead. Full rationale, alternatives and
consequences: `docs/adr/0005-phase4-ui-toolkit-and-design-system.md`.

The earlier claim that WPF UI broke the RTL window chrome was a **DPI-unaware screenshot artifact**
and is corrected in the ADR.

## 3. Shell and navigation (Phase 4; superseded by 4.1) (Phase 4; superseded by 4.1)

| Element | Implementation |
|---|---|
| Navigation | `RadioButton` rail, `GroupName="Nav"`, tags 0..8, localized `AutomationProperties.Name` |
| Page host | default `TabControl` template with empty `TabItem` headers; selected page stays in the UIA tree |
| Sidebar | Deveg logo, product name, grouped destinations, language switch, local database status |
| Header | page title/description from `page.*` resources, Ready badge, selected count |
| RTL | root `FlowDirection` mirrors the rail, active indicator, icons, columns and focus order |
| State | changing language or destination does not recreate page controls; typed text/filters survive |

## 4. The nine destinations

| # | Destination | What the operator gets | Preserved behaviour |
|---|---|---|---|
| 0 | **Home / Overview** | four metrics, quick actions, integrity, database path, backup status, recent activity, empty state | `LoadHomeAsync`, `LoadAuditAsync`, statistics and audit sources unchanged |
| 1 | **Categories** | grid + details panel, count badge, archive impact | add/update/archive/restore/new/refresh handlers and safe-archive rules unchanged |
| 2 | **Families** | filter/search bar, grid + details panel, counts, impact | all family handlers; serial/date parsing unchanged |
| 3 | **Names** | search toolbar, master grid, focused editor, counts, tooltips | five parts, honorifics, full-name composition/diff, selection, archive/restore unchanged |
| 4 | **Selection** | three explicit steps, selected count, current selection table | category/family/range select and clear handlers unchanged |
| 5 | **Numbering** | warning banner, diagnostics, preview summary | diagnose/preview/apply/undo and confirmation/undo unchanged |
| 6 | **Documents** | report type, category, label stock, output folder, PDF/Word actions, warning | `ReportService`, `DocumentModel`, renderers, page geometry untouched |
| 7 | **Backups** | health, last backup, create/verify/restore, verified table | backup/restore confirmation and integrity checks unchanged |
| 8 | **Settings** | language, Light/Dark theme, database location, about | language persistence unchanged; theme is UI-only |

### Names screen detail

The Names destination is now a working surface rather than a form block above a grid:

- search, category, family and "Selected only" in one toolbar;
- record count and selected count badges;
- grid rows at 44 DIP with content-aware alignment, ellipsis and a full-value tooltip;
- editor panel with honorifics, five parts, composed full name and a diff line;
- primary Add/Selected actions separated from archive/restore.

Long names are never silently lost: `BidiText` adds `TextTrimming="CharacterEllipsis"` and a
tooltip bound to the full value.

## 5. Arabic / English

- Arabic and English both have complete resource dictionaries; `UiStructureTests` fails on a
  missing key or a duplicate key in either language.
- The RTL shell is genuinely mirrored (rail on the right, active indicator on the right, columns
  right-to-left, status bar mirrored).
- Mixed-script content keeps using `DetectDirection` and the existing `BidiText`/`BidiBox`
  converters; stored strings are never reordered.
- `tools/ui-automation-probe.ps1` passes **10/10** steps: paste Arabic, backspace, select-all,
  type Latin over the selection, mixed-script paste, search paste, and **switching Arabic →
  English → Arabic preserves the destination, the typed value and the caret offset**.

The test caught three numbering diagnostic keys (`numbering.missing`, `.duplicates`, `.trailing`)
that were missing from both dictionaries and would have appeared as raw keys in Arabic. They are
now translated.

## 6. Theme, DPI and responsive layout

- Light and dark share the same brush keys; `ThemeService` swaps only the colour dictionary.
- Theme choice is persisted in `AppSettings.Theme`. It never reaches the document pipeline.
- Dark screenshots: `docs/screenshots/phase4/home-dark-en.png`, `names-dark-en.png`,
  `home-ar-dark.png`.
- Captures use a per-monitor DPI-aware tool. The host is 125 %; physical sizes map to XAML sizes:

| Required layout | Physical capture | Result |
|---|---|---|
| 1440 × 900 | 1800 × 1125 | PASS — Home in Arabic |
| 1280 × 720 | 1600 × 900 | PASS — Names; headers legible, long names tooltip |
| 1920 × 1080 at 125 % | 1920 × 1080 | PASS — Documents |
| 150 % scaling | — | **NOT TESTED** — requires a Windows sign-out |
| 100 % scaling | — | **NOT TESTED** — host is 125 % |

The 1280 × 720 Names grid intentionally keeps every column and uses internal horizontal scrolling
when the fixed honorific/selection columns exceed the grid width. The full-name column uses a
tooltip rather than dropping text.

## 7. Accessibility and keyboard

- Every navigation item has a localized accessible name; the two theme choices have accessible
  names; the language buttons expose their text.
- The default `TabControl` template is retained specifically so the selected page stays in the UI
  Automation tree. With the earlier bare `ContentPresenter` template, the page content disappeared
  from UIA — this was caught and fixed.
- Focus is drawn by the control templates (`FocusVisualStyle` removed, visible focus border).
- Radio-group navigation supports the standard arrow-key behaviour.
- **Not tested:** real Arabic IME composition, Narrator/NVDA narration, high-contrast mode, and a
  full keyboard-only traversal of every page. These remain manual checks.

## 8. Tests and build

| Check | Result |
|---|---|
| Build | 0 warnings / 0 errors |
| Tests | **100 / 100** passing (96 Phase 3 + 4 UI structure) |
| Phase 3 tests changed | none |
| Localization completeness | PASS — every referenced key exists in both languages |
| Navigation structure | PASS — 9 destinations, tags 0..8, accessible names |
| UI Automation | 10 / 10 steps |
| Clean clone | PASS at `eb9ac9a` — build 0 warnings / 0 errors, 100/100 tests, all seven tools build, synthetic fixture produces 3 / 10 / 23 |

New tests (`UiStructureTests`):

1. every key exists in both languages with a non-empty value;
2. every key referenced by XAML or code has a translation;
3. all nine destinations exist and are named;
4. no key is defined twice.

## 9. Document-generation safety

Confirmed by `git diff --name-only` before the UI commit: **no file** under
`src/DawatiHub.Documents`, `ReportService`, `DocumentModel`, `LabelStock`, PDF or DOCX rendering was
modified. The 21 `DocumentTests` continue to pass unchanged. Theme and shell changes cannot reach
the canonical document model.

The Documents screen keeps the existing dedicated preview window and the same export calls. It does
not embed a second renderer, reflow the page, or change paper geometry.

## 10. Screenshots

Committed under `docs/screenshots/phase4/` (synthetic data only):

| Before | After |
|---|---|
| `before-home-en.png`, `before-home-ar.png` | `home-en.png`, `home-ar.png` |
| `before-names-en.png`, `before-names-ar.png` | `names-en.png`, `names-ar.png` |
| — | `home-dark-en.png`, `names-dark-en.png`, `home-ar-dark.png` |
| — | `responsive-home-1440x900-ar.png`, `responsive-names-1280x720-en.png`, `responsive-documents-1920x1080-en.png` |

The before images were recaptured from a detached worktree at `67ca01b` with the same DPI-aware
tool, so the comparison is fair. Full captures of every destination in both languages remain
outside Git in `D:\DawatiForensics\working\ui-phase4\final-<page>-<lang>.png`.

## 11. Remaining work and blocked checks

| Item | Status |
|---|---|
| Arabic IME composition | **NOT TESTED** — needs a recorded manual pass |
| Narrator/NVDA narration | **NOT TESTED** |
| 100 % and 150 % Windows scaling | **NOT TESTED** — host is 125 % |
| High-contrast mode | **NOT TESTED** |
| Embedded document preview | **OPEN** — dedicated preview window retained to protect print fidelity |
| Label variant layouts (8 live variants) | **OPEN** — Phase 3 scope, unchanged |
| Blend designer | **FAIL (tooling)** — projects unloaded, see `docs/BLEND-WPF-VERIFICATION.md` |
| Original print comparison | **BLOCKED** — no legacy printout on this machine |
| Owner visual review of DOCX in Word | **PENDING** |

## 12. Reproduce

```powershell
$env:PATH = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:PATH"

dotnet build DawatiHub.sln -v q
dotnet test  DawatiHub.sln -v q

dotnet run --project tools\SyntheticData -- D:\DawatiForensics\working\ui-phase4\synthetic.db --force

# point %LOCALAPPDATA%\DawatiHub\settings.json at the synthetic database, then:
dotnet run --project src\DawatiHub.Desktop

powershell -NoProfile -ExecutionPolicy Bypass -File tools\ui-automation-probe.ps1 `
  -ResultPath D:\DawatiForensics\working\ui-phase4\ui-automation-probe-phase4.json

powershell -NoProfile -ExecutionPolicy Bypass -File tools\capture-window.ps1 `
  -Path D:\DawatiForensics\working\ui-phase4\home.png
```

## 13. Branch and evidence

- Baseline: `67ca01b`.
- UI implementation: `b233e2e`.
- UI structure tests: `9234be4`.
- Synthetic fixture and evidence tooling: `bfb71c2`.
- Final documentation and handover commit: this report's commit.
- Working tree clean; no force-push; no document or database file published.
