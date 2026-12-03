# Phase 4 — DawatiHub Modern Desktop UI

**Status:** Next implementation phase  
**Baseline:** `67ca01bb158d95360956b6ea7ec7284df4903159`  
**Product:** DawatiHub by Deveg  
**Primary objective:** deliver a visibly modern, professional, easy-to-use Windows desktop interface without weakening legacy behaviour, Arabic/English correctness, data safety or print fidelity.

This is an execution directive, not a request for another planning-only report. Start by inspecting the current solution and then implement the UI in small, reversible increments.

---

## 1. Why this phase exists

The current UI is a functional implementation baseline, not the final modernized application.

Inspection of the published `src/DawatiHub.Desktop/MainWindow.xaml` shows:
- a conventional top banner;
- a nine-destination `TabControl`;
- a single large XAML window (553 lines at the Phase 3 baseline);
- simple `Border` card styling;
- forms composed primarily with `WrapPanel`;
- standard WPF buttons, text boxes, combo boxes and DataGrids;
- a large code-behind file carrying multiple screen workflows.

The functionality and forensic work must be preserved, but the presentation now needs a substantial upgrade. A colour change or rounded buttons alone does not satisfy this phase.

## 2. Non-negotiable constraints

1. **Keep WPF and .NET 10.** ADR 0001 selected WPF on `net10.0-windows`. Do not switch to Avalonia, WinUI 3, Electron, MAUI, a web app or another UI framework.
2. **Keep one Visual Studio installation.** Use the existing Visual Studio installation and WPF/XAML tooling. Blend 18.12 was tested but left all seven projects unloaded; do not block work on Blend. Use Visual Studio's XAML editor/designer where available.
3. **Preserve all functionality.** No tab, control, event handler, workflow, validation, keyboard action, database operation, report or export may disappear during the redesign.
4. **Do not touch the legacy application or original databases.** Use synthetic test data and the established isolated evidence workflow only.
5. **Do not change data semantics.** No name rewriting, normalization of stored values, automatic deduplication, silent serial changes or migration changes as part of UI work.
6. **Do not change print output.** Keep `DawatiHub.Documents`, `ReportService`, `DocumentModel`, page geometry, label stock definitions, PDF and DOCX renderers unchanged unless a separate, independently tested defect requires a narrowly scoped correction. UI preview changes must not reflow or rewrite the document.
7. **Keep RTL and LTR correct.** Arabic and English are first-class modes, and mixed-script values must remain correct regardless of the active UI language.
8. **Do not weaken or delete the Phase 3 tests.** The existing 96 test cases are the baseline. Every change must preserve them.
9. Work on a feature branch from the published Phase 3 baseline. Never reset, clean, force-push or overwrite user work. Use ordinary commits and fast-forward publication.
10. Do not publish real names, personal records, private screenshots, database files, exports or credentials.

## 3. Design direction

Create a polished, calm, contemporary Windows business application. The product should feel purpose-built for office operators, not like a generic admin template or a webpage placed inside a desktop window.

Use Microsoft's current Fluent design guidance as the visual reference:
- clear page hierarchy and predictable navigation;
- consistent spacing and alignment;
- purposeful typography;
- restrained surfaces and elevation;
- meaningful iconography;
- visible interaction and focus states;
- accessible usability and reduced cognitive load.

Avoid:
- excessive gradients, glass effects, blur, acrylic or decorative animation;
- bright, saturated surfaces everywhere;
- unnecessary dashboards and charts;
- icon-only commands without accessible labels;
- very dense forms and tiny text;
- generic neon/AI dashboard styling;
- changing the printed-document appearance to match the new screen theme.

Use the Deveg logo in the shell. Inspect the committed logo asset and derive a restrained brand accent from it; do not invent a new logo or arbitrarily recolour the brand.

## 4. Toolkit research and bounded proof of concept

The first candidate to test is **WPF UI (lepoco/wpfui) 4.3.0**:
- it is a WPF-specific Fluent-style toolkit;
- the project declares an MIT licence;
- 4.1.0 introduced .NET 10 support;
- 4.3.0 is the latest stable version located during the Phase 4 research check;
- its release history includes fixes relevant to RTL scrolling and navigation/control behaviour.

References:
- WPF UI repository: https://github.com/lepoco/wpfui
- WPF UI 4.3.0 release: https://github.com/lepoco/wpfui/releases
- NuGet package: https://www.nuget.org/packages/WPF-UI/4.3.0
- Microsoft Fluent design guidance: https://learn.microsoft.com/windows/apps/design/
- Microsoft WPF bidirectional text guidance: https://learn.microsoft.com/dotnet/desktop/wpf/advanced/bidirectional-features-in-wpf-overview

Do not add the toolkit blindly. First:
1. Read the current 4.3.0 documentation, samples, licence and release notes.
2. Inspect the current project's target framework and package dependency graph.
3. Build an isolated UI proof of concept using the actual `DawatiHub.Desktop` project.
4. Test a `NavigationView`, a styled form, a DataGrid and dialog/notification controls in both LTR and RTL.
5. Run it on the available Windows 10 Pro 22H2 environment and check fallback behaviour without Windows 11-only window materials.
6. Confirm keyboard navigation, automation names, focus indicators, high DPI and theme switching.

