# Print geometry evidence recovered from `pblab60.ini`

**Source:** `pblab60.ini`, 26,668 B, SHA-256 `e1de30a5…e7dd2`, byte-identical in `marriage-oct23`, `marriage-apr24` and both `backup\` copies.
**Full report:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\document-engineer\LABEL-GEOMETRY-EVIDENCE.md`
**Data:** `…\label-stocks.csv` (97 rows), `…\label-stocks.json`
**Parsers:** `…\parse_pblab60.py`, `…\verify_a4_conversion.py`

---

## 1. Why this matters

This file is the only surviving record of the physical label stocks the business actually used. It converts "we printed labels" into measurable page geometry — a prerequisite for any faithful replacement, and something that cannot be reconstructed from guesswork later.

## 2. Format decoding

| Element | Finding | Confidence |
|---|---|---|
| Structure | one `[labels]` index section + one section per stock; **97 entries, 97 sections, 0 orphans, 0 duplicates** | CONFIRMED |
| Keys | `units, sheet, columns, rows, columns.spacing, rows.spacing, top_margin, bottom_margin, left_margin, right_margin, height, width, shape` | CONFIRMED |
| **Page size** | **not stored** — always derived: `cols·w + (cols−1)·gutter + left + right` (same for height) | CONFIRMED |
| `units=2` | **0.001 inch** — proven on Avery 5160 → exactly 8.500 × 11.000 in | CONFIRMED (75 stocks) |
| `units=3` | **0.01 millimetre** — proven on L7160/L7167 → exactly 210.000 × 297.000 mm | CONFIRMED (22 stocks) |
| `sheet=1` everywhere | meaning unknown | UNKNOWN |

### Orchestrator's independent verification
Raw text of `[Laser-A4 Address 3.81 x 6.35 L7160]`:

```
units=3  sheet=1  height=3810  width=6350  columns=3  rows=7
top_margin=1588  bottom_margin=1442  left_margin=720  right_margin=720
columns.spacing=255  rows.spacing=0  shape=roundrectangle(447,447)
```

Independent arithmetic: width `3×63.50 + 2×2.55 + 7.20 + 7.20 = 210.00 mm`; height `7×38.10 + 15.88 + 14.42 = 297.00 mm`. **Exact.** The decode is reproducible, not asserted.

## 3. Results

| Class | Count | Note |
|---|---:|---|
| Total label stocks | 97 | |
| **Exactly A4 (210.000 × 297.000 mm)** | **20** | max deviation 0.0000 mm |
| Named A4 but defective | 2 | see §4 |
| Exactly US Letter | 39 | |
| Other sizes | 38 | 30 of them pin-fed continuous stationery |

## 4. Two defective stocks — proven, and preserved as-is

Both are single-value defects, demonstrable by exact arithmetic. They are **legacy data defects, not parser errors**, and must be preserved rather than silently "corrected":

| Stock | Symptom | Cause | Fix would be |
|---|---|---|---|
| `L7164` | cell height `71.67` → page 295.80 mm | digits transposed; sibling `L7664` uses `71.97` | `71.97` → exactly 297.00 mm |
| `L7656` | left margin `55.60` → page 260.04 mm | factor-of-ten slip | `5.56` → exactly 210.00 mm |

## 5. What is absent — and why it matters

| Absent | Consequence |
|---|---|
| **Any envelope stock** | `w_envelope1` must carry its own paper size elsewhere. Envelope geometry is **BLOCKED** on PBL export. |
| Paper size field | Derived only — never trust a stored value, always recompute. |
| Orientation | Not stored per stock. |
| Printer offsets / calibration | None. Physical printer offsets must be re-established by a calibration sheet. |
| DPI | Not stored. |
| **Any Arabic font or charset** | `pbfnt60.ini` holds only four Latin substitutions. Arabic font evidence (`Arial (Arabic)`, `Simplified Arabic`, charset 178) exists **only** in PBL/window strings — unverified, blocked on export. |

**Margins are hand-tuned to ±0.001 in to force exact page fill.** They must be reproduced verbatim, not rounded to "nice" values — rounding would shift every label on the sheet.

## 6. Legacy backup behaviour (config evidence)

`BACKUP.BAT` (70 B) does exactly:

```bat
del marriage.zip
pkzip marriage marriage.db
copy marriage.zip a:
```

It **deletes the only archive before creating the next one**, writes beside the live database, and copies to `A:` without checking status. It does not back up the EXE, PBL/PBD, runtime, configuration or any schema export. This is not preservable behaviour and must not be carried forward. (It is also the direct explanation of the B→C database pair — see `DATABASE-VARIANTS.md`.)

## 7. Confidence summary

| Statement | Confidence |
|---|---|
| 97 stocks parsed with zero orphans/duplicates | CONFIRMED |
| `units=2` = 0.001 in, `units=3` = 0.01 mm | CONFIRMED (proven on named commercial stocks) |
| 20 stocks derive exact A4 | CONFIRMED BY ARITHMETIC |
| 2 A4-named stocks are defective legacy data | CONFIRMED BY ARITHMETIC |
| No envelope stock present | CONFIRMED (absence) |
| Which stock each `w_label*` window used | **BLOCKED** — needs `.srd`/`.dwo`/`.srw` export |
| Envelope paper size | **BLOCKED** |
| Arabic fonts/charset actually used | **BLOCKED** |

## 8. Not achieved

**No printing parity has been demonstrated.** Nothing has been generated, rendered or printed. This document records input geometry only; it is not proof that a replacement can print it correctly.
