# Test and evidence record (DawatiHub)

Recorded 2026-12-03 on the operator's Windows 10 Pro 19045 machine, 64-bit, no administrator
rights. Everything below was executed, not inferred. Where something was not executed it says
**NOT TESTED**.

## Environment

| Item | Value |
|---|---|
| .NET SDK | 10.0.404 (`C:\Users\User\AppData\Local\Microsoft\dotnet`) |
| Target frameworks | `net10.0` (libraries), `net10.0-windows` (desktop) |
| SQLite provider | `Microsoft.Data.Sqlite` 10.0.15 |
| WordprocessingML | `DocumentFormat.OpenXml` 3.5.1 |
| WebView2 | `Microsoft.Web.WebView2` 1.0.4370.26 |
| Test framework | xUnit 2.9.3 + `Microsoft.NET.Test.Sdk` 18.12.0 |
| PDF engine | Microsoft Edge 158.0.4370.45 (headless `--print-to-pdf`) |
| Legacy engine (read-only use) | SQL Anywhere 5.5.03 Build #1666, 32-bit ODBC `wod50t.dll` |

## Build

```
dotnet build DawatiHub.sln
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

The current tree was cloned from the local repository into a clean temporary directory
(`D:\DawatiForensics\working\clean-clone-phase5-mainlist-final`) at commit `8379f12` and built and
tested there: `Build succeeded, 0 warnings, 0 errors`, and `118/118` tests passed. All nine
non-shipping tools (`PblInventory`, `DwSpec`, `ObjectDisposition`, `PdfDiagnostics`, `PdfExtract`,
`SyntheticData`, `WpfUiSpike`, `PrintCatalogue`, `MainListFixture`) built with 0 errors.
`ObjectDisposition` regenerated `docs/PB-OBJECT-DISPOSITION.csv` byte-identically
(SHA-256 `87B626E6…4AEC2D`), `PrintCatalogue` regenerated both catalogue files byte-identically
(JSON `392BFA30…E8837C`), and `MainListFixture` produced the expected 1 category / 5 families /
54 selected names with the documented 8-page export. This proves the committed tree is
self-contained and that nothing required is untracked.

The earlier Phase 3 check caught a real gap: the first clean-clone run failed because
`tools/ObjectDisposition/disposition-rules.csv` was excluded by the global `*.csv` ignore rule.
The exception was added and the rules committed (`66f31e5`) before the successful runs. The
handover bundle is regenerated at the phase tip and verified with `git bundle verify`.

## Automated tests

```
dotnet test DawatiHub.sln
Passed!  - Failed: 0, Passed: 118, Skipped: 0, Total: 118
```

118 test cases, all passing, no skips, ~7 s. They run against synthetic fixtures and temporary
files only — no real record is used by the suite.

Test methods by class: `DomainTests` 15 (two theories; 29 inline cases, 25 of them direction
cases), `StoreTests` 16, `ImporterTests` 5, `DocumentTests` 39, `LegacyInventoryTests` 12,
`UiStructureTests` 4. That is 91 methods and 118 cases once the inline theory data is counted.

`LegacyInventoryTests` embeds `docs/PB-OBJECT-INVENTORY.csv`, `docs/PB-OBJECT-DISPOSITION.csv`
and `docs/PB-DATAWINDOW-SPEC.json` and asserts:

- all 297 inventory rows have exactly one disposition; 103 root / 91 backup / 103 newmariiage;
  51 stems;
- `BLOCKED-OWNER` is the two dead-code windows and their DataWindows plus `dw_labelx2`/`w_label3`;
  the OPEN set is empty;
- every print DataWindow declares A4 (paper 9) except the absolute 5267 stock;
- the envelope is the sole portrait report;
- recovered margins equal `PageSetup.Legacy*` in millimetres;
- the main list still groups by family with `newpage=yes` and keeps its band heights;
- the 5267 block is 5.5 × 1.0 in and the label retrieve keeps the five-space honourific line;
- Arabic objects keep charset 178 / `Arial (Arabic)`;
- every recovered detail object's `x + width` fits inside its declared content box (in the
  object's own units), so a recovered column position cannot be silently dropped or overflow;
- the index table (222 mm) fits the recovered content width (284.05 mm), and the fixed main-list
  objects stay inside the 289.13 mm content width and the A4 sheet;
- every print report has recovered detail objects with non-null `x`/`width`, and the main list
  still carries `subcatg_sn`, `name_full_name`, `subcatg_intro_by`, `subcatg_recom_by`.

### What the suite proves

**Domain (`DomainTests`, 15 methods)**
- Arabic search folding for alef/hamza, ta marbuta, alef maqsura, diacritics, tatweel; Latin and
  mixed text untouched; source string never mutated.
- `ComposeFullName` reproduces `trim(name_1) + " " + … + trim(name_5)` exactly, including
  interior double spaces when a middle part is empty.
- `ComposePrintLine` keeps the **five literal spaces** before the honourific suffix.
- `CompareFullName` reports a mismatch without choosing a winner.
- Serial validation: `0`, `-1`, `NaN` rejected; `1.5` rejected as non-integral; positive whole
  accepted.
- Numbering diagnostics report interior gaps, duplicates, a trailing gap caused by duplicates,
  and non-positive/non-integral values without looping.
- Renumber plan is deterministic `1..N` in current serial order.
- `FormatSerial` has no trailing `.0`.
- `DetectDirection` implements UAX#9 P2/P3 over 25 cases (Arabic, Latin, mixed, digits-only,
  Arabic-Indic digits, date, tatweel, presentation form, combining mark, leading whitespace,
  Hebrew, emoji, empty) and never mutates the input.

**Store (`StoreTests`, 15)**
- Category/family/name round trip with exact Arabic strings (including trailing spaces).
- Duplicate category code, duplicate family code in one category, duplicate `full_name` in one
  family rejected; the same `full_name` in another family allowed (matches the legacy PK).
- Family archive refused while names exist and never cascades; succeeds after names archived.
- Category archive keeps every family and name row.
- Family selection selects exactly that family; range selection inclusive and category-scoped.
- Renumber preview → apply → undo restores the exact previous serials; stale undo refused.
- Search matches through the normalised key but returns the original text.
- Audit records operations without storing record contents.
- `integrity_check` passes on a new database.
- Backup is checksummed, verified and restorable; backup list detects a mismatching checksum.

**Importer (`ImporterTests`, 5)**
- CSV parser handles `dbunload` double-quote quoting, escaped quotes, embedded commas and
  backslash escapes, and preserves spaces inside quotes.
- Import preserves exact strings, dates and the `mark` flag and stages every source row.
- Import is idempotent: second run inserts 0 rows, skips all, totals unchanged.
- Legacy date parser accepts the unload form and ISO dates.
- The `import.complete` audit entry records counts and no names.

**Documents (`DocumentTests`, 39)**
- HTML contains `dir="rtl"`, `unicode-bidi: plaintext`, physical mm page size, the logical
  Arabic string and no bidi control characters; content is HTML-escaped.
- A landscape page is emitted as `size: 297mm 210mm` with the recovered
  `padding:2.44mm 2.79mm 2.44mm 5.08mm` (top / right / bottom / left).
- `Legacy_report_margins_keep_the_recovered_left_right_top_bottom_order` pins all three legacy
  page setups against the recovered L/R/T/B values, so the earlier transposition cannot return.
- DOCX contains `BiDi`, `BiDiVisual`, `RightToLeftText`, `w:pgSz` 11906 × 16838 twips (A4), the
  exact logical Arabic string, and a landscape section for the main list.
- The main list is a fixed-coordinate `FixedPagesBlock`, not a flowing table:
  - the embedded recovered spec pins units, paper, margins, 212/380/124/88 bands, grouping,
    retrieve order, the 2679-unit design width and the title/name/number object geometry;
  - every object is placed at its millimetre coordinate (title 121.531/13.664/151.958/10.361,
    first name 6.051/66.763/250.601/12.088, footer 6.591/198.494); the two recovered header.1
    rules are at left 5.08 mm, top 25.050 / 65.630 mm, width 289.13 mm, 0.54 mm thick; the six
    row-1 group-header cells carry a 0.2 mm box (`border="2"` in the recovered source);
  - the title is 16 pt Arial (Arabic) bold, the group/detail text 14 pt Simplified Arabic bold,
    the number 12 pt Arial bold and the footer 10 pt Arial (Arabic) bold;
  - 9 names fit the first page and 12 fit each continuation page; a 30-name family is 9/12/9
    with the group header only on its first page and numbers 1–30 continuous across the family;
  - 5,001 names produce 5,001 detail rows, 5,001 distinct numbers and 417 pages through both the
    pure layout builder and a real SQLite store with a paged read;
  - every item is inside the A4 sheet and above the footer; an overlong name produces a warning
    instead of dropping its record;
  - the HTML has one `fixed-page` per page, physical `left/top/width/height`, `white-space: pre`
    and `dir="auto"`; the DOCX has page-anchored `framePr` for every object, exact page size and
    page breaks;
  - the Edge export is a true A4 landscape page (`/MediaBox` 841.89 × 595.28 pt) with 3 pages for
    the 22-name synthetic case.
- An empty main list remains an explicit heading + message.
- Missing-number report lists interior gaps and a trailing gap caused by duplicates.
- Label report uses the exact 5267 geometry (139.7 × 25.4 mm, 6 rows × 1 column) and is anchored
  to the physical page edge so Arabic and English print at the same position.
- Label and envelope reports emit the legacy single print line
  `trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)`, including the five literal
  spaces, instead of splitting the trailing honorific onto a second line.
- The 5267 label sheet paginates six cells per page (7 selected names → 6 + 1).
- The live one-line label designs carry the recovered fonts: Monotype Koufi 20 pt for 5267, MCS
  Arafat 24 pt for 1x7/2, Simplified Arabic 23 pt for 2new. The HTML `font-family`/`font-size` and
  the DOCX run fonts/sizes are asserted; `dw_labelx2` is deliberately not offered.
- All **97** legacy label stocks decode from `pblab60.ini` (20 exact A4, 39 exact Letter,
  36 continuous, 2 defective A4); every preset fits its declared sheet; the two defective stocks
  are never offered; the 5267 stock's own 4 × 20 grid and the legacy 6 × 1 block are both kept.
- The real PDF is produced by Edge, starts with `%PDF`, and its `/MediaBox` is within 1.5 pt of
  595.28 × 841.89 pt (= 210 × 297 mm), i.e. a true A4 page and not Letter.
- The PDF text layer is measured and found to use Arabic presentation forms — a documented
  limitation pinned by a test so an improvement is noticed (`docs/PDF-ENGINE-DECISION.md`).

### Synthetic main-list print fixture

`tools/MainListFixture` creates a disposable database with five invented families: 3, 9, 10, 30
and 2 names. The export pipeline produced **8 pages** (1 + 1 + 3 + 2 + 1) in both Edge PDF and
Microsoft Word 2021's DOCX→PDF export. The 30-name family shows 9 / 12 / 9 rows with continuous
numbers 1–30 and the group header only on its first page. Edge's PDF embeds
`AAAAAA+Arial-BoldMT` and `BAAAAA+SimplifiedArabic-Bold`; Word's PDF embeds `Arial-BoldMT` and
`SimplifiedArabic-Bold` and maps **73 base Arabic** code points with **0 presentation forms**.
See `docs/MAIN-FAMILY-LIST-REPLICATION.md`.

**UI structure (`UiStructureTests`, 4)**
- Every localization key exists in both languages with a non-empty value; every key referenced by
  XAML or code has a translation; no key is defined twice.
- The five primary areas and seven contextual items cover all nine destinations, and every item has
  a localized accessible name.
- This suite caught three numbering diagnostic keys that were missing from both dictionaries.

## Real-data migration

Source: sealed, read-only copy of `MARRIAGE.DB`
(`v10-5414912-ccc0602dcb4b.DB`, SHA-256 `ccc0602d…d123`), unloaded with `dbunload` to UTF-8 CSV.

```
DawatiHub.Migration import  --catg catg.csv --subcatg subcatg.csv --name name.csv …
  source rows        categories=4 families=797 names=14342
  inserted           categories=4 families=797 names=14342
  integrity          OK (integrity_check=ok; foreign_key_violations=0)

