# Main family list (dwr_mainlist) — fixed-coordinate replication

> **Status summary.** The recovered DataWindow geometry is implemented as a dedicated,
> fixed-coordinate A4 landscape layout, with every selected record printed exactly once and
> large families continued onto further pages. The definition-level comparison **passes**.
> Exact visual/physical parity with an original PowerBuilder printout remains **BLOCKED**:
> no original preview, print job, `.psr`, `.prn` or scan exists on this machine. Do not read
> this document as a claim of visual parity.

This document covers the main list only. It does not change the index, labels, envelope or
missing-number reports.

## 1. Recovered DataWindow specification

Everything below comes from `docs/PB-DATAWINDOW-SPEC.json`, parsed from the exported
`dwr_mainlist.srd`, and is also reproduced in `docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md`
section `dwr_mainlist`. The spec file's SHA-256 is
`8BF7C157FE0506606A90D43EBB45449F3F2A1AA3B83D50D87DE1A8A9B44BFA49`.

| Property | Recovered value | Confidence |
|---|---|---|
| DataWindow | `dwr_mainlist` (window `w_mainlist`) | Confirmed |
| Units | `units=0` (PowerBuilder units) | Confirmed |
| Paper | code `9` (A4) | Confirmed (code), A4 mapping strong inference |
| Orientation | `2` (landscape) | Confirmed by the code |
| Margins L/R/T/B | 200 / 110 / 96 / 96 (1/1000 inch) | Confirmed |
| Margins in mm | 5.08 / 2.79 / 2.44 / 2.44 | Arithmetic |
| Page header height | 212 units | Confirmed |
| Group header height | 380 units | Confirmed |
| Detail height | 124 units | Confirmed |
| Page footer height | 88 units | Confirmed |
| Group | `(subcatg_sn, name_ctg, name_s_ctg)`, `newpage=yes` | Confirmed |
| Row number | `cumulativeSum(1 for group 1)` | Confirmed |
| Footer | `'صفحة ' + page()` | Confirmed |
| Retrieve filter | `name.mark = '1'` | Confirmed |
| Retrieve order | `subcatg.sn`, `name.ctg`, `name.s_ctg`, `name.full_name` | Confirmed |
| Name expression | `trim(name.mr) + ' ' + trim(name.full_name) + '     ' + trim(name.last_word)` | Confirmed |

### Object geometry and typography

| Object | Band | x | y | w | h | Face | Pt | Weight | Charset | Align |
|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| `st_coname` (empty) | header | 1317 | 8 | 37 | 80 | Arial (Arabic) | 12 | 700 | 178 | 2 |
| `today()` compute | header | 9 | 112 | 393 | 72 | Arial (Arabic) | 10 | 700 | 178 | 0 |
| report title | header | 1079 | 104 | 1408 | 96 | Arial (Arabic) | 16 | 700 | 178 | 2 |
| print-date label | header | 421 | 116 | 507 | 64 | Arial (Arabic) | 10 | 700 | 178 | 0 |
| `name_s_ctg` | header.1 | 73 | 12 | 736 | 120 | Simplified Arabic | 14 | 700 | 178 | 2 |
| `name_s_ctg_t` | header.1 | 823 | 12 | 293 | 108 | Simplified Arabic | 14 | 700 | 178 | 2 |
| `name_ctg` | header.1 | 1179 | 12 | 649 | 108 | Simplified Arabic | 14 | 700 | 178 | 1 |
| `name_ctg_t` | header.1 | 1842 | 12 | 174 | 108 | Simplified Arabic | 14 | 700 | 178 | 2 |
| `subcatg_sn` | header.1 | 2075 | 12 | 302 | 108 | Simplified Arabic | 14 | 700 | 178 | 2 |
| `subcatg_sn_t` | header.1 | 2391 | 12 | 265 | 108 | Simplified Arabic | 14 | 700 | 178 | 2 |
| `subcatg_recom_by` | header.1 | 818 | 136 | 1573 | 108 | Simplified Arabic | 14 | 700 | 178 | 1 |
| `:بواسطة` | header.1 | 2405 | 124 | 256 | 124 | Simplified Arabic | 14 | 700 | 178 | 1 |
| `subcatg_intro_by` | header.1 | 823 | 256 | 1563 | 108 | Simplified Arabic | 14 | 700 | 178 | 1 |
| `:بمعرفة` | header.1 | 2405 | 248 | 261 | 124 | Simplified Arabic | 14 | 700 | 178 | 1 |
| `subcatg_intro_dt` | header.1 | 14 | 256 | 425 | 108 | Simplified Arabic | 12 | 700 | 178 | 0 |
| `:تاريخ الادخال` | header.1 | 453 | 256 | 366 | 108 | Simplified Arabic | 12 | 700 | 178 | 0 |
| header.1 top rule | header.1 | 0 | 0 | 2679 | pen 5 | — | — | — | — | — |
| header.1 bottom rule | header.1 | 0 | 376 | 2679 | pen 5 | — | — | — | — | — |
| `compute_0005` (name) | detail | 9 | 4 | 2322 | 112 | Simplified Arabic | 14 | 700 | 178 | 1 |
| row number | detail | 2350 | 4 | 329 | 112 | Arial | 12 | 700 | 0 | 1 |
| page footer | footer | 14 | 4 | 567 | 80 | Arial (Arabic) | 10 | 700 | 178 | 0 |

