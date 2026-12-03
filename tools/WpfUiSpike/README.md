# WPF UI 4.3.0 evaluation spike

**Status:** bounded Phase 4 evaluation only. This project is **not part of `DawatiHub.sln`** and is
never shipped or referenced by the application.

## Purpose

The Phase 4 directive asked for a bounded proof of concept of
[WPF UI (lepoco/wpfui) 4.3.0](https://www.nuget.org/packages/WPF-UI/4.3.0) before choosing the
desktop toolkit. This spike uses the package in a minimal `net10.0-windows` window with:

- `ui:ThemesDictionary Theme="Light"` and `ui:ControlsDictionary`;
- `ui:Button` (primary and secondary), `ui:TextBox`, `ui:ToggleSwitch` and a `DataGrid`;
- a language toggle that sets `FlowDirection` to RTL.

## Result (measured 2026-12-03, Windows 10 22H2 at 125 %)

- The package restores and builds on `net10.0-windows`; licence is **MIT**.
- Secondary controls and RTL mirroring render correctly. The RTL window chrome and content mirror
  as expected when captured with a DPI-aware screenshot (the earlier cropped capture was a capture
  bug, not a toolkit failure).
- With the standard dictionary setup, the `Appearance="Primary"` button rendered with no visible
  label and the `DataGrid` rows were not visible on the light surface. Making these reliable would
  need additional WPF UI theme/accent-manager work that was outside the one-spike budget.
- No attempt was made to combine WPF UI with the existing native resource dictionaries; doing so
  would have introduced two competing UI systems.

## Decision

The application uses the native WPF design system in `src/DawatiHub.Desktop/Resources/Theme/`
instead. The full decision, alternatives and consequences are recorded in
`docs/adr/0005-phase4-ui-toolkit-and-design-system.md`.

Screenshots (outside Git):
`D:\DawatiForensics\working\ui-phase4\wpfui-spike-ltr-dpi.png` and
`...\wpfui-spike-rtl-dpi.png`.

## Run

```powershell
dotnet run --project tools\WpfUiSpike\WpfUiSpike.csproj
```

The package is pinned to 4.3.0. This project is not part of the product build.
