# Phase 4.1 — top navigation refinement

**Baseline:** Phase 4 HEAD `73a85b9`
**Branch:** `work/phase4-modern-ui`
**Result:** the permanent side rail was replaced by a compact horizontal top bar with contextual
sub-navigation. All nine destinations, handlers, services, themes, RTL behaviour and 100 tests are
preserved.

---

## 1. Why the shell changed

The Phase 4 rail was a full-height left/right column. The operator's stated preference is the
original application's more direct, top-oriented working arrangement, modernized rather than
restored as nine old-looking tabs. The research supports that choice:

- Microsoft *Navigation basics* — a horizontal bar is appropriate when the destinations should
  stay visible and the content needs the full window width.
- Microsoft *NavigationView* — keeps a small, flat top-level structure and moves related views
  into an in-page selector.
- NN/g *Tabs, Used Right* — tab-like controls work when the labels are short, the set is stable
  and the selected state is obvious.
- NN/g *Recognition and Recall* — keeping destinations visible is better than hiding them behind
  a menu.

A permanent rail consumes 272 DIPs of working width on every screen, which is especially costly
for the Names master-detail workspace. The top bar gives that width back to the grid and editor.

## 2. Structure

Five primary areas, with all nine original destinations preserved:

| Primary area | Destination pages |
|---|---|
| **Overview** | Home |
| **Records** | Categories, Families, Names |
| **Preparation** | Selection, Numbering |
| **Documents** | Documents |
| **System** | Backups, Settings |

- Overview, Documents and the two single-page areas have no contextual selector.
- Records shows a small **Categories / Families / Names** pill bar under the page heading.
- Preparation shows **Selection / Numbering**.
- System shows **Backups / Settings**.
- The contextual selector is part of the page header, not a second sidebar and not a dropdown.
- Each area remembers its last page. Clicking Records returns to the last Records page.

## 3. Top-bar design

- One permanent **56-DIP** horizontal row above the content.
- Deveg logo and DawatiHub identity at the reading start; the redundant tagline was removed.
- Five primary destinations with Fluent/MDL2 icons and localized labels.
- Selected state: brand-soft surface, a 3-DIP underline and a stronger label weight.
- Language switch, light/dark theme toggle and the current database chip stay in the same top
  chrome; they never push navigation items into a hamburger or overflow menu.
- No close buttons, drag reordering or browser-style document tabs.
- The top bar is a real navigation control (`RadioButton` group), not clickable text.

### 3a. Compactness revision (operator review)

The first Phase 4.1 capture still had a tall header (title above description, 28-DIP page padding,
20-DIP card padding), which left a large empty band above the working content. The operator asked
for a flatter, more compact, clearer layout. The shell was tightened without removing information:

| Element | Before | After |
|---|---|---|
| Top bar height | 64 DIP | **56 DIP** |
| Brand | logo + title + tagline | logo + title |
| Page header | title row + description row + sub-nav | **title and description on one row**, sub-nav below |
| Header padding | 28 / 18 / 28 / 10 | **20 / 10 / 20 / 6** |
| Page padding | 28 / 22 / 28 / 22 | **20 / 10 / 20 / 12** |
| Card padding | 20 | **16** |
| Sub-nav gap | 14 | **6** |
| Page title / description | 25 / 14 pt | **22 / 12.5 pt** |

The Names screenshot before this revision started its search card around y = 311; the compact
version starts it around y = 230 at the same 1440 × 900 layout. No destination, field or action was
removed. The minimum-width 1120 × 720 capture still shows all five primary destinations and the
utilities without clipping.

The Documents page also gained the recovered label-stock and label-design selectors. The custom
ComboBox template was corrected to honour `DisplayMemberPath` and to give the selected value its
own content direction, so stock/design names are readable in Arabic instead of showing type names.

## 4. Arabic / English

- In Arabic the whole top bar mirrors: brand on the right, Overview at the right end of the
  primary group, System at the left, utilities on the left.
- The contextual selector mirrors as well: Categories is rightmost in Records, then Families,
  then Names.
- The selected underline and accent bar are symmetric, so they remain correct when mirrored.
- Stored strings are never reversed; the page content still uses the Phase 4 `BidiText`/`BidiBox`
  content-aware direction.
- Switching language preserves the active destination, the contextual page, typed text, search
  filters and caret. This is measured by the UI Automation probe.

## 5. Implementation notes