Alignment codes are PowerBuilder's: `0` left, `1` right, `2` centre. The six row-1 group-header
cells (`name_s_ctg`, `name_s_ctg_t`, `name_ctg`, `name_ctg_t`, `subcatg_sn`, `subcatg_sn_t`)
carry `border="2"` (a simple box); the introduction rows do not. The DataWindow source does not
store the box pen width, so the renderers use 0.2 mm and that width is recorded as a
renderer inference, not a recovered number. The hidden `name_full_name` object
(`visible="1~t0"`, x=2016, y=60, 41 × 44) is not printed, exactly as in the DataWindow.
`st_coname` carries an empty string in the recovered source and `w_mainlist.open` leaves the
line that would set it commented out, so it is not rendered.

The two header.1 rules run from x=0 to x=2679. That right-hand end is the design width.

### Why 1 unit = 0.107925 mm

`units=0` means PowerBuilder units; it does **not** mean 1/1000 inch. The DataWindow's design
width is 2679 units. On the recovered A4 landscape page the printable width is
297 − 5.08 − 2.79 = 289.13 mm. Mapping the recovered design width onto that printable width
gives:

```
scale = 289.13 / 2679 = 0.1079245987 mm per unit
212 units = 22.880 mm   page header
380 units = 41.011 mm   group header
124 units = 13.383 mm   detail row
 88 units =  9.497 mm   footer
```

This is a **strong inference**, not a value stored in the DataWindow: the PBL has no print
scale property. It is consistent with the recovered text metrics — the 16 pt title fits its
96-unit (10.361 mm) object, 14 pt text fits the 108/112-unit objects, and the group header's
three rows fit the 380-unit band. Treating the numbers as 1/1000 inch would put a 14 pt line
in a 3.15 mm row and is rejected. The preview control in `w_print_anc` is 2880 × 1564 PBU;
at this scale it is about 311 × 169 mm, close to an A4 portrait/landscape page, whereas a
2:1 vertical scale would make it only 84 mm tall and would not be a usable print preview at
100 %. The exact scale still needs confirmation from an original printout (§3).

## 2. New implementation

| Piece | Location |
|---|---|
| Fixed-page document model | `src/DawatiHub.Documents/DocumentModel.cs` (`FixedPagesBlock`, `FixedPage`, `FixedText`) |
| Recovered geometry and pagination | `src/DawatiHub.Documents/LegacyMainListLayout.cs` |
| Report selection/order | `src/DawatiHub.Documents/ReportService.cs` (`BuildMainListAsync`) |
| Paged retrieval | `src/DawatiHub.Application/IDataStore.cs`, `src/DawatiHub.Infrastructure/SqliteDataStore.cs` (`GetAllSelectedAsync`) |
| HTML/PDF positions | `src/DawatiHub.Documents/HtmlDocumentRenderer.cs` |
| Editable Word positions | `src/DawatiHub.Documents/DocxDocumentRenderer.cs` (page-anchored `w:framePr`) |
| Synthetic print fixture | `tools/MainListFixture` |

