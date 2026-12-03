# Print parity report — legacy geometry vs produced PDF

> **Phase 5 status.** This Phase 3 report remains the geometry/defect record. Exact
> original-vs-new parity is still **BLOCKED** — no original PowerBuilder printout is available.
> The main-list rows in §2/§4 describe the Phase 3 flowing-table build (6 pages); the Phase 5
> fixed-coordinate main list is documented in `docs/MAIN-FAMILY-LIST-REPLICATION.md` and its
> synthetic fixture produces 8 pages with a 30-name family across 3 pages. Both remain A4
> landscape. See `docs/PRINT-PARITY-MATRIX.md` and
> `docs/PHASE-5-PRINT-REPLICATION-REPORT.md` for current status. Do not read the geometry matches
> below as visual parity.

**Question.** Does DawatiHub print the same physical pages the PowerBuilder application was
configured to print, and where it does not, is the cause the generator, the viewer, the fonts
or the geometry?

**Method.** Page size is read from the produced PDF `/MediaBox` (points → millimetres).
Margins and content geometry are taken from the canonical `PageSetup` and asserted by tests,
because a PDF `/MediaBox` proves the sheet but not where content sits on it. Every number below
was measured on 2026-12-03; nothing is recalled.

**Artifacts** (outside Git): `D:\DawatiForensics\working\exports\*-v2.pdf`, produced by the
same pipeline the desktop uses:

```powershell
dotnet run --project src\DawatiHub.Migration -- export `
  --database <evidence.db> --report mainlist --format pdf --out main-list-v2.pdf