If WPF UI causes RTL, compatibility, maintenance, accessibility or deployment problems, fall back to well-designed native WPF resource dictionaries and controls. Do not introduce two competing UI libraries. Do not spend more than one bounded spike comparing toolkits. Record the choice in an ADR and proceed.

Do not make Mica/Acrylic or any Windows 11-only effect a functional dependency. The application must remain legible and usable on the existing Windows 10 environment.

## 5. Target shell and navigation

Replace the current nine-tab presentation with a clear application shell. Use a left navigation rail/sidebar in English and a correctly mirrored right navigation rail/sidebar in Arabic.

Suggested structure, preserving all nine current destinations:

- **Overview**
  - Home / dashboard
- **Directory**
  - Categories
  - Families
  - Names
- **Preparation**
  - Selection
  - Numbering
- **Documents**
  - Document generation and preview
- **Data protection**
  - Backups
- **Preferences**
  - Settings

The exact group labels should be professionally localized. Do not invent a new business concept such as event/year/collection unless the recovered business model supports it.

The shell should include:
- Deveg/DawatiHub identity and restrained logo treatment;
- current page title and a short contextual description;
- persistent Arabic/English language switch;
- a clear current database/status indicator;
- a user-friendly navigation area with active-page indication;
- a predictable content region;
- status/feedback area that does not compete with the main work.

The sidebar must mirror naturally for Arabic. Ensure that icons, chevrons, expand/collapse controls, selected states, separators and navigation focus order are also correct in RTL. Do not simply right-align the text while leaving the layout in LTR.

Preserve the user's current page, selections, filter state and unsaved form data when switching language. Do not clear or reload forms merely to change direction.

## 6. Screen design requirements

### Home / overview

Replace the plain summary page with a useful operational home:
- four clear summary metrics: categories, families, names, selected names;
- prominent shortcuts to the most common tasks;
- recent activity with readable timestamps and localized action names;
- database health and backup status;
- a useful empty state when no data is available.

Avoid oversized dashboard cards that consume space without helping operators.

### Categories and families

- Use a consistent page header, search/filter row, primary action and data table.
- Present create/edit forms in a clean panel, dialog or right-side details area where it improves focus.
- Show category/family relationships and record counts clearly.
- Keep archive/restore actions visually distinct from ordinary editing.
- Preserve impact previews and existing safe-archive restrictions.

### Names

This is a primary working screen and deserves the most attention:
- prominent, responsive name search;
- category and family context always visible;
- clean name-entry/edit form with the existing name parts and honorific fields;
- clear separation between source fields and composed full name;
- comfortable DataGrid row height and column spacing;
- selection, edit, archive and restore affordances that are easy to understand;
- record count and selected count;
- no truncation of long Arabic or English names without an appropriate tooltip/details view.

Preserve the exact existing name-composition and selection rules.

### Selection and numbering

- Make the workflow understandable in a clear sequence.
- Show the selected category/family and current counts.
- Explain serial range selection in plain language.
- Keep renumber preview, impact and confirmation prominent before applying changes.
- Preserve undo and audit behaviour.
- Never make a high-impact serial change a one-click action.

### Documents

- Present report type, applicable category/family, label stock/layout and output format as a clear sequence.
- Make PDF and editable Word choices unmistakable.
- Keep a large, proportional, fixed-page preview area.
- Provide page navigation, zoom and print settings without changing document geometry.
- Display warnings when the selected label variant or paper size is unresolved.
- Keep the print preview faithful to the canonical document; the screen theme must never bleed into the printed report.

### Backups and settings

- Make backup health, last successful backup and restore verification understandable.
- Keep restore behind a clear impact summary and confirmation.
- Group settings into language, appearance/accessibility, data location and diagnostics.
- Add theme choice (System / Light / Dark) only if implemented consistently.
- Add comfortable/compact density and readable scaling options if they can be tested.
- Keep advanced and technical settings out of the everyday operator path.

## 7. Design system and XAML architecture

Create shared resource dictionaries rather than repeating local values.

Suggested structure (adapt to the existing project conventions):

```
src/DawatiHub.Desktop/
  Resources/
    Themes/
      Colors.xaml
      Light.xaml
      Dark.xaml
    Styles/
      Typography.xaml
      Spacing.xaml
      Buttons.xaml
      Inputs.xaml
      DataGrid.xaml
      Cards.xaml
      Navigation.xaml
  Views/
    Shell/
    Pages/
      HomePage.xaml
      CategoriesPage.xaml
      FamiliesPage.xaml
      NamesPage.xaml
      SelectionPage.xaml
      NumberingPage.xaml
      DocumentsPage.xaml
      BackupsPage.xaml
      SettingsPage.xaml
```

Use a consistent token system for:
- window background;
- primary and secondary surfaces;
- borders and separators;
- primary, secondary and muted text;
- brand accent;
- success, warning and error states;
- spacing scale;
- corner radius;
- typography scale;
- standard control heights;
- data-grid row density.