The main list is no longer built from `HeadingBlock`, `ParagraphBlock` and `TableBlock`.
Each page is a `FixedPage` carrying absolutely positioned `FixedText` objects and `FixedRule`
lines. The 18 printed text/compute objects, the two recovered header.1 rules and the six `border="2"`
row-1 cells are placed at their own coordinates. The HTML page is 297 × 210 mm with zero padding and
`@page { size: 297mm 210mm; margin: 0 }`; each item is placed with physical
`left`/`top`/`width`/`height` in millimetres. Word uses a page-anchored frame per object with
the same coordinates in twips; the rules become one-twip frames with a 1.5 pt bottom border.

The HTML uses `white-space: pre` and the DOCX uses `xml:space="preserve"`, so the five literal
spaces in the legacy name expression survive. Mixed Arabic/English names use `dir="auto"` /
the first-strong-character rule; no bidi control characters are inserted and no text is
reversed.

### Pagination

```
first-page capacity  = floor((205.12 − 22.880 − 41.011 − 9.497) / 13.383) = 9
continuation capacity = floor((205.12 − 22.880 − 9.497) / 13.383) = 12
```

- Every family starts on a new page (`newpage=yes`).
- The page header and footer repeat on every page.
- The group header prints once, on the first page of its family.
- A family of 10–21 names uses two pages; 22–33 uses three; and so on.
- The row number restarts at 1 for each family (`cumulativeSum … for group 1`) and continues
  across that family's continuation pages; it does not restart on page 2.

The builder validates every item against the sheet and the footer, and throws rather than
silently dropping an object. It also reconciles `RecordCount` with the input name count.

## 3. Original vs new print comparison

| Comparison | Result |
|---|---|
| Original print preview or printout | **BLOCKED** — the legacy application is on another laptop; no path, credentials or VM are available here |
| Side-by-side visual overlay | **BLOCKED** — requires the original artifact |
| Recovered object → generated coordinate | **PASS (definition level)** — asserted against the embedded spec in `DocumentTests.Main_list_places_every_recovered_object_at_its_physical_coordinate` and `Main_list_constants_come_from_the_recovered_dwr_mainlist_spec` |
| Recovered band heights → mm | **PASS (arithmetic)** — 212/380/124/88 → 22.88/41.011/13.383/9.497 mm |
| A4 landscape page box | **PASS** — Edge PDF `/MediaBox` 841.89 × 595.28 pt; Word section `w:pgSz` 16838 × 11906 twips, landscape |
| Visual parity | **BLOCKED** |
| Physical printer placement | **BLOCKED** — needs the printer, stock and a calibration sheet |

The acquisition procedure is in `docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`. No row above
may be reported as a visual pass until an original sample exists.

## 4. Typography comparison

| Recovered face | Installed on this host | Renderer resolution | PDF evidence |
|---|---|---|---|
| `Arial (Arabic)` | no family of that name; Arial is installed | recovered face first in CSS; **Arial** in Word; documented alias in `LegacyMainListLayout.FontSubstitutions` | `AAAAAA+Arial-BoldMT` subset embedded |
| `Simplified Arabic` | yes (`simpo.ttf`, `simpbdo.ttf`) | used exactly | `BAAAAA+SimplifiedArabic-Bold` subset embedded |
| `Arial` | yes (`arial.ttf`, `arialbd.ttf`) | used exactly | `Arial-BoldMT` subset embedded |

The recovered `charset="178"` (Arabic) is represented by Unicode text plus the complex-script
font slot and RTL run properties in DOCX, and by `dir`/`unicode-bidi` in HTML; no legacy code
page is used, and the stored Arabic is never converted to presentation forms.

`Segoe UI` is **not** used for print objects. It remains the modern UI font only. The recovered
sizes 16 / 14 / 14 / 14 / 12 / 10 pt and the 700 weights are asserted by
`DocumentTests.Main_list_uses_the_recovered_print_fonts_and_an_explicit_legacy_alias` and the
DOCX `w:sz` checks. The label reports' `Monotype Koufi` and `MCS Arafat S_U normal.` are still
missing; they are not used by the main list.

## 5. Pagination comparison

A synthetic fixture (`tools/MainListFixture`, all rows invented) contains families of 3, 9,
10, 30 and 2 names. Exported through the same pipeline as the desktop:

| Family | Names | Pages | Observation |
|---|---:|---:|---|
| small | 3 | 1 | group header, three rows, footer |
| first-page limit | 9 | 1 | exactly nine rows, footer clear |
| continuation | 10 | 2 | nine rows, then one row numbered 10 |
| large | 30 | 3 | 9 / 12 / 9 rows, numbers 1–30 continuous per family, group header only on page 1 |
| other | 2 | 1 | new page after the previous family |