DawatiHub.Migration import  (second run)
  inserted           categories=0 families=0 names=0
  skipped            families=797 names=14342

DawatiHub.Migration reconcile  …
  field checks       15143
  missing category   0
  family mismatches  0
  name mismatches    0
  count mismatches   0
  result             PASS
```

Field checks compare `full_name`, `name_1..name_5`, `mr`, `last_word` and `mark` with ordinal
string comparison, so trailing spaces and exact bytes matter.

## Produced documents from the real dataset

| Artifact | Size | Pages / shape | Verified how |
|---|---|---|---|
| `main-list-v2.pdf` | 109,761 B | 6 pages, 297.01 × 209.89 mm | `/MediaBox` measured; margin test |
| `index-v2.pdf` | 81,113 B | 1 page, 297.01 × 209.89 mm | `/MediaBox` measured; margin test |
| `index.docx` | 23,454 B | — | opens with OpenXML SDK; structure asserted in tests |
| `labels-v2.pdf` | 223,391 B | 13 pages, 215.9 × 279.4 mm | `/MediaBox` exact; 5267 geometry test |
| `envelope-v2.pdf` | 99,834 B | 74 pages, 228.94 × 161.88 mm | `/MediaBox` measured |
| `missing-numbers-v2.pdf` | 49,047 B | 1 page, 297.01 × 209.89 mm | `/MediaBox` measured; margin test |

The `-v2` files were regenerated after the margin transposition fix. Page sizes are analysed in
`docs/PRINT-PARITY-REPORT.md`.

Paths: `D:\DawatiForensics\working\exports\`. Kept outside the repository because they contain
real names.

## UI evidence

**Phase 4.1 screenshots (committed, synthetic data only):** `docs/screenshots/phase4.1/`.
They show the five-area top bar and contextual selectors in English and Arabic at 1440 × 900,
1280 × 720, 1920 × 1080 and the 1120 × 720 minimum. The Phase 4 sidebar images remain in
`docs/screenshots/phase4/` as history.

Full captures of every destination in both languages remain outside Git in
`D:\DawatiForensics\working\ui-phase4\`. The older Phase 3 captures remain in
`D:\DawatiForensics\working\ui-evidence\`.

### Phase 4.1 top navigation

- Five primary areas: Overview, Records, Preparation, Documents, System.
- Contextual selectors: Records → Categories/Families/Names; Preparation → Selection/Numbering;
  System → Backups/Settings.
- The top bar mirrors in Arabic (Overview rightmost, System leftmost, utilities opposite) and fits
  at the minimum supported width without an overflow menu.
- Every navigation item has a localized accessible name; the selected page remains in the UI
  Automation tree because the default `TabControl` template is retained with empty tab headers.
- Home, Categories, Families, Names, Selection, Numbering, Documents, Backups and Settings were
  each rebuilt on the shared card/typography/input/data-grid system.
- Light and dark themes share one brush contract; the theme swap does not touch documents.
- Arabic and English resource dictionaries are checked for completeness by `UiStructureTests`.

### UI Automation probe (Phase 4.1, 2026-12-03)

`tools/ui-automation-probe.ps1` against the synthetic fixture: **11/11 steps PASS**,
`"pass": true` in `ui-automation-probe-phase4.1.json`.

| Step | Measured |
|---|---|
| Select Records → Names | primary area, then contextual page |
| Clear `NamePart1Box` | length 0 |
| Paste Arabic | exact text, length 9, caret offset 9 |
| Backspace | length 8, exact prefix, caret offset 8 |
| `Ctrl+A` | selected length 8, equals the value |
| Type Latin over selection | exact `Ahmad`, caret offset 5 |
| Paste mixed Arabic/Latin | exact text, length 15 |
| Paste into the bidi search box | exact text |
| Navigate to Preparation and back | form and search values preserved |
| Switch to Arabic | destination, text and caret offset preserved |
| Switch back to English | text preserved |

### Navigation probe

`tools/navigation-probe.ps1` selects every destination and compares the page title with the
navigation item's own accessible label:

| Run | Result |
|---|---|
| English | **10 / 10** — nine destinations + primary visual order |
| Arabic | **10 / 10** — nine destinations + mirrored visual order |

Keyboard focus was measured with `SendKeys`: primary order
`Overview → Records → Preparation → Documents → System`, then the language buttons, in both
languages; arrow keys follow the visual direction. Contextual order is
`Categories → Families → Names` in both languages.

### Phase 5 label designs and print catalogue

- `LabelDesigns.Live` offers four recovered one-line designs: 5267 (Monotype Koufi 20 pt),
  1x7 and 2 (MCS Arafat 24 pt), 2new (Simplified Arabic 23 pt). The Documents page has a
  **Label design** selector beside the stock selector.
- `DocumentTests.Label_design_fonts_reach_the_html_and_the_docx` asserts the HTML font declaration
  and the DOCX run font/half-point size; `Label_designs_expose_only_the_live_recovered_variants`
  keeps the dead 1x8/2x7 windows and the unresolved 2-up design out of the offered set.
- `tools/PrintCatalogue` transcribes 24 recovered DataWindows into
  `docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md` and `docs/PRINT-CATALOGUE.json` (geometry, bands,
  fonts, columns, expressions).
- Object disposition: 233 REIMPLEMENTED, 24 EXTENDED, **0 OPEN**, 28 BLOCKED-OWNER,
  12 NOT-APPLICABLE. The 28 blocked objects are the two dead windows/DataWindows plus
  `dw_labelx2`/`w_label3`.
- **Not a parity claim:** no original PowerBuilder printout is available. See
  `docs/PRINT-PARITY-MATRIX.md` and `docs/PHASE-5-PRINT-REPLICATION-REPORT.md`.
- Fonts: Monotype Koufi and MCS Arafat are not installed on this host; the HTML/DOCX now carry the
  recovered names but glyph appearance remains owner/licence dependent.

Not covered: Arabic IME composition, arrow/Home/End at a script boundary, Narrator/NVDA,
high-contrast mode, 100 %/150 % Windows scaling.

### PDF text layer — three readers (2026-12-03)

| File | Reader | Base Arabic | Presentation forms | Stored name findable |
|---|---|---:|---:|---|
| Edge main list | `PdfDiagnostics` (CMap) | 29 / 120 | 69 / 120 | — |
| Edge labels | PdfPig | 530 | 1741 | **0 / 25** (either order) |
| Edge labels → Word import | Word `.docx` XML | 2140 | 11 | — |
| Word `DOCX → PDF` | `PdfDiagnostics` | 53 / 53 | **0** | 19 / 19 in visual order |
| Word `DOCX → PDF` | PdfPig | 9854 | **0** | — |

Full method, commands and limitations: `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.
Word round-trip: `docs/BLEND-WPF-VERIFICATION.md` (Blend) and `tools/word-roundtrip.ps1`.

## Explicitly NOT tested

- Owner visual review of the DOCX in Word (Word opens and exports it; the owner has not looked).
- Printer output on physical label stock, envelope stock or A4 paper; no calibration sheet.
- A full keyboard-only walkthrough of every tab; Arabic IME composition; a Narrator/NVDA pass.
- High-contrast mode and Windows text scaling beyond the 125 % host setting.
- 100 % and 150 % Windows scaling sessions (they require a sign-out).
- Copy/search inside an interactive PDF viewer (only three programmatic readers were used).
- An embedded document preview inside the Documents page (the dedicated window is retained).
- macOS/Linux (the desktop shell is Windows-only by ADR 0001) and Windows 11 (host is Windows 10).
- Installer, code signing, upgrade and rollback packaging.
- Concurrent multi-user access.
- Font embedding/licensing audit for the PDF.
- Multiple parallel writers on one SQLite file (unsupported by design).
