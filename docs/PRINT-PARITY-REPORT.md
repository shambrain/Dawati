# Print parity report — legacy geometry vs produced PDF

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
| Main list = one page per selected family | `Main_list_report_contains_one_page_per_selected_family` | pass (6 families → 6 pages) |
| 5267 label block 139.7 × 25.4 mm, 6 × 1 | `Label_report_uses_the_exact_5267_stock_geometry` | pass |
| Label grid anchored to physical page edge, not RTL inline start | `Label_grid_is_anchored_to_the_physical_page_edge_not_the_rtl_inline_start` | pass |
| All 97 stock geometries fit their declared sheet | `Every_legacy_label_preset_fits_its_declared_sheet` | pass |
| Two defective A4 stocks never offered | `Label_stock_catalogue_flags_the_two_defective_A4_definitions_and_never_offers_them` | pass |
| Label and envelope print the legacy single line with five literal spaces | `Label_report_uses_the_exact_5267_stock_geometry`, `Envelope_report_uses_the_legacy_single_print_line` | pass |

## 5. Generator vs viewer vs fonts

- **Generator (HTML/CSS → headless Edge).** Page size, orientation and margins are emitted as
  physical millimetres (`@page { size: …mm …mm }`, `padding: …mm`). The PDF page box confirms
  the sheet. Content direction is handled by `dir="rtl"` plus `unicode-bidi: plaintext`; the
  label grid is anchored to the physical left edge so a language switch cannot move it.
- **Viewer.** Page boxes are read from the PDF itself, not from a viewer, so the measurement is
  viewer-independent. No viewer-specific rendering is relied on.
- **Fonts.** Arabic displays and prints correctly. The remaining font-related defect is in the
  PDF **text layer**, not the visual page: Edge writes Arabic presentation forms into
  `/ToUnicode`, so search/copy is not faithful. That is a generator/text-layer problem, proven
  by extracting the CMap from the produced file, and is recorded as a **FAIL** in
  `docs/KNOWN-LIMITATIONS.md` §1 and `docs/PDF-ENGINE-DECISION.md`.

## 6. What is not proven

| Item | Status |
|---|---|
| Visual match to an actual legacy printout | **BLOCKED** — no original print sample exists on this machine |
| Physical printer placement / offsets | **BLOCKED** — needs hardware and a calibration sheet |
| Envelope paper actually used (A4 vs C5) | **UNKNOWN** — owner decision |
| Label variants other than the 5267 block | **OPEN** — content layouts not rebuilt |
| PDF Arabic search/copy | **FAIL** — presentation forms in `/ToUnicode` |

**Conclusion.** Page geometry now matches the recovered legacy properties to within 0.12 mm and
the margin transposition is fixed and pinned by tests. Visual and physical parity remain
unproven for the reasons above; this report does not claim otherwise.
