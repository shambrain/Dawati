# Phase 5 — print replication status

**Baseline:** Phase 4.1 `bd07f69`
**Branch:** `work/phase5-print-replication`
**Result: partial.** Recovered label content designs and the print-reference catalogue are
implemented. Exact original-vs-new print parity remains **BLOCKED** because no original
PowerBuilder print environment/output is available on this machine. The Arabic PDF text layer
remains **FAIL**.

This report separates implemented work from evidence that does not exist. It does not claim exact
print reproduction.

---

## 1. Implemented in this phase

### 1.1 Print-reference catalogue

`tools/PrintCatalogue` reads `docs/PB-DATAWINDOW-SPEC.json` (recovered `.srd` metadata) and writes:

- `docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md` — every print DataWindow, units, orientation, paper
  code, L/R/T/B margins, bands, grouping/new-page, columns, retrieve expression, and every object's
  x/y/width/height/font/size/weight/charset/alignment in the original PowerBuilder units.
- `docs/PRINT-CATALOGUE.json` — the same metadata as machine-readable JSON.

The catalogue transcribes 24 DataWindows, including the 11 print reports. Coordinates are not
re-estimated from screenshots.

### 1.2 Recovered label content designs

`LabelDesigns` now carries the live one-line designs with the recovered typography:

| Design | Legacy object | Font | Size | UI |
|---|---|---|---:|---|
| 5267 6-up | `dwr_label1` | Monotype Koufi | 20 pt | offered |
| Label 1x7 | `dwr_label1x7` | MCS Arafat S_U normal. | 24 pt | offered |
| Label 2 | `dwr_label2` | MCS Arafat S_U normal. | 24 pt | offered |
| Label 2 new | `dwr_label2_new` | Simplified Arabic | 23 pt | offered |
| Label 3 (2-up) | `dw_labelx2` | Simplified Arabic | 14 pt | **not offered** — owner-blocked |

- `ReportRequest` accepts a `LabelDesignKey`; `ReportService.BuildLabelsAsync` puts the design's
  font family, point size and alignment into `LabelGridBlock`.
- The HTML renderer writes the font/alignment inline on each label cell; the DOCX renderer writes
  the corresponding run fonts, complex-script font and half-point size, preserving editability.
- The Documents page has a **Label design** selector next to the existing **Label stock** selector.
- Tests: 102 total. The new tests assert the live design set, the recovered fonts/sizes, the HTML
  font declaration and the DOCX run font/size. Existing 100 tests remain unchanged.

### 1.3 Object disposition

`docs/PB-OBJECT-DISPOSITION.csv` was regenerated from the rules:

| Disposition | Before | After |
|---|---:|---:|
| REIMPLEMENTED | 201 | **233** |
| REIMPLEMENTED-EXTENDED | 24 | 24 |
| OPEN | 44 | **0** |
| BLOCKED-OWNER | 16 | **28** |
| NOT-APPLICABLE | 12 | 12 |

Six one-line live label stems moved from OPEN to REIMPLEMENTED. `dw_labelx2` / `w_label3` moved to
BLOCKED-OWNER; the two dead 1x8/2x7 windows remain BLOCKED-OWNER. The exact owner question is in
`docs/PRINT-PARITY-MATRIX.md`.

### 1.4 UI correction exposed by the work

The custom ComboBox template was not honouring `DisplayMemberPath`, so stock/design/category
selectors displayed CLR type names. It now resolves the selected value through a converter and
gives the value its own content direction. The Documents page shows real stock and design names in
both languages.

### 1.5 Fixed-coordinate main family list

The main list is no longer a generic heading/paragraph/table document. `LegacyMainListLayout`
reproduces the recovered `dwr_mainlist` as a fixed A4 landscape page:

- all 18 printed text/compute objects plus the two header.1 rules and the six `border="2"` row-1
  cells (22 recovered; the empty `st_coname` and the hidden `name_full_name` are correctly not
  printed) are placed at their own millimetre coordinates, with the recovered font, point size,
  weight, charset and alignment;
- the page header, group header, 124-unit detail band and footer are the recovered 212 / 380 /
  124 / 88 units, mapped at 0.107925 mm/unit because 2679 design units fill the 289.13 mm
  printable width (a strong inference, since `units=0` is not 1/1000 inch);
- 9 rows fit the first page of a family and 12 fit each continuation page; the group header
  prints once, the page header/footer print on every page, and the row number restarts at 1 per
  family and continues across continuation pages;
- the retrieve is `mark='1'`, ordered by `subcatg.sn, name.ctg, name.s_ctg, name.full_name`;
- `GetAllSelectedAsync` reads every selected row in pages; the 5,000-name ceiling is removed;
- the builder reconciles the printed row count with the input and throws if an object is outside
  the sheet or under the footer.

HTML uses physical `left/top/width/height` in millimetres and `white-space: pre` (the five literal
spaces survive). DOCX uses page-anchored `w:framePr` frames with the same coordinates; Word 2021
reports 8 pages for the 8-page synthetic fixture. The details and per-claim status are in
`docs/MAIN-FAMILY-LIST-REPLICATION.md`.

## 2. Evidence produced