```

---

## 1. Legacy geometry (recovered, CONFIRMED)

Margins are recorded by PowerBuilder in **1/1000 inch** as **L / R / T / B**.

| Report | Orientation | L / R / T / B (1/1000 in) | Millimetres L / R / T / B |
|---|---|---|---|
| Main list (`dwr_mainlist`) | landscape | 200 / 110 / 96 / 96 | 5.08 / 2.79 / 2.44 / 2.44 |
| Index (`dwr_index`) | landscape | 400 / 110 / 96 / 96 | 10.16 / 2.79 / 2.44 / 2.44 |
| Missing numbers (`dw_missing_sno`) | landscape | 110 / 110 / 96 / 96 | 2.79 / 2.79 / 2.44 / 2.44 |
| Envelope (`dwr_envelope1`) | portrait | 110 / 110 / 96 / 96 | 2.79 / 2.79 / 2.44 / 2.44 |
| `dwr_label1` | absolute stock | — | 5267 stock, 5.5 × 1.0 in cells, 6 × 1 |

Paper code `9` = A4 on every report that declares paper. Source:
`docs/intake/POWERBUILDER-RECOVERY.md` §5, `docs/intake/PRINT-GEOMETRY-EVIDENCE.md`.

## 2. Produced PDF — measured page boxes

| Artifact | Pages | `/MediaBox` (pt) | Measured (mm) | Declared (mm) | Difference |
|---|---:|---|---|---|---|
| `main-list-v2.pdf` | 6 | 841.92 × 594.96 | 297.01 × 209.89 | 297 × 210 (A4 landscape) | +0.01 / −0.11 |
| `index-v2.pdf` | 1 | 841.92 × 594.96 | 297.01 × 209.89 | 297 × 210 | +0.01 / −0.11 |
| `missing-numbers-v2.pdf` | 1 | 841.92 × 594.96 | 297.01 × 209.89 | 297 × 210 | +0.01 / −0.11 |
| `labels-v2.pdf` | 13 | 612 × 792 | 215.90 × 279.40 | 215.9 × 279.4 (US Letter) | 0 / 0 |
| `envelope-v2.pdf` | 74 | 648.96 × 458.88 | 228.94 × 161.88 | 229 × 162 (C5) | −0.06 / −0.12 |

**Interpretation.** A4 and C5 differ by at most **0.12 mm**, which is the browser's integer-point
page rounding, not a layout error. The label sheet is exact because Letter is an integer number
of points (612 × 792). The A4/C5 error is below the resolution of a consumer printer and below
the 0.5 mm tolerance the label-stock tests use, but it is recorded rather than hidden.

## 3. Defect found and fixed: margins were transposed

The first implementation stored the recovered values in the constructor order
`(top, right, bottom, left)` without re-ordering the legacy `L / R / T / B` input. That placed
the **left** margin into the **top** slot.

| Report | Legacy L / R / T / B | Before (effective) | After (effective) | Error corrected |
|---|---|---|---|---|
| Main list | 5.08 / 2.79 / 2.44 / 2.44 | 2.44 / 2.79 / 2.44 / **5.08 top** | 2.44 top / 2.79 right / 2.44 bottom / 5.08 left | 2.64 mm shift |
| Index | 10.16 / 2.79 / 2.44 / 2.44 | 2.44 / 2.79 / 2.44 / **10.16 top** | 2.44 / 2.79 / 2.44 / 10.16 left | 7.72 mm shift |
| Missing numbers | 2.79 / 2.79 / 2.44 / 2.44 | **2.79 top** / 2.79 / 2.44 / 2.44 left | 2.44 / 2.79 / 2.44 / 2.79 | 0.35 mm shift |

A `/MediaBox` check cannot catch this: the sheet is still A4, only the content moves. It is now
pinned by
`DocumentTests.Legacy_report_margins_keep_the_recovered_left_right_top_bottom_order`, which
asserts each of the three page setups against the recovered numbers, and by the rendered-HTML
assertion `padding:2.44mm 2.79mm 2.44mm 5.08mm` (CSS order is top / right / bottom / left).

The regenerated PDFs changed size accordingly (main list 109,751 → 109,761 bytes; index
79,200 → 81,113; missing 49,055 → 49,047), which confirms the fix reached the output rather
than only the model.

## 4. Other print-parity facts now covered by tests

| Property | Test | Result |
|---|---|---|
| A4 page box | `Pdf_page_box_is_exactly_A4_in_points` | pass (tolerance 1.5 pt) |
| Physical millimetre page size in HTML | `Html_renderer_uses_physical_millimetres_for_a_landscape_page` | pass |
| DOCX page size 11906 × 16838 twips, landscape | `Docx_renderer_writes_a_landscape_section_for_the_legacy_main_list` | pass |
| Main list = family starts on a new page; large family continues | `Main_list_report_contains_one_fixed_page_per_selected_family`, `Main_list_starts_every_family_on_a_new_page_and_repeats_only_the_page_header` | pass (synthetic 3/9/10/30/2 → 8 pages; 30-name family 9/12/9) |
| 5267 label block 139.7 × 25.4 mm, 6 × 1 | `Label_report_uses_the_exact_5267_stock_geometry` | pass |
| Label grid anchored to physical page edge, not RTL inline start | `Label_grid_is_anchored_to_the_physical_page_edge_not_the_rtl_inline_start` | pass |
| All 97 stock geometries fit their declared sheet | `Every_legacy_label_preset_fits_its_declared_sheet` | pass |
| Two defective A4 stocks never offered | `Label_stock_catalogue_flags_the_two_defective_A4_definitions_and_never_offers_them` | pass |
| Label and envelope print the legacy single line with five literal spaces | `Label_report_uses_the_exact_5267_stock_geometry`, `Envelope_report_uses_the_legacy_single_print_line` | pass |

## 4a. Definition-level conformance against the recovered `.srd` source

The numbers in §1 were previously hand-copied from the intake reports. They are now
machine-checked against the recovered DataWindow source itself:
`docs/PB-DATAWINDOW-SPEC.json` is parsed from all 24 `.srd` files, embedded in the test
assembly, and compared with the code by `tests/DawatiHub.Tests/LegacyInventoryTests.cs`.

| Assertion | Test | Result |
|---|---|---|
| Every print DataWindow declares A4 (paper code 9); only `dwr_label1` is absolute (`units=2`, paper 0) | `Every_print_datawindow_declares_A4_except_the_absolute_5267_stock` | pass |
| Envelope is the sole portrait report (orientation 1); the other ten are landscape (2) | same | pass |
| `dwr_mainlist`, `dwr_index`, `dw_missing_sno` margins equal `PageSetup.Legacy*` in millimetres | `Recovered_margins_match_the_modern_page_setups_in_millimetres` | pass |
| Envelope declares A4 portrait 110/110/96/96 while the menu offers C5 | `The_envelope_definition_is_A4_portrait_while_the_menu_offers_C5` | pass (documents both facts; owner decision remains) |
| Main list groups by `(subcatg_sn, name_ctg, name_s_ctg)` with `newpage=yes` | `The_main_list_still_groups_by_family_and_starts_a_new_page_per_family` | pass |
| Main-list band heights 212 / 380 / 124 / 88 in the declared `units=0` space; mapped to 22.88 / 41.011 / 13.383 / 9.497 mm by `LegacyMainListLayout` | same + `Main_list_is_true_A4_landscape_with_the_recovered_band_heights` | pass (definition level; scale is a strong inference) |
| 5267 block: detail height 1000 (1.0 in), text width 5270 (5.27 in) inside 5.5 in stock | `The_5267_label_definition_is_a_five_and_a_half_by_one_inch_block` | pass |
| Every label retrieve uses the same `mr … full_name … last_word` order and five literal spaces | `Every_label_definition_prints_the_same_five_space_honorific_line` | pass |
| Arabic objects keep charset 178; envelope uses `Arial (Arabic)` | `Arabic_report_objects_keep_the_recovered_Arabic_charset` | pass |
| Every recovered detail object's `x + width` fits its declared content box in the object's own units | `Recovered_column_geometry_fits_the_declared_content_box` | pass |
| The fixed main-list objects stay inside the 289.13 mm content width and the A4 sheet; the index table still fits its recovered content width | `Main_list_never_places_text_outside_the_A4_sheet_or_under_the_footer`, `Modern_report_tables_fit_the_recovered_content_width` | pass |
| Every print report's column positions are recorded, including the main-list `sn`/`full_name`/`intro_by`/`recom_by` columns | `Recovered_column_positions_are_recorded_for_every_print_report` | pass |

This closes the "geometry was typed into the report by hand" gap. It does **not** close visual
parity: a definition match still is not a printed-page match.

## 5. Generator vs viewer vs fonts

- **Generator (HTML/CSS → headless Edge).** Page size, orientation and margins are emitted as
  physical millimetres (`@page { size: …mm …mm }`, `padding: …mm`). The PDF page box confirms
  the sheet. Content direction is handled by `dir="rtl"` plus `unicode-bidi: plaintext`; the
  label grid is anchored to the physical left edge so a language switch cannot move it.
- **Viewer.** Page boxes are read from the PDF itself, not from a viewer, so the measurement is
  viewer-independent. No viewer-specific rendering is relied on.
- **Fonts.** Arabic displays and prints correctly. The remaining font-related defect is in the
  PDF **text layer**, not the visual page. Measured on 2026-12-03 with two independent readers:
  of 120 glyph→Unicode mappings in the main-list PDF, **69 map to presentation forms and 29 to
  base letters**, and none of 25 stored names can be found in the label PDF text in either
  reading order. Microsoft Word's `DOCX → PDF` export was measured as a working alternative: it
  maps **53/53 Arabic glyphs to base letters (0 presentation forms)** and keeps A4 landscape,
  but its extraction order is visual and it requires desktop Word. Details and the full
  comparison are in `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`. The Edge exporter is **not** replaced in
  this phase; the defect stays pinned by a test until a replacement genuinely passes.

## 6. What is not proven

| Item | Status |
|---|---|
| Visual match to an actual legacy printout | **BLOCKED** — no original print sample exists on this machine |
| Physical printer placement / offsets | **BLOCKED** — needs hardware and a calibration sheet |
| Envelope paper actually used (A4 vs C5) | **UNKNOWN** — owner decision |
| Label variants other than the 5267 block | **PARTIAL** — one-line designs for 1x7/2/2new implemented with recovered fonts; `dw_labelx2`/`w_label3` owner-blocked; 2 dead windows remain blocked |
| PDF Arabic search/copy | **FAIL** (Edge, 0/25 names findable) / **measured alternative** (Word DOCX → PDF: base letters, 19/19 names in visual order) |

The comparison package is `docs/print-comparison/`: procedure, matrix and artifact manifest. Its
original column is deliberately empty and marked **BLOCKED**.

**Conclusion.** Page geometry matches the recovered legacy properties to within 0.12 mm, the
margin transposition is fixed, and all recovered print declarations are now checked against the
code by tests. Visual and physical parity remain unproven, and the Edge PDF text layer is
measured to be defective. This report does not claim otherwise.
