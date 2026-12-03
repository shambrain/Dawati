# Phase 2A — Document export results

**Full reports:** `…\Dawati-Forensics\reports\document-engineer-phase2a\` and `…\document-engineer-phase2b\`
**Artifacts:** `…\spikes\documents-phase2a\out\` (+ `roundtrip\`), `…\spikes\documents-phase2b\`
**No printing occurred.** No printer was touched; `ActivePrinter` was never changed.

---

## 1. Headline: one requirement PASSES, one FAILS

| Requirement | Result |
|---|---|
| A4 geometry, vector text, embedded fonts | **PASS** — 21/21 drawn cells, max delta **0.0001 mm** |
| Arabic shaping | **PASS 8/8** — 101 form checks, **0 mismatches** |
| DOCX opens in real Microsoft Word without repair, editable, Arabic correct | **PASS** — 21/21 cell names equal **by code point** |
| **Arabic PDF text extraction returns logical order** | **FAIL — 1/8 pass, 7/8 visual order** |

That last row is the important one, and it is a **gate failure**, not a cosmetic defect.

**And it is worse than "wrong order".** Arabic returns as **Presentation Forms in painted order**, with the first divergence at code point 0 for *every* Arabic fixture. `NFKC` normalisation alone is insufficient, and **five of the seven failing fixtures cannot be reconstructed into logical text by any positional reordering**. There is no post-processing fix. The PDF as produced is not searchable Arabic — it is a picture of Arabic made of text operators.

## 2. Verified by independent parsing (Orchestrator)

| Check | Measured |
|---|---|
| PDF `/MediaBox` | 595.276 × 841.890 pt = **210.000 × 297.000 mm** |
| PDF image XObjects | **0** — nothing rasterised |
| PDF embedded fonts / ToUnicode CMaps | 2 / 2 |
| DOCX `w:pgSz` | `11906 × 16838` = **210.009 × 297.004 mm** (+0.0086 / +0.0036 mm) |
| DOCX RTL surface | `w:bidi`×19, `w:rtl`×18, `w:cs`×18, `w:szCs`×43 |
| DOCX grid | fixed table layout, 7 exact row heights, **`w:bidiVisual` absent** (correct) |
| DOCX validator | **0 errors** |

## 3. Real Microsoft Word round-trip — PERFORMED

Word 16.0 build 16.0.19127 (Office Pro Plus 2019), driven by COM on a **copy**, invisible, macros force-disabled, `OpenAndRepair := $false` so Word could not silently fix anything.

| Fact | Observation |
|---|---|
| Repair prompt | **None.** Opened in 755 ms. `doc.Saved = True` **immediately** after open — a repaired document loads dirty, so this is positive evidence. `ProtectedViewWindows.Count = 0` |
| File unchanged by open | SHA-256 identical across open → export → edit → undo → close |
| Arabic rendered | **Yes** — 8/8 fixtures verbatim in logical order via `Range.Text`; 271 Arabic code points; Word's own PDF export has **0 image XObjects**; visual render shows joined forms, mirrored parentheses and harakat, no tofu |
| Still editable | **Yes** — `InsertAfter` applied, read back, `Undo()` restored exactly. Real 7×3 table, live `PAGE`/`NUMPAGES` footer |
| Read-only / protected | **No** — every protection flag false. PageSetup reported 210.0086 × 297.0036 mm; 1 page |

**This is a genuine Word round-trip, not an XML inference.**

### Root cause found for a left-alignment defect
Word resolves `w:jc` **logically inside a `w:bidi` paragraph**, so `val="right"` means *end* = physical **left** for RTL. A/B on one attribute, same renderer:

- `w:jc="right"` → cell text at x 6.101–40.035 mm (visually wrong)
- `w:jc="start"` → x 34.294–67.398 mm (right-aligned, correct)

The exporter now emits `start` for RTL paragraphs. Residual: right-aligned text ends ~3.3 mm inside the model's content box; cause unproven.

## 4. The PDF extraction failure — why it changes the engine decision

Eight fixtures were rendered and then extracted back. **Only one extracted in logical order; seven extracted in visual order.**

For a name-printing product this is disqualifying: a PDF whose Arabic cannot be copied or searched as typed fails the stated requirement *"selectable/searchable text … extraction returns the intended logical content"*.

**Consequence: QuestPDF does not pass the extraction gate.** It remains a viable *renderer* (geometry, shaping, fonts all good) but not as-is for searchable Arabic PDF.

### Options now open
1. **Chromium via Playwright 1.65.1 (MIT)** — best shaping; extraction order must be measured, it is known to be variable.
2. **iText + pdfCalligraph** — purpose-built for Arabic including extraction; commercial add-on plus a runtime licence component.
3. Keep QuestPDF for print-only output and produce the searchable copy by another route — two engines, two failure modes; not recommended.

**No engine is selected.** The next step is to run the same eight fixtures through the Chromium path and compare extraction results head-to-head.

## 5. Geometry against the real legacy stock

The sheet reproduces **L7160**: 3 × 7 cells of **63.50 × 38.10 mm**, h-gutter **2.55 mm**, v-gutter 0, margins L/R **7.20 mm**, T **15.88 mm**, B **14.42 mm**.

Measured: **21/21 drawn cell rectangles against the model, maximum absolute delta 0.0001 mm**; row pitch exactly 38.1000 mm × 6; **0 of 21 cells overflow**; the long fixture wraps to 2 lines.

**Independent validation of the label decode:** all **97** recovered presets were re-closed arithmetically on their own paper, and all **20** A4 presets close on 210 × 297 mm. This confirms the Phase 1 `pblab60.ini` decoding against the same arithmetic the exporters use — two independent paths agreeing.

The two **defective** legacy stocks are preserved, not corrected: `L7164` (cell height 71.67 → 295.80 mm; digit transposition) and `L7656` (left margin 55.60 → 260.04 mm; factor-of-ten slip).

## 5a. Arabic shaping — proven, not assumed

Shaping passed on measured evidence rather than appearance:

- **96 of 107** joinable clusters changed glyph id versus a forced-isolated control (U+200C), proving shaping is actually applied.
- **101 form checks, 0 mismatches**, cross-checked against an independent Unicode joining model.
- Glyph names (`uni0644.init`/`.medi`) and cmap forms (`U+FEEA HEH FINAL`) agree.
- **3 lam-alef clusters each collapsed 2 code points → 1 glyph.**
- Harakat are zero-advance with positive y-offsets; shadda+fatha compose.
- **0 `.notdef`, 0 missing coverage.** Arabic-Indic and ASCII digits use disjoint glyph sets and are not mirrored.

Rendered plates exist but are labelled **visual-only** — the pass rests on glyph ids and metrics, not on looking right.

## 6. Proven / not proven

**Proven by execution:** A4 exact in both formats · vector text, embedded fonts, ToUnicode present · valid editable DOCX · real Word open with no repair and no modification · Word renders Arabic correctly and the text stays editable · RTL property set complete · fixed label grid expressible · one model drives both exporters.

**Not proven:** **logical-order extraction for Arabic PDF (fails)** · physical print alignment · 100 % calibration on real stock · envelope geometry · multi-sheet labels · LibreOffice (not installed) · font embedding in DOCX (Word substituted because Noto is not installed on the host) · the 3.3 mm DOCX residual.

**No printing parity is claimed. No engine is selected.**
