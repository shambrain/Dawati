# Original-vs-new comparison matrix

**Original column: BLOCKED.** No legacy printout, `.psr`, `.prn` or legacy PDF exists on this
machine. "Recovered declaration" is the PowerBuilder property, which is evidence of *intent*, not
proof of the page the printer produced. No row may be promoted to PASS on declaration alone.

| Report | Property | Original | New (measured) | Status |
|---|---|---|---|---|
| Main list | Paper | A4 landscape (declared, paper code 9) | 841.92 × 594.96 pt = 297.01 × 209.89 mm | **BLOCKED** (no original page) |
| Main list | Margins L/R/T/B | 5.08 / 2.79 / 2.44 / 2.44 mm (declared 200/110/96/96) | Same values in `PageSetup.LegacyMainList`; asserted by test | **BLOCKED** (declaration matches, output unproven) |
| Main list | Pagination | one page per family (group `newpage=yes`) | 6 families → 6 pages (test) | **BLOCKED** (no original page count) |
| Main list | Column x/width | recovered per object in `PB-DATAWINDOW-SPEC.json` | every recovered column fits the content box (test); the modern table uses a 12 mm + 240 mm layout, not the exact legacy x-positions | **NOT TESTED** (visual) / **PASS** (definition) |
| Main list | Header/footer/band heights | 212 / 88 / 124 (1/1000 in) | recorded and asserted, not rendered with the legacy band heights | **NOT TESTED** |
| Index | Paper | A4 landscape | 297.01 × 209.89 mm | **BLOCKED** |
| Index | Margins | 10.16 / 2.79 / 2.44 / 2.44 mm (400/110/96/96) | Same in `PageSetup.LegacyIndex`; asserted | **BLOCKED** |
| Index | Footer `Page X of Y` | present in legacy footer | not asserted in the new index | **OPEN** |
| Index | Serial caption | legacy mislabel `رقم الصفحة` | deliberately corrected | **RETIRED** (documented) |
| Labels | Stock | `dwr_label1` absolute 5267, 5.5 × 1.0 in, 6 × 1 | 139.7 × 25.4 mm, 6 × 1; Letter sheet | **BLOCKED** (no original sheet) |
| Labels | Print line | `trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)` | identical expression, five literal spaces (test) | **BLOCKED** (no original sheet) |
| Labels | Other variants | `w_label2`, `w_label2_new`, `w_label1x7`, `w_label3` live | content layouts not rebuilt | **OPEN** |
| Envelope | Paper | object A4 portrait; menu "23×16" (C5) | C5 landscape 228.94 × 161.88 mm | **BLOCKED** (owner decision + no original) |
| Envelope | Print line | same single legacy line | identical (test) | **BLOCKED** |
| Missing numbers | Paper/margins | A4 landscape 110/110/96/96 | same; asserted | **BLOCKED** |
| Missing numbers | Content | legacy could hang on duplicates/NULLs | explicit diagnostics; no hang | **PASS** (behaviour, not layout) |
| All | Physical print placement | printer-specific | not calibrated | **BLOCKED** (hardware) |
| All | PDF text layer | unknown (no legacy PDF) | Edge: presentation forms, name not findable (0/25); Word path: base letters, visual order | **FAIL** (Edge) / **measured alternative** |

## How a row becomes PASS

1. An original artifact is registered in `artifact-manifest.csv`.
2. The original and the new artifact are measured by the same method from `README.md`.
3. The values agree within tolerance (0.5 mm for geometry).
4. The result is recorded here with the artifact hashes.

Until then, the honest status is BLOCKED or NOT TESTED, never "looks the same".