Prefer a restrained neutral surface with one meaningful brand accent. Maintain adequate contrast. At minimum verify WCAG AA text contrast: 4.5:1 for normal text and 3:1 for large text and meaningful non-text UI boundaries.

Use one coherent icon system (Fluent System Icons if supported by the selected toolkit). Do not use emoji as navigation icons.

Extract the current page content into focused UserControls/pages incrementally. Do not rewrite the entire 42 KB code-behind or convert the whole project to a new MVVM architecture in one risky operation. Preserve existing service calls, event behaviour and validation; move one page at a time and test it before proceeding.

## 8. Arabic/English and accessibility requirements

Arabic is not a skin applied after English. Both languages must receive a complete, intentional layout.

For every screen:
- Arabic: right-to-left layout, right-side navigation, natural Arabic reading order and appropriate alignment.
- English: left-to-right layout and left-side navigation.
- Mixed content: each data field follows its own content direction where appropriate.
- Numbers, serials, dates, identifiers and punctuation must remain in their correct visual grouping.
- switching language must preserve page, search text, selected records, scroll position where practical, focus and unsaved form state.

Continue using WPF's native bidirectional text features. Do not reverse strings, store visual-order text or treat whole-field direction detection as a complete solution for complex mixed-script runs.

Verify:
- keyboard-only operation on every page;
- visible focus indicators;
- tab order follows the visual reading order in both languages;
- accessible names for icon buttons and navigation items;
- screen-reader descriptions for status, counts, dialogs, errors and progress;
- actual Arabic IME composition, caret movement, backspace/delete and clipboard;
- high contrast and Windows text scaling;
- tooltips and help are localized.

Do not claim full accessibility based on the presence of AutomationProperties on the window and tabs alone.

## 9. Responsive and visual acceptance matrix

Capture before-and-after screenshots using **synthetic data only**. Keep any real-data screenshots in the protected local forensic workspace, outside Git.

Verify both Arabic and English at:
- 1440 × 900, 100% scaling;
- 1280 × 720, 100% scaling;
- 1920 × 1080, 125% scaling;
- a 150% scaling test.

Verify:
- maximized and normal windows;
- long names and long family/category labels;
- empty and populated tables;
- validation errors;
- disabled and busy states;
- light and dark themes if both are implemented;
- navigation expansion/collapse;
- dialogs and notifications;
- no clipped text, overlapping controls or unintended horizontal scrolling.

Provide genuine running-application screenshots. XAML markup screenshots, mockups or a static concept image do not count as implementation evidence.

## 10. Implementation sequence — do the work

1. Verify local branch is based on published Phase 3 commit `67ca01b`; preserve the clean baseline.
2. Build and run the current application and capture baseline screenshots in both languages.
3. Inspect all existing navigation destinations, handlers, service calls and tests.
4. Complete the bounded WPF UI toolkit proof of concept and choose one approach.
5. Implement the shared shell, navigation, typography, colours, spacing and global controls.
6. Extract and modernize the home page.
7. Modernize Categories and Families.
8. Modernize Names carefully; protect data-entry and bidi behaviour.
9. Modernize Selection and Numbering.
10. Modernize Documents without altering print generation or page geometry.
11. Modernize Backups and Settings.
12. Complete Arabic/English, keyboard, accessibility, DPI and regression checks.
13. Run build and all existing plus new tests from a clean clone.
14. Commit each meaningful increment and regenerate the handover bundle.

Do not stop after writing a design specification. Implement and run the application. If something cannot be verified on the available OS, report it as blocked; do not simulate a pass.

## 11. Release gates for Phase 4

Phase 4 is complete only when all are true:

- The application has a clearly modernized desktop shell, not the old TabControl presentation.
- All nine existing destinations remain available and fully functional.
- The shared design system is applied consistently.
- The main Names workflow is demonstrably improved.
- Arabic and English layouts are intentionally mirrored and visually reviewed.
- Mixed-direction fields, keyboard and selection behaviour have no regression.
- No data, business-rule or print-generation regression is introduced.
- The application passes all 96 existing tests plus the new UI/regression tests.
- UI screenshots prove the actual running result at the required resolutions and language modes.
- The result is reviewed against the design requirements and known accessibility gaps.
- Documentation, test evidence, commits and handover bundle are updated.

A different colour palette, rounded corners or a modern icon pack alone does not pass this phase.

## 12. Required final report

Report:
- actual before/after screenshots and locations;
- toolkit decision, exact version, licence and POC results;
- navigation and page architecture changes;
- each of the nine destinations and its preserved behaviours;
- Arabic/English and mixed-script test results;
- keyboard, accessibility, DPI and theme results;
- tests before/after, failures and blocked checks;
- confirmation that document-generation files and original data were not changed;
- branch, HEAD, working tree, commits and verified bundle hash;
- remaining Phase 4 work and the next release-critical non-UI gates.

**Guiding principle:** modernize the application that operators use every day, while keeping the data and printed documents they rely on faithful to the proven legacy system.