| Item | Result |
|---|---|
| Build | 0 warnings / 0 errors |
| Tests | **118 / 118** passing |
| Label font metadata — HTML | `font-family:'MCS Arafat S_U normal.'` and `font-size:24pt` asserted |
| Label font metadata — DOCX | `w:ascii="MCS Arafat S_U normal."` and `w:sz w:val="48"` asserted |
| Catalogue | 24 DataWindows / 11 print reports transcribed |
| Dispositions | 297/297 accounted; 0 OPEN; 28 owner-blocked |
| Screenshots | `docs/screenshots/phase4.1/documents-labels-{en,ar}.png` |
| Main-list fixed layout | 18 text/compute objects + 2 rules + 6 bordered row-1 cells (of 22 recovered) at millimetre coordinates; 9/12 pagination; 5,001 names → 5,001 rows / 417 pages |
| Synthetic main-list fixture | 5 families / 54 names → **8 pages** in Edge PDF and Word 2021 DOCX→PDF; 30-name family 9/12/9 |
| Main-list fonts | Edge embeds `Arial-BoldMT` + `SimplifiedArabic-Bold`; no Segoe UI in print objects |
| Word PDF text | 73 base Arabic mappings, 0 presentation forms (the Word alternative remains an owner decision) |
| PDF text layer | **FAIL** — unchanged Edge defect; see `docs/PDF-TEXT-LAYER-DIAGNOSIS.md` |

## 3. Blocked on the original environment

The legacy application is reported to be installed on another laptop. It is not on this machine,
no VM with the legacy runtime is configured here, and no credentials/path are available. Therefore:

- no original print preview, print job, `.psr`, `.prn` or scanned page was acquired;
- no original-vs-new visual or physical comparison can be made;
- no printer/driver record can be filled;
- no label stock mapping can be confirmed from actual output.

The safe acquisition procedure and required fields are in
`docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`. This is a **BLOCKED**, not a failed or passed, gate.

## 4. Additional blocked print facts

- **Label stock mapping:** only `dwr_label1` self-describes a stock (5267). The other label
  DataWindows select A4 landscape and leave the stock to the printer driver. The window names
  (`1x7`, `2x7`, `2x8`) are not proof of the stock used.
- **Label 3 / `dw_labelx2`:** two compute objects side by side plus `rows_per_detail=2`; the two-up
  arrangement and stock are not recorded. Implementing it as a one-line label would be invention.
- **Fonts:** Monotype Koufi and MCS Arafat are **not installed** on this machine; Simplified Arabic
  and Arial are. The new documents carry the correct font names, but exact glyph appearance and
  licensing remain an owner decision.
- **PDF text layer:** Edge still maps shaped Arabic glyphs to presentation forms. Word's DOCX→PDF
  path was measured earlier but its extraction order is visual and it is not adopted. No new PDF
  writer has passed the logical-Unicode test; the failing regression test remains.
- **Word visual review:** Word 2021 opens/exports the DOCX without repair, but the owner has not
  reviewed the visual round trip.

## 5. Acceptance criteria

| # | Criterion | Status |
|---:|---|---|
| 1 | Every applicable object has a justified disposition | **PASS** — 297/297; 0 OPEN; 28 owner-blocked with reasons |
| 2 | All confirmed live label content layouts implemented | **PARTIAL** — six one-line stems implemented; `dw_labelx2`/`w_label3` blocked |
| 3 | Every report has an original reference or a documented block | **BLOCKED** — documented in `PRINT-PARITY-MATRIX.md` |
| 4 | Original and new documents measured visually | **BLOCKED** — no original artifact |
| 5 | Geometry/text/pagination meet physical tolerances | **PARTIAL** — main-list fixed geometry, 9/12 pagination and 5,001-record completeness are automated; physical comparison blocked |
| 6 | Arabic and English render correctly | **PARTIAL** — screen and logical text verified; printed visual parity blocked |
| 7 | PDF copy/search preserves logical Unicode | **FAIL** — unchanged Edge text-layer defect |
| 8 | DOCX editable and passes Word review | **PARTIAL** — fixed frames, recovered fonts, 8-page Word export and 73/73 base-Arabic text mappings pass; owner visual review pending |
| 9 | No original database/source modified | **PASS** — read-only evidence; no legacy binary/database written |
| 10 | Full suite from a clean clone | **PASS** — `8379f12`: 0 warnings, 118/118 tests, nine tools, catalogue/disposition byte-identical, fixture 5/54/8 pages |
| 11 | Evidence and verified bundle updated | **PASS** — this work unit |

## 6. Next safe steps

1. Acquire the original print references using the procedure in
   `PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`; fill the original column in
   `PRINT-PARITY-MATRIX.md`.
2. Ask the owner the five questions in `PRINT-PARITY-MATRIX.md` (stock per window, label 3 two-up,
   envelope A4/C5, fonts, source snapshot).
3. Run the matched-pair comparison on the same printer/driver/paper; do not promote any row to PASS
   without the artifact.
4. Complete a PDF writer that emits cluster-level `/ToUnicode` (or an accepted `ActualText` layer)
   and prove it with at least two independent extractors.
5. Complete the Word visual review of the DOCX, including the recovered label fonts.
6. Re-run the clean-clone build/test and regenerate the handover bundle after any further change.
