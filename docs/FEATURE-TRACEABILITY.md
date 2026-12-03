# Legacy feature map and Dawati parity requirements

This is a feature-preservation checklist inferred from archive evidence. The implementation team must update each row with exact exported source references, a Dawati screen/service, tests and an owner acceptance status. Do not mark “Complete” based on a mockup alone.

| Legacy behavior / evidence | Dawati capability required | Required proof |
|---|---|---|
| Main launch/menu (`w_main`, `m_main`) | Clear home screen with guided task path and persistent navigation | UI test, keyboard navigation and Arabic/English screenshots |
| Category maintenance (`w_maincat`, `maincategory`) | Create, rename, view, archive/restore categories with validation | CRUD tests, duplicate/empty rules confirmed |
| Subcategory maintenance (`w_subcat`, `subcategory`) | Manage subcategories and their category relationship | Relationship tests; delete-impact preview |
| Subcategory intro/recommendation/date metadata | Preserve and edit `intro_by`, `recom_by`, `intro_dt` | Round-trip test of null/date/text/padded values |
| Multi-part name entry (`w_namedetail`, `dw_name`) | Preserve five legacy components, `mr`, `full_name`, `last_word` | Field-by-field migration and form validation tests |
| Name/category/subcategory joins | Search, browse and select records with correct relationships | Integration tests; row count and join parity |
| Category → subcategory → name selection | Guided, low-confusion selection wizard or clear left-to-right/RTL steps | UI tests in both languages; selection count assertions |
| `mark` field toggled for print selection | Explicit inclusion/exclusion selection with count and select-range tools | Test state persistence and old-flag mapping |
| Selection by serial range | Range selection with clear from/to values and preview | Inclusive/exclusive boundary tests and empty-range test |
| Missing serial report (`w_missing_no_list`) | Missing-number report with print/export | Fixture tests for leading, middle and trailing gaps |
| Automatic serial gap fill (`w_autosno_change`) | User-triggered repair with dry-run preview, row list, confirmation, audit and undo | No-change on cancel; exact change set; rollback test |
| Deletion trigger on subcategory | Modern relationship policy with explicit impact preview; preserve dependent records by default | Delete/restore, audit and referential-integrity tests |
| Main list (`w_mainlist`, `dwr_mainlist`) | Main list template with legacy sort/display behavior | Golden output and sorted row parity |
| Index (`w_index`, `dwr_index`) | Index template | Golden output and page count/text extraction tests |
| Label output (`w_label1`, `w_label2`, `w_label3`) | Label template presets with physically measured dimensions | 100% scale calibration-sheet measurement |
| Label variants (`w_label2_new`, `w_label2x7`, `w_label1x8`, `w_label1x7`) | Preserve variant presets and allow configurable template copies | Template parameter and golden-image tests |
| Envelope (`w_envelope1`, `dwr_envelope1`) | Envelope output with address placement/orientation controls | Print calibration and clipping tests |
| Print preview/zoom (`w_print`, `w_print_anc`) | Preview with page count, zoom, margins, print bounds and fit indicators | Zoom and page navigation tests; no layout mutation |
| Label-stock INI (`pblab60.ini`) | Recreate still-used stocks as named presets; preserve custom dimensions | Preset measurement/owner approval |
| A4 DataWindow paper code | A4 210×297 mm template preset where actually used | Measured PDF page geometry; do not assume all old forms are A4 |
| Arabic-capable font strings / RTL flags | Fully localized Arabic UI and valid Arabic/mixed-script document rendering | Glyph/IME/BiDi/PDF/DOCX tests on every supported OS |
| ODBC/SQLCA transaction code | Modern repositories with explicit transactions and errors | Atomicity and rollback tests |
| Legacy error helper (`f_dberror`) | Plain-language localized errors with technical detail in privacy-filtered logs | Error mapping and no-sensitive-data log tests |
| Old database copied to floppy (`BACKUP.BAT`) | Versioned, checksummed, restorable backups with restore test | Automated backup/restore integration test |

## New capabilities that should be added

These are modernization improvements, not claims about legacy behavior:

- Complete Arabic and English localization with a persistent, obvious switch.
- First-run language choice and beginner-friendly guided flow.
- Unicode and mixed-script input/search, with stored names never changed by normalization.
- Search by partial name and filters, recent records, sort controls, and duplicate warnings that do not auto-merge.
- Explicit event/edition grouping only after the real annual workflow is verified.
- Modern A4 print composer, template preview, print calibration and editable Word output.
- PDF export with selectable text, embedded fonts where licensed, correct RTL and metadata.
- Versioned backup, restore, export/import and data-integrity report.
- Audit trail for edit, deletion/archive, serial repair, import and export actions.
- Local-first operation; multi-user service only if multiple concurrent operators are confirmed.
- Accessibility: keyboard operation, scalable UI, focus visibility, screen reader labels and clear, non-color-only status cues.

## Required traceability record format

For every legacy control or behavior, record:

- Old object and event/source line(s).
- Old SQL/DataWindow and involved tables/columns.
- Reconstructed business rule and confidence level.
- New screen, command, application service and persistence operation.
- Tests (unit, integration, UI, report) and evidence artifact.
- Owner review, compatibility notes and any approved deviation.

---

## Implementation status (DawatiHub, 2026-12-03)

Legend: **PASS** = implemented and covered by an automated test or a produced artifact;
**PARTIAL** = implemented but one required proof (calibration, owner review, UI automation)
is still missing; **OPEN** = not implemented.

> This table is the short status summary. The detailed, evidence-linked matrix — including
> measured print geometry, the RTL audit and the explicit missing-feature list — is in
> `docs/FEATURE-PARITY-MATRIX.md`, `docs/PRINT-PARITY-REPORT.md`,
> `docs/RTL-UI-AUDIT.md` and `docs/MISSING-FEATURES.md`.

