# Feature parity matrix — legacy application → DawatiHub

**Purpose.** One row per legacy behaviour, with the exact DawatiHub implementation, the
automated proof, a produced artifact where one exists, and an honest status. A row is never
marked complete because the build passes.

**Status legend**

| Status | Meaning |
|---|---|
| **PASS** | Implemented and covered by an automated test and/or a produced artifact. |
| **PARTIAL** | Implemented, but at least one required proof (calibration, owner review, UI automation, golden comparison) is missing. |
| **OPEN** | Not implemented. |
| **BLOCKED** | Cannot be completed without the database engine, hardware, owner decision or an artifact that is not on this machine. |
| **FAIL** | Implemented but measured not to meet the requirement. |
| **RETIRED** | Deliberately not carried forward, with a written reason. |
| **NOT TESTED** | Implemented or present, but no verification has been executed. |

**Evidence basis.** Behaviour comes from `docs/LEGACY-BEHAVIOUR-REFERENCE.md`. Tests are the 100
cases in `tests/DawatiHub.Tests/`. Artifacts are under `D:\DawatiForensics\working\`
(outside Git). The 297-object inventory was re-extracted from the sealed PBL libraries with
`tools/PblInventory` because the earlier export CSVs are not on this machine; the result matches
the documented totals exactly and every object now has a disposition in
`docs/PB-OBJECT-DISPOSITION.md`.

---

## 1. Core data maintenance

| # | Legacy evidence | Required capability | DawatiHub implementation | Automated proof | Artifact | Status |
|---|---|---|---|---|---|---|
| 1 | `w_main`, `m_main` | Home screen with the same tasks and a permanent language switch | `MainWindow` with 9 tabs, guided Home text, `العربية`/`English` buttons | `ui-evidence/main-ar-home.png`, `main-en-*.png` (manual) | screenshots | **PARTIAL** — no keyboard-only automated walkthrough |
| 2 | `w_maincat`, `maincategory` | Category create/rename, blank and duplicate refused | `CategoryService`; `SqliteDataStore` unique index | `StoreTests.Duplicate_category_code_is_rejected`, `Category_family_and_name_round_trip_with_exact_Arabic_values` | — | **PASS** |
| 3 | `w_subcat`, `subcategory` | Family maintenance, category relationship, safe delete | `FamilyService` + archive impact preview; `ON DELETE RESTRICT` | `StoreTests.Family_archive_is_refused_while_names_exist_and_never_cascades`, `Family_archive_succeeds_once_its_names_are_archived`, `Duplicate_family_code_in_the_same_category_is_rejected` | — | **PASS** (app side) / **BLOCKED** (legacy DDL) |
| 4 | `subcatg.intro_by`, `recom_by`, `intro_dt` | Preserve and edit all three, including nulls and dates | `Family.IntroducedBy/RecommendedBy/IntroducedOn` (`DateOnly?`) | `ImporterTests.Import_preserves_exact_strings_dates_and_flags_and_stages_every_row` | — | **PASS** |
| 5 | `w_namedetail`, `dw_name` | Five name parts, `mr`, `full_name`, `last_word`; recompute shown as a diff | `NameRecord.Part1..Part5`, `HonorificPrefix/Suffix`, `FullName`; `NameFormatting.ComposeFullName` / `CompareFullName` | `DomainTests.ComposeFullName_matches_the_legacy_rule_exactly`, `ComposePrintLine_keeps_the_five_literal_spaces_before_the_suffix`, `CompareFullName_reports_a_difference_without_changing_either_value` | — | **PASS** |
| 6 | Name update key `(ctg, s_ctg, full_name)` | Reject a duplicate full name inside one family, allow it in another | composite uniqueness in SQLite | `StoreTests.Duplicate_full_name_in_the_same_family_is_rejected_but_allowed_in_another` | — | **PASS** |
| 7 | Name/category/family joins | Search, browse, correct relationships | `IDataStore.GetFamiliesAsync/GetNamesAsync` + counts | `StoreTests.Search_uses_the_normalized_key_but_returns_the_original_text` | — | **PASS** |

## 2. Selection and serial numbering

| # | Legacy evidence | Required capability | DawatiHub implementation | Automated proof | Artifact | Status |
|---|---|---|---|---|---|---|
| 8 | `w_selection_category/subcategory/name` | Guided three-stage selection with visible step and counts | Selection tab with category/family filters and per-family select | `StoreTests.Selection_by_family_selects_only_that_family` | screenshot | **PARTIAL** — no step-by-step wizard |
| 9 | `mark` = `'1'`/`'0'`, three levels | Explicit include/exclude with live count | `NameRecord.IsSelected`, status-bar `Selected: n` | `StoreTests.Selection_by_family_selects_only_that_family`, `ImporterTests` mark mapping | — | **PASS** |
| 10 | `sn between :fsn and :lsn` | Inclusive serial-range selection inside the chosen category | `SelectionService.SelectRangeAsync` | `StoreTests.Range_selection_is_inclusive_and_scoped_to_the_chosen_category` | — | **PASS** |
| 11 | `w_missing_no_list`, `dw_missing_sno` | Missing numbers including trailing gaps, safe against duplicates/NULLs | `NumberingDiagnosticsAnalyzer` | `DomainTests.Numbering_diagnostics_reports_interior_gaps`, `Numbering_diagnostics_surfaces_duplicates_and_a_trailing_gap_instead_of_hanging`, `Numbering_diagnostics_surfaces_non_positive_and_non_integral_values`; `DocumentTests.Missing_number_report_*` | `missing-numbers-v2.pdf` | **PASS** — legacy hang not reproduced |
| 12 | `w_autosno_change` | Full 1..N renumber with preview, confirm, audit, undo | `RenumberPlan` + `StoreTests.Renumber_*` | `Renumber_plan_assigns_one_to_n_in_current_serial_order`, `StoreTests.Renumber_preview_apply_and_undo_restore_the_exact_previous_serials`, `Undo_is_refused_when_the_data_changed_after_the_renumber` | — | **PASS** |
| 13 | `REFACTION` claimed cascade | Explicit policy, no silent cascade | archive + `ON DELETE RESTRICT` | `StoreTests.Family_archive_is_refused_while_names_exist_and_never_cascades`, `Category_archive_keeps_every_related_row` | `docs/adr/0003-archive-instead-of-delete.md` | **PASS** (replacement) / **BLOCKED** (original DDL) |

## 3. Output and printing

| # | Legacy evidence | Required capability | DawatiHub implementation | Automated proof | Artifact | Status |
|---|---|---|---|---|---|---|
| 14 | `dwr_mainlist` — family starts a new page; `cumulativeSum` restarts per family and continues across continuation pages | Fixed-coordinate A4 landscape main list preserving every recovered object, grouping, row numbering and pagination | `LegacyMainListLayout` (`FixedPagesBlock`); `ReportService.BuildMainListAsync`; `GetAllSelectedAsync` | `Main_list_constants_come_from_the_recovered_dwr_mainlist_spec`, `Main_list_places_every_recovered_object_at_its_physical_coordinate`, `Main_list_first_page_holds_nine_rows_and_continuations_hold_twelve`, `Main_list_prints_every_record_once_beyond_five_thousand`, `Store_reads_more_than_five_thousand_selected_rows_without_truncation`, `Main_list_starts_every_family_on_a_new_page_and_repeats_only_the_page_header`, `Main_list_never_places_text_outside_the_A4_sheet_or_under_the_footer` | `fixture-mainlist.pdf` (synthetic, 8 pages, 297×210 mm; 30-name family spans 3 pages) | **PARTIAL** — fixed geometry and record completeness pass; original visual parity **BLOCKED** |
| 15 | `dwr_index` — footer `Page X of Y`, mislabelled serial column | Index template; do not reproduce the mislabel | `ReportService.BuildIndexAsync`; `PageSetup.LegacyIndex` | `DocumentTests` page-size + margin tests | `index-v2.pdf`, `index.docx` | **PARTIAL** — no golden page-footer assertion yet |
| 16 | `dwr_label1` — absolute 5267 stock, 6×1 | Label output with measured geometry and the legacy print line | `LabelPresets.Laser5267`; `NameFormatting.ComposePrintLine` | `DocumentTests.Label_report_uses_the_exact_5267_stock_geometry`, `The_5267_stock_keeps_the_legacy_ini_geometry_and_the_legacy_block_is_separate` | `labels-v2.pdf` (Letter, 13 pages) | **PARTIAL** — physical calibration not done |
| 17 | `w_label2_new`, `w_label1x7`, `w_label1x8`, `w_label2x7`, `dw_labelx2`, `dwr_label2x8`, `w_label2`, `w_label3` | Preserve live variants; ask before reviving dead ones | one-line designs for 1x7, 2, 2new and 5267 use the recovered fonts; 97 stock geometries available | `Label_designs_expose_only_the_live_recovered_variants`, `Label_design_fonts_reach_the_html_and_the_docx` | `docs/screenshots/phase4.1/documents-labels-*.png` | **PARTIAL** — `dw_labelx2`/`w_label3` two-up design and stock are owner-blocked; 2 dead windows remain blocked |
| 18 | `w_envelope1` — object A4 portrait, menu C5 | Envelope output with confirmed size | `PageSetup.C5`, `ReportService.BuildEnvelopeAsync` | `DocumentTests` PDF geometry | `envelope-v2.pdf` (74 pages, 228.94×161.88 mm) | **PARTIAL** — A4-vs-C5 conflict unresolved |
| 19 | `w_print`, `w_print_anc` — preview + zoom | Preview with page count, zoom, bounds | `PreviewWindow` (WebView2) renders the exact print HTML | none automated | screenshot | **PARTIAL** — no zoom/page-navigation test |
| 20 | `pblab60.ini` — 97 stocks, 2 units, 20 A4, 2 defective | Recreate still-used stocks as presets; keep defective ones as evidence | `LabelStock` + `LabelStockCatalog` + `LabelPresets.FromLegacyStocks` | `Label_stock_catalogue_preserves_every_legacy_definition`, `Label_stock_catalogue_flags_the_two_defective_A4_definitions_and_never_offers_them`, `Every_legacy_label_preset_fits_its_declared_sheet` | `src/DawatiHub.Documents/LabelStocks/pblab60-stocks.json` | **PASS** (geometry) / **BLOCKED** (printer calibration) |
| 21 | All reports A4 (paper code 9); landscape except envelope | A4 templates where confirmed | `PageSetup` in millimetres; `@page size` and DOCX `w:pgSz` | `Pdf_page_box_is_exactly_A4_in_points`, `Html_renderer_uses_physical_millimetres_for_a_landscape_page`, `Docx_renderer_writes_a_landscape_section_for_the_legacy_main_list` | measured `/MediaBox` in `docs/PRINT-PARITY-REPORT.md` | **PASS** (within 0.11 mm) |
| 22 | Arabic font `Arial (Arabic)`, charset 178 | Arabic-capable UI and documents | WPF + HTML + DOCX RTL; Edge PDF | `DocumentTests.Html_renderer_emits_true_RTL_page_geometry_and_logical_Arabic`, `Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size` | screenshots, PDF, DOCX | **PARTIAL / FAIL (PDF text layer)** — see row 27 |

## 4. Infrastructure

| # | Legacy evidence | Required capability | DawatiHub implementation | Automated proof | Artifact | Status |
|---|---|---|---|---|---|---|
| 23 | `AutoCommit=False`, `commit`/`rollback using sqlca` | Explicit transactions | SQLite transactions in `SqliteDataStore` | `StoreTests.Integrity_check_passes_on_a_new_database` + rollback paths in renumber/import tests | — | **PASS** |
| 24 | `f_dberror` → `dberror(err_code, err_text)` | Localised messages, detail only in filtered logs | `ValidationCodes` + localised resources; audit stores no record contents | `DomainTests.Family_validation_*`, `StoreTests.Audit_records_the_operations_without_storing_record_contents` | — | **PARTIAL** — no structured log file yet |
| 25 | `BACKUP.BAT` (delete previous, copy to `A:`) | Versioned, checksummed, restore-tested backup | `BackupService` | `StoreTests.Backup_is_checksummed_verified_and_restorable`, `Backup_list_reports_matching_and_mismatching_checksums` | — | **PASS** (replacement) / **RETIRED** (legacy script) |
| 26 | Hard-coded DB credential in the app object | No embedded secret; OS-protected local configuration | credential removed; settings file holds only path/language | secret scan (manual), code review | `docs/intake/PHASE-2A-SECURITY-REVIEW.md` | **PASS** (new code) / **BLOCKED** (owner must rotate legacy credential) |
| 27 | PDF must carry searchable, correct Arabic | Selectable and searchable Arabic text | Edge `/print-to-pdf` | `DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation` | `diag-mainlist.pdf`, `diag-labels.pdf`, `word-index.pdf` | **FAIL** — measured: 69/120 glyph mappings to presentation forms; 0/25 stored names findable in either order. Word DOCX → PDF measured correct (53/53 base letters) but is an owner decision. See `docs/PDF-TEXT-LAYER-DIAGNOSIS.md` |
| 28 | Editable Word output | DOCX opens in Word and keeps RTL/page setup | `DocxDocumentRenderer` (OpenXML) | `Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size` (structural); Word 2021 opened and exported the DOCX without repair | `diag-index.docx`, `word-index.pdf` | **PARTIAL** — automated structure and Word open/export pass; owner visual review still required |

## 5. Modernization additions (explicitly not legacy)

| # | Capability | Implementation | Automated proof | Status |
|---|---|---|---|---|
| 29 | First-run language choice, persistent switch | `LocalizationService`, `LanguageWindow` | manual screenshots | **PASS** (manual) |
| 30 | Unicode/mixed-script search that never edits stored text | `ArabicText.NormalizeForSearch` on a derived key | `DomainTests.NormalizeForSearch_*`, `StoreTests.Search_uses_the_normalized_key_but_returns_the_original_text` | **PASS** |
| 31 | Content-aware per-field bidi direction | `ArabicText.DetectDirection` + `BidiDirectionConverter` / `BidiAlignmentConverter` | `DomainTests.DetectDirection_*` (25 cases); `tools/ui-automation-probe.ps1` (8/8 pass: paste, backspace, select-all, caret, mixed paste) | `ui-automation-probe.json`, `ui-names-arabic-probe.png` | **PASS** (automated) / **PARTIAL** (IME and screen reader manual) |
| 32 | Audit trail | `audit_entries` | `StoreTests.Audit_records_the_operations_without_storing_record_contents` | **PASS** (English summaries; see gap) |
| 33 | Idempotent legacy import with reconciliation | `DawatiHub.Migration` | `ImporterTests.Import_is_idempotent_and_never_duplicates_rows`, `Import_preserves_exact_strings_dates_and_flags_and_stages_every_row` | **PASS** (4 categories / 797 families / 14,342 names reconciled) |
| 34 | Keyboard-only operation, screen-reader names | tab order, `AutomationProperties.Name` | tab selection and text editing automated (8/8); no full keyboard-only walkthrough | **PARTIAL** |

---

## 5a. Phase 4 UI modernization

| # | Capability | Implementation | Automated proof | Artifact | Status |
|---|---|---|---|---|---|
| 35 | Modern application shell | five-area horizontal top bar, page header, contextual sub-navigation, status bar, `Resources/Theme` design system | `UiStructureTests.All_nine_navigation_destinations_are_present_and_accessible_by_name`; navigation probe 10/10 per language; UI Automation 11/11 | `docs/screenshots/phase4.1/home-en.png`, `home-ar.png` | **PASS** |
| 36 | Operational Home | metrics, quick actions, health, backup status, activity, empty state | `LoadHomeAsync` + UI automation navigation; visual review | `home-en.png`, `home-ar.png` | **PASS** |
| 37 | Names master-detail workspace | toolbar, grid, focused editor, counts, tooltips | `UiStructureTests`; UI automation paste/backspace/selection/caret | `names-en.png`, `names-ar.png` | **PASS** |
| 38 | Light and dark themes | `Light.xaml`/`Dark.xaml`, `ThemeService`, settings choice | build/tests; visual review | `home-dark-en.png`, `names-dark-en.png`, `home-ar-dark.png` | **PASS** (UI only) |
| 39 | Complete Arabic and English resources | both dictionaries, no missing keys | `UiStructureTests` (caught 3 missing numbering keys) | test output | **PASS** |
| 40 | Responsive layouts | 1440 × 900, 1280 × 720, 1920 × 1080 and 1120 × 720 minimum at 125 % | DPI-aware captures; navigation probe; visual review | `docs/screenshots/phase4.1/` | **PASS**; 100 %/150 % **NOT TESTED** |
| 41 | RTL shell and language-switch preservation | mirrored top bar and contextual selector; page, text and caret retained | UI automation 11/11; navigation probe 10/10 in Arabic | `home-ar.png`, `names-ar-1280.png` | **PASS** |
| 42 | Contextual sub-navigation | Records → Categories/Families/Names; Preparation → Selection/Numbering; System → Backups/Settings | `UiStructureTests`; navigation probe; screenshots | `categories-*.png`, `selection-*.png`, `settings-*-min.png` | **PASS** |
| 43 | Keyboard focus order | primary order then utilities; contextual order per area; arrow keys follow visual direction | measured with `SendKeys` + UI Automation focus in both languages | report §6 | **PASS** (navigation); full content walkthrough **NOT TESTED** |
| 44 | Embedded document preview | dedicated preview window retained | `DocumentTests` unchanged | — | **OPEN** (deliberate, protects print pipeline) |

## 6. Per-object accounting status

The intake reports **297 recovered PowerBuilder objects**. They were re-extracted from the sealed
libraries with `tools/PblInventory` (root 103 / backup 91 / newmariiage 103; payload totals match
the documented 560,684 / 529,593 / 560,682 bytes exactly). All **297 objects now have an explicit
disposition**:

| Disposition | Objects |
|---|---:|
| REIMPLEMENTED | 233 |
| REIMPLEMENTED-EXTENDED | 24 |
| OPEN (live label variants) | 0 |
| BLOCKED-OWNER (dead code + two-up label) | 28 |
| NOT-APPLICABLE (application/project/OLE blob) | 12 |
| **Total** | **297** |

The 51 object stems, their dispositions and the modern equivalent are listed in
`docs/PB-OBJECT-DISPOSITION.md`; the raw rows are in `docs/PB-OBJECT-DISPOSITION.csv`, and the
completeness invariant is asserted by `LegacyInventoryTests`.

No row above should be read as "all 297 objects are behaviourally identical to the legacy build".

## 7. What this matrix does not claim

- That the original application was ever printed from and compared against DawatiHub output.
- That Arabic PDF text is searchable in the Edge output (it is not — row 27).
- That Word's DOCX → PDF path has been adopted or visually reviewed by the owner (it is measured,
  not adopted — row 27).
- That any physical label, envelope or A4 sheet has been calibrated on a real printer.
