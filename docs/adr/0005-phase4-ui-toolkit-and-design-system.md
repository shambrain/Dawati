# ADR 0005 — Phase 4 UI toolkit and design system

- **Status:** Accepted
- **Date:** 2026-12-03
- **Context:** Phase 4 desktop UI modernization, baseline `67ca01b`
- **Supersedes:** none. Relates to ADR 0001 (WPF desktop shell).

## Context

The Phase 3 shell was a conventional top banner with a nine-tab `TabControl` and default WPF
controls. Phase 4 required a visibly modern desktop application while preserving all workflows,
Arabic/English behaviour, the 96 Phase 3 tests and the document-generation pipeline.

The directive asked for a bounded evaluation of **WPF UI (lepoco/wpfui) 4.3.0** before choosing a
toolkit, and allowed a fallback to native WPF resource dictionaries if the toolkit caused RTL,
compatibility, maintenance, accessibility or deployment problems.

## Evaluation

| Item | Result |
|---|---|
| Package | `WPF-UI` **4.3.0** |
| Licence | **MIT** (`<license type="expression">MIT</license>`) |
| Target support | `net10.0-windows7.0` dependency group present |
| Dependency | `WPF-UI.Abstractions` 4.3.0 |
| Environment | Windows 10 22H2, .NET 10, 125 % scaling |
| Spike | `tools/WpfUiSpike` (not in `DawatiHub.sln`, not shipped) |

Observed in the spike with `ThemesDictionary Theme="Light"` + `ControlsDictionary`:

- the package restores and builds; RTL mirroring of the shell and controls works;
- the `Appearance="Primary"` button rendered without a visible label;
- `DataGrid` rows were not visible on the light surface.

The earlier "broken RTL window chrome" observation was a **DPI-unaware screenshot artifact**, not a
toolkit failure. It is corrected here. The two rendering problems above are real in the spike and
would require additional theme/accent-manager work to resolve. That work was outside the one-spike
budget, and combining WPF UI with the existing native dictionaries would introduce two competing
UI systems.

## Decision

Use a **native WPF design system** in `src/DawatiHub.Desktop/Resources/Theme/`:

- `Tokens.xaml` — spacing, radii, typography, control heights;
- `Light.xaml` / `Dark.xaml` — the same brush keys for both themes;
- `Controls.xaml` — buttons, inputs, combo boxes, check boxes, data grids, cards, tooltips;
- `Navigation.xaml` — the navigation rail item and group styles.

Keep the existing WPF/.NET 10 architecture and the default `TabControl` template (with empty
`TabItem` headers) so the selected page remains in the UI Automation tree. Use Segoe MDL2 Assets
for the single icon system. Do not add a second UI library.

## Consequences

**Positive**

- Full control of RTL: the navigation rail, active indicator, icons, column order and focus order
  mirror together with `FlowDirection`.
- No extra runtime dependency, no NuGet supply-chain surface, no additional theme manager.
- Light and dark themes share one token contract; the theme swap touches no document code.
- Predictable automation: every destination is a named `RadioButton`, and the selected page is
  exposed to screen readers and UI tests.
- The 96 Phase 3 tests and all document-generation code are untouched.

**Negative**

- More custom XAML to maintain than a toolkit-provided control set.
- No Fluent `NavigationView` transition/animation; the rail is simpler by design.
- The toolkit's later versions may solve the spike's rendering issues; this decision can be
  revisited with a new bounded spike and a new ADR.

## Evidence

- Spike: `tools/WpfUiSpike/README.md`, screenshots outside Git at
  `D:\DawatiForensics\working\ui-phase4\wpfui-spike-*-dpi.png`.
- Implementation: `src/DawatiHub.Desktop/Resources/Theme/`, `MainWindow.xaml`.
- Visual: `docs/screenshots/phase4/` (synthetic data only).
- Tests: `UiStructureTests`, 100/100 passing.