| # | Legacy behavior | DawatiHub implementation | Evidence | Status |
|---|---|---|---|---|
| 1 | Main launch/menu | `MainWindow` with 9 tabs, guided Home text, persistent language switch | `ui-evidence/main-ar-home.png`, `main-en-settings.png` | PARTIAL (no keyboard-only test yet) |
| 2 | Category maintenance | `CategoryService` create/update/archive/restore, duplicate rule | `StoreTests` category round-trip + duplicate | PASS |
| 3 | Subcategory (family) maintenance | `FamilyService` + archive impact preview | `StoreTests.Family_archive_*` | PASS |
| 4 | Intro/recommendation/date metadata | `Family.IntroducedBy/RecommendedBy/IntroducedOn`, nullable date | `ImporterTests.Import_preserves_exact_strings_dates_and_flags…` | PASS |
| 5 | Multi-part name entry | `NameRecord.Part1..Part5`, `HonorificPrefix/Suffix`, `FullName` | `StoreTests`, `DomainTests.ComposeFullName…` | PASS |
| 6 | Joins | `IDataStore.GetFamiliesAsync/GetNamesAsync` + counts | `StoreTests` counts, `SqliteDataStore` queries | PASS |
| 7 | Category → family → name selection | Tab-based flow with filters, per-family select, range select | `StoreTests.Selection_*` | PARTIAL (no wizard) |
| 8 | `mark` print selection | `NameRecord.IsSelected`, count in status bar, `Selected: n` | `ImporterTests` mark mapping, statistics | PASS |
| 9 | Serial range selection | `SelectionService.SelectRangeAsync` inclusive, category-scoped | `StoreTests.Range_selection_is_inclusive_and_scoped…` | PASS |
| 10 | Missing serial report | `ReportService` MissingNumbers (gaps, duplicates, trailing gap) | `DocumentTests.Missing_number_report_*` + `missing-numbers.pdf` | PASS |
| 11 | Serial gap fill | Preview → apply in one transaction → audit → undo, undo refused if data changed | `StoreTests.Renumber_preview_apply_and_undo…`, `Undo_is_refused…` | PASS |
| 12 | Delete cascade on subcategory | Archive with impact preview, cascade removed, refusal while names exist | `StoreTests.Family_archive_is_refused…`, `Category_archive_keeps_every_related_row` | PASS |
| 13 | Main list | `LegacyMainListLayout` fixed A4 landscape coordinates, one family start per page, 9 first / 12 continuation rows, all records | `fixture-mainlist.pdf` (synthetic, 8 pages, 297×210 mm), `DocumentTests.Main_list_*` | PARTIAL (fixed geometry + completeness pass; original visual parity BLOCKED) |
| 14 | Index | `ReportService` Index | `index.docx` produced (23,454 bytes) | PARTIAL (no golden parity check) |
| 15 | Label output | `LabelPreset.Laser5267` 139.7 × 25.4 mm, 6×1 | `DocumentTests.Label_report_uses_the_exact_5267_stock_geometry`, `labels-v2.pdf` | PARTIAL (needs calibration sheet) |
| 16 | Label variants (`w_label2_new`, `1x7`, `1x8`, `2x7`) | one-line designs for 1x7/2/2new with recovered fonts; 5267 block; 97 stock presets; `dw_labelx2` owner-blocked | `Label_designs_expose_only_the_live_recovered_variants`, `Label_stock_catalogue_preserves_every_legacy_definition` | PARTIAL (owner stock/two-up decisions) |
| 17 | Envelope | C5 229×162 mm, 74 pages, configurable page size in the model | `envelope-v2.pdf` | PARTIAL (A4-vs-23×16 conflict unresolved) |
| 18 | Print preview/zoom | WebView2 `PreviewWindow` renders the exact print HTML | preview path in `PreviewWindow.xaml.cs` | PARTIAL (no zoom/page navigation test) |
| 19 | Label-stock INI | all 97 stocks decoded to `LabelStockCatalog`; 2 defective stocks excluded from presets | `Label_stock_catalogue_preserves_every_legacy_definition`, `Label_stock_catalogue_flags_the_two_defective_A4_definitions_and_never_offers_them` | PASS (geometry) / BLOCKED (calibration) |
| 20 | A4 paper code | mm-based `PageSetup`, `@page size` and `w:pgSz` assertions | `DocumentTests.Html_renderer_uses_physical_millimetres…`, DOCX page-size test | PASS |
| 21 | Arabic fonts / RTL flags | WPF RTL whole-window, `unicode-bidi: plaintext` per run, DOCX `BiDi`/`RTL` runs | `DocumentTests` RTL/PDF/DOCX assertions, screenshots | PARTIAL: DOCX/HTML store the exact logical string (asserted); **PDF search/copy is not faithful** — Edge writes Arabic presentation forms into the PDF text layer (`docs/PDF-ENGINE-DECISION.md`) |
| 22 | ODBC/SQLCA transactions | SQLite transactions, foreign keys on, integrity checks | `StoreTests.Integrity_check_passes…`, backup/restore | PASS |
| 23 | Legacy error helper | Localised `ValidationCodes` messages, no record contents in audit | `DomainTests.Family_validation_*`, `StoreTests.Audit_records…` | PARTIAL (no structured log file yet) |
| 24 | Floppy backup | `BackupService` checksum + verify + restore with safety copy | `StoreTests.Backup_is_checksummed_verified_and_restorable` | PASS |

New capabilities added: first-run language choice, bilingual UI, Unicode/mixed-script
search that never edits stored text, local audit trail, PDF/DOCX export, CLI
`import/stats/verify/reconcile/export`.