- `MainWindow.xaml` now uses a four-row root: top bar, page header, content, status bar.
- The existing `TabControl` with empty `TabItem` headers remains the page host, so every control
  name, handler, binding and service call is untouched and the selected page stays in the UI
  Automation tree.
- `Resources/Theme/Navigation.xaml` adds `TopNavItem`, `TopNavIcon` and `SubNavItem`.
- `MainWindow.xaml.cs` adds:
  - `PrimaryNav_Checked` / `SubNav_Checked` with a re-entrancy guard;
  - `_lastPageByArea` so each area remembers its page;
  - `SyncNavigation` and `ShowSubNavigation`;
  - `ThemeToggle_Click` for the top-bar theme utility.
- The old `SidebarBorder` border-thickness adaptation was removed; the top bar has a bottom border
  that is correct in both directions.
- The Settings stack is centered so it does not sit against one edge at narrow widths.

## 6. Verification

### Build and tests

```
dotnet build DawatiHub.sln  -> 0 warnings, 0 errors
dotnet test  DawatiHub.sln  -> 100 passed, 0 failed, 0 skipped
```

Clean clone at `1a81e80`: build 0 warnings / 0 errors, 100/100 tests, and all seven non-shipping
tools build.

The Phase 5 branch adds two label-design tests (recovered fonts), so the current suite is **102**
tests; the 100 Phase 4.1 tests are unchanged.

The 100-test suite is unchanged. `UiStructureTests` was updated for the new structure:

- 5 primary `PrimaryNav` items with area tags and accessible names;
- 7 contextual `SubNav` items with page tags and accessible names;
- 9 destination `TabItem`s; the sub tags plus Home and Documents cover pages 0..8;
- a `SubNavBar` exists;
- both language dictionaries remain complete and duplicate-free.

### Navigation probe

`tools/navigation-probe.ps1` selects every destination and compares the page title with the
navigation item's own accessible label.

| Run | Result |
|---|---|
| English | **10 / 10 PASS** — nine destinations + primary visual order |
| Arabic | **10 / 10 PASS** — nine destinations + mirrored visual order |

### UI Automation

`tools/ui-automation-probe.ps1`: **11 / 11 PASS**, including:

- Records area → Names destination;
- paste Arabic, backspace, select-all, Latin replacement, mixed-script paste, search paste;
- navigate to Preparation and back to Records/Names — unsaved typed values survive;
- switch to Arabic and back — destination, text and caret offset survive.

### Keyboard focus order

Measured on the running app with `SendKeys` and UI Automation focus:

| Mode | Sequence |
|---|---|
| English | `NavOverview → NavRecords → NavPreparation → NavDocuments → NavSystem → LanguageArabicButton → LanguageEnglishButton` |
| Arabic | `NavOverview → (Left) NavRecords → Tab NavPreparation → Tab NavNames…`; primary group then language buttons |
| Contextual, both modes | `NavCategories → NavFamilies → NavNames` (and the Preparation/System equivalents) |

The logical tab order follows the same reading order as the mirrored visual layout.

### Screenshots

Committed in `docs/screenshots/phase4.1/` (synthetic data only):

- Home at 1440 × 900 in English and Arabic;
- Categories at 1440 × 900 (Records contextual selector);
- Names at 1280 × 720;
- Selection at 1920 × 1080 (Preparation selector);
- Settings at the minimum 1120 × 720 (System selector);
- Backups at 1440 × 900.

The 1120 × 720 capture proves all five primary destinations and the utilities fit without
clipping or an overflow menu.

## 7. What remains

- 100 % and 150 % Windows scaling and high-contrast mode are still **NOT TESTED** (the host is
  125 %; changing it needs a sign-out).
- Arabic IME composition and Narrator/NVDA narration remain **manual**.
- The phase-5 print work is separate and must not be inferred from this navigation pass.

## 8. Reproduce

```powershell
$env:PATH = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:PATH"
dotnet build DawatiHub.sln
dotnet test  DawatiHub.sln

# with the app running against the synthetic fixture:
powershell -NoProfile -ExecutionPolicy Bypass -File tools\navigation-probe.ps1 `
  -ResultPath D:\DawatiForensics\working\ui-phase4\navigation-probe-en.json
powershell -NoProfile -ExecutionPolicy Bypass -File tools\ui-automation-probe.ps1 `
  -ResultPath D:\DawatiForensics\working\ui-phase4\ui-automation-probe-phase4.1.json
```
