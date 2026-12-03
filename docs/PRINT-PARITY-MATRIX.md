# Print parity matrix

**Status: no row is PASS for visual/physical parity.** The original-reference column is empty
because no legacy printout can be produced on this machine. Definition-level geometry and
automated layout tests are recorded separately; they are necessary evidence, not parity.

Legend: **PASS** = measured against an original artifact; **PARTIAL** = definition/code verified
but at least one required proof missing; **FAIL** = measured defect; **BLOCKED** = no original
artifact/owner decision; **NOT TESTED** = no execution.

| Report / output | Recovered definition | Original reference | New output measured | Visual / physical parity | Status |
|---|---|---|---|---|---|
| Main list (`dwr_mainlist`) | A4 landscape, L/R/T/B 200/110/96/96, bands 212/380/124/88, group by family `newpage=yes`; scale 0.107925 mm/unit (**strong inference**) | **none** | `/MediaBox` 297.01 × 209.89 mm; fixed pages; synthetic fixture 8 pages; 30-name family 9/12/9 across 3 pages; 5,001 names → 417 pages; every record reconciled | **BLOCKED** | **PARTIAL** — fixed geometry and completeness pass; visual parity not claimed |
| Index (`dwr_index`) | A4 landscape, 400/110/96/96, bands 328/92/120 | **none** | 297.01 × 209.89 mm; margins asserted | **BLOCKED** | **PARTIAL** |
| Missing numbers (`dw_missing_sno`) | A4 landscape, 110/110/96/96, bands 280/88 | **none** | 297.01 × 209.89 mm; gaps/duplicates tested | **BLOCKED** | **PARTIAL** |
| Envelope (`dwr_envelope1`) | A4 portrait 110/110/96/96; menu says C5 | **none** | C5 landscape 228.94 × 161.88 mm | **BLOCKED** | **BLOCKED-OWNER** (A4 vs C5) |
| 5267 labels (`dwr_label1`) | absolute 5.5 × 1.0 in, 6 × 1, Monotype Koufi 20 pt | **none** | 139.7 × 25.4 mm; 6 rows; font name in HTML/DOCX | **BLOCKED** | **PARTIAL** |
| Label 1x7 (`dwr_label1x7`) | A4 landscape, detail 580, compute 2523×216, MCS Arafat 24 pt | **none** | design/font in HTML/DOCX; stock is print-time | **BLOCKED** | **PARTIAL** |
| Label 2 (`dwr_label2`) | A4 landscape, detail 608, compute 2921×288, MCS Arafat 24 pt | **none** | design/font in HTML/DOCX; stock is print-time | **BLOCKED** | **PARTIAL** |
| Label 2 new (`dwr_label2_new`) | A4 landscape, detail 484, compute 2770×248, Simplified Arabic 23 pt | **none** | design/font in HTML/DOCX; stock is print-time | **BLOCKED** | **PARTIAL** |
| Label 3 / `dw_labelx2` | A4 landscape, detail 712, two computes 1710×128, Simplified Arabic 14 pt, `rows_per_detail=2` | **none** | not implemented | **BLOCKED** | **BLOCKED-OWNER** (stock/two-up) |
| PDF Arabic text layer | — | legacy PDF **none** | Edge: 69/120 presentation-form mappings; 0/25 names findable; Word alternative base letters, visual order | **FAIL** | **FAIL** |
| Editable DOCX | — | legacy DOCX **none** | OpenXML RTL/page properties and recovered label fonts asserted; Word 2021 opens/exports | **BLOCKED** (no owner visual review) | **PARTIAL** |
| Physical printer calibration | — | **none** | no calibration sheet or real print | **BLOCKED** | **BLOCKED** |

## What is proven

- Recovered paper, orientation, margins, band heights, grouping and label fonts are transcribed in
  `docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md` from the `.srd` source.
- `LegacyInventoryTests` checks the recovered declarations against the code; `DocumentTests` checks
  page boxes, margins, pagination, the single print line and the recovered label fonts.
- A4, 5267, label 1x7/2/2new and the recovered fonts are represented in the document model and both
  renderers.
- `dwr_mainlist` is now a dedicated fixed-coordinate layout, not a flowing table: every recovered
  object has its own physical position, the first page holds 9 rows and each continuation 12, and
  the builder refuses to drop an object or a record. See `docs/MAIN-FAMILY-LIST-REPLICATION.md`.

## What is not proven

- That any printed page matches the legacy printout. No original reference exists.
- The `units=0` main-list scale of 0.107925 mm/unit is a strong inference from the 2679-unit
  design width and the 289.13 mm printable width. It is not stored in the DataWindow and has not
  been confirmed against an original printout.
- The physical label stock used with the live label windows. The stock was selected in the printer
  driver and is not in the PBL.
- Glyph appearance for Monotype Koufi and MCS Arafat: neither font is installed on this machine.
- PDF copy/search fidelity: the Edge text layer remains defective.
- Printer-specific offsets and calibration.

## Owner questions

1. Which physical label stock was used with `w_label1x7`, `w_label2`, `w_label2_new` and
   `w_label3`?
2. For `w_label3` / `dw_labelx2`, what was the two-up row/column arrangement?
3. Was the envelope A4 portrait or C5?
4. Can the original licensed fonts (Monotype Koufi, MCS Arafat) be supplied for installation and
   embedding review?
5. Which historical database snapshot is authoritative?

Until these are answered and original output is captured, no row above may be promoted to PASS.