The fixture export produced **8 pages** in Edge PDF and **8 pages** in Word's DOCX→PDF export.
See `D:\DawatiForensics\working\mainlist-phase5\fixture-mainlist.pdf` and
`fixture-mainlist-word.pdf` (outside Git; synthetic rows only).

## 6. Record completeness proof

- `GetAllSelectedAsync` counts the selected set inside one read transaction and reads it in
  pages of 2,000 (configurable for tests). There is no 5,000-row ceiling and no `LIMIT` that
  can silently stop the report.
- `LegacyMainListLayout.Build` increments `RecordCount` by the rows it actually lays out and
  throws if it differs from the input count.
- `ReportService.BuildMainListAsync` repeats the reconciliation against the selected rows.
- Tests:
  - `Main_list_prints_every_record_once_beyond_five_thousand`: 5,001 names → 5,001 detail
    names, 5,001 distinct numbers, 417 pages (9 + 416 × 12).
  - `Store_reads_more_than_five_thousand_selected_rows_without_truncation`: 5,001 rows inserted
    through SQLite, read back through the paged store, then rendered to 417 pages.
  - `Main_list_prints_only_marked_names_and_never_revives_archived_ones`.
  - `Main_list_uses_the_legacy_order_serial_then_category_then_family_then_name`.
  - `Main_list_starts_every_family_on_a_new_page_and_repeats_only_the_page_header`.
  - `Main_list_never_places_text_outside_the_A4_sheet_or_under_the_footer`.
  - `Main_list_reports_an_overlong_name_instead_of_dropping_the_record`.

Ordering follows the recovered `ORDER BY subcatg.sn, name.ctg, name.s_ctg, name.full_name`.
The legacy database collation is still **BLOCKED** (`docs/DATABASE-VARIANTS.md`), so the
byte-ordinal tie-breaking of SQLite is deterministic but not proven identical to SQL Anywhere
for every Arabic string. This is a known evidence gap, not a silent assumption.

## 7. Missing fonts and unresolved printer differences

| Item | Status |
|---|---|
| Arial and Simplified Arabic installed | **PASS** — verified in `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts` |
| `Arial (Arabic)` exact family | **PARTIAL** — not a distinct installed family; explicit Arial alias recorded |
| Original printer, driver and stock | **BLOCKED** — no hardware path or original job |
| Printer-specific offsets / calibration sheet | **BLOCKED** |
| Word visual round-trip | **PARTIAL** — 8 pages and correct text layer, but no page-image comparison |
| Edge PDF Arabic logical text | **FAIL** — 36 presentation-form mappings vs 30 base letters in the fixture PDF; search/copy remains unreliable |
| Word DOCX → PDF Arabic text | **PASS (measured)** — 73 base Arabic mappings, 0 presentation forms |

A long name that exceeds the recovered 2322-unit column is reported in
`FixedPagesBlock.Warnings`; the record is still emitted. The legacy column clips the overlong
glyphs, and that clipping behaviour is preserved rather than hidden.

## 8. Status matrix

| Claim | Status |
|---|---|
| Recovered `dwr_mainlist` object coordinates are used, not screenshot estimates | **PASS** |
| Exact fixed-coordinate HTML page | **PASS** |
| Exact fixed-coordinate editable Word frames | **PASS (structure + page count)**; visual review **NOT TESTED** |
| A4 landscape paper, margins, bands | **PASS (definition level)** |
| Recovered fonts, sizes, weights, charset | **PASS**; one documented alias |
| One page start per family and continuation of large families | **PASS** |
| Every selected record printed exactly once, >5,000 records | **PASS (automated)** |
| Five literal spaces and logical Unicode preserved | **PASS** |
| Arabic, English and mixed names | **PASS (logical/HTML)**; physical font appearance **BLOCKED** |
| Original visual/physical parity | **BLOCKED** |
| PDF logical Unicode text | **FAIL (Edge)** / **PASS (Word DOCX→PDF, measured)** |

**Next safe step:** capture one original `dwr_mainlist` print preview and printed page with the
synthetic fixture (or an owner-approved non-sensitive sample), then compare coordinates,
baselines, column edges, band heights and page breaks using the procedure in
`docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`. Until then, the correct status is
**geometry implemented, visual parity BLOCKED**.
