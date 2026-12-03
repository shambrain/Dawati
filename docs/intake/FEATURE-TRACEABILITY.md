# Feature traceability matrix — legacy → Dawati

**Purpose:** ensure no legacy workflow is silently lost. Every row must end with either an implemented Dawati capability plus a passing parity test, or a written, business-approved decision to retire it.

**Evidence basis (updated):** PowerBuilder source has now been **recovered**, not merely inventoried. Statuses below reflect recovered source, recovered Arabic UI labels and decoded `pblab60.ini`.

**Status legend:** `CONFIRMED` = read from source/config · `INFERRED` = reconstructed from converging evidence · `UNKNOWN` = not established · `BLOCKED` = needs the database engine or the operator.

**No row may be marked complete on the basis of a mockup, a build, or an agent's summary.**

---

## 1. Core data maintenance

| # | Legacy evidence | Legacy behaviour | Dawati capability required | Parity test | Status |
|---|---|---|---|---|---|
| 1 | `w_main`, `m_main` | Arabic main menu: Data Entry / Selection / Auto Serial / Missing Numbers / Report / Exit | home screen with the same four tasks, permanent language switch | UI test + Arabic/English screenshots | **CONFIRMED** |
| 2 | `w_maincat`, `maincategory` | category CRUD; blank refused; duplicate code refused; delete pre-counts dependents and refuses | CRUD + archive/restore + impact preview | CRUD tests; duplicate/blank rules | **CONFIRMED** |
| 3 | `w_subcat`, `subcategory` | family CRUD; delete does **not** pre-check names, relies on DB refusing; blocks on unsaved changes | manage families; delete shows affected names, defaults to archive | relationship + integrity tests | **CONFIRMED** (app side) / **BLOCKED** (DB behaviour) |
| 4 | `subcatg.intro_by`, `recom_by`, `intro_dt` | headings: ادخلت بوسطة (entered by), بمعرفة (recommended by), تاريخ الأدخال (entry date) | preserve and edit all three incl. null/date round-trip | round-trip test of null/date/text/padded values | **CONFIRMED** (types + labels) |
| 5 | `w_namedetail`, `dw_name` | five name parts, `mr`, `full_name`, `last_word`; `full_name` recomputed on save | preserve all fields; show recompute as a diff, not a silent overwrite | field-by-field round-trip test | **CONFIRMED** |

## 2. Selection and serial numbering

| # | Legacy evidence | Legacy behaviour | Dawati capability required | Parity test | Status |
|---|---|---|---|---|---|
| 6 | `w_selection_category/subcategory/name` | three-stage selection writing `mark` | guided selection with visible step, counts, clear back-navigation | UI tests both languages; count assertions | **CONFIRMED** |
| 7 | `mark char(1)` = `'1'`/`'0'`, set at three levels | print/selection flag, cascaded category → family → name | explicit include/exclude with live count; legacy value kept as history | state persistence; old-flag mapping | **CONFIRMED** |
| 8 | `update subcatg set mark=1 where sn between :fsn and :lsn and ctg = :pctn` | serial-range selection of families | range selection with from/to, preview, stated inclusive boundaries | boundary + empty-range tests | **CONFIRMED** |
| 9 | `w_missing_no_list`, `dw_missing_sno` | computes 1..max gaps in PowerScript | missing-number report incl. **trailing** gaps, safe against duplicates and NULLs | fixtures for leading/interior/trailing/none/duplicate/NULL | **CONFIRMED** — and the legacy algorithm **hangs** on duplicates or NULLs |
| 10 | `w_autosno_change` | **renumbers every family to 1..N per category**, committing per category | dry-run mapping (old→new), explicit confirm, single transaction, audit, undo | exact change set; no-change on cancel; rollback test | **CONFIRMED** — this is not "gap filling" |
| 11 | `REFACTION` (claimed trigger) | *not present in any library* | impact preview; archive by default | delete/restore + audit tests | **CORRECTED** — claim unsupported; DB side **BLOCKED** |

## 3. Output and printing

| # | Legacy evidence | Legacy behaviour | Dawati capability required | Parity test | Status |
|---|---|---|---|---|---|
| 12 | `w_mainlist`, `dwr_mainlist` | one page per family (`newpage=yes`), continuous numbering via `cumulativeSum` | main-list template preserving grouping and numbering | golden output + row/page parity | **CONFIRMED** |
| 13 | `w_index`, `dwr_index` | footer `Page X of Y` (English); serial column mislabelled `رقم الصفحة` | index template; do not reproduce the mislabel | golden output + extraction | **CONFIRMED** |
| 14 | `w_label1..3`, `dwr_label*` | label printing; only `dwr_label1` has an absolute stock (5.5 × 1.0 in, 6×1) | label presets with measured dimensions; explicit stock for the rest | 100% calibration measurement | **CONFIRMED** |
| 15 | `w_label2_new`, `w_label2x7`, `w_label1x7`, `w_label1x8`, `dw_label2x7`, `dw_labelx2`, `dwr_label2x8` | label variants; two are dead code | preserve live variants; ask before reviving dead ones | template + golden-image tests | **CONFIRMED** (incl. dead `w_label1x8`, `w_label2x7`) |
| 16 | `w_envelope1`, `dwr_envelope1` | object says A4 **portrait**; menu says **Envelope 23X16** (C5) | envelope output with confirmed size | calibration + clipping tests | **CONFIRMED object / UNKNOWN intent** — owner must choose |
| 17 | `w_print`, `w_print_anc` | preview with 20/40/60/80/100/200% zoom | preview with page count, zoom, margins, overflow warnings | zoom + navigation tests | **CONFIRMED** (zoom levels) |
| 18 | `pblab60.ini` | 97 label stocks, 2 units, 20 exact A4, 2 defective | recreate still-used stocks as presets | measurement vs `label-stocks.csv` | **CONFIRMED** (fully decoded) |
| 19 | DataWindow print properties | **all reports A4** (paper code 9); landscape except envelope | A4 templates where confirmed | measured PDF geometry | **CONFIRMED** |
| 20 | `Arial (Arabic)`, charset 178 | Arabic-capable fonts in the envelope DataWindow; 11 of 24 DataWindows carry Arabic headings | full Arabic UI + correct Arabic/mixed documents | glyph/IME/BiDi/PDF/DOCX per OS | **CONFIRMED** (fonts) / RTL **partly proven** |

## 4. Infrastructure

| # | Legacy evidence | Legacy behaviour | Dawati capability required | Parity test | Status |
|---|---|---|---|---|---|
| 21 | `AutoCommit=False`, `commit`/`rollback using sqlca` | explicit transaction boundaries, per operation | repositories with explicit transactions | atomicity + rollback tests | **CONFIRMED** |
| 22 | `f_dberror` → `dberror(err_code, err_text)` | error lookup table | localized messages; detail only in filtered logs | error-mapping; no-PII-in-log test | **CONFIRMED** (`dberror` is a real table) |
| 23 | `BACKUP.BAT` | `del` previous zip → `pkzip` → copy to `A:` | versioned, checksummed backup with tested restore | automated backup→restore test | **CONFIRMED** — must not be carried forward |
| 24 | credential in app object | static DB login in `DBParm` | OS-protected local secret; none embedded | CI secret scan | **CONFIRMED** |

## 5. Fields — resolved vs deliberately preserved

| Field | Now known (CONFIRMED) | Still unknown | Rule |
|---|---|---|---|
| `full_name` | `char(130)`; **stored** and a key; recomputed on save as `trim(name_1..5)` joined by spaces, **no final trim** | whether every historical row matches its components | preserve stored value; never silently rewrite |
| `mr` | `char(14)`; **leading honorific**; default `السيد/ `; printed before the name; required | full value set | preserve verbatim |
| `last_word` | `char(10)`; **trailing honorific**; default `المحترم`; printed after the name with five spaces; required | full value set | preserve verbatim |
| `mark` | `char(1)`, domain `'1'`/`'0'`, three-level print tag | whether real data uses only those two values | keep as history; new selection model separate |
| `subcatg.sn` | the **family** serial; renumbered wholesale by the "fill" action | uniqueness, gaps in real data | preserve gaps; never auto-renumber |
| event / year | owner says reused over years | no year column proven | **no year is inferred anywhere** |

## 6. Terminology correction (affects both languages)

The operator's word for the middle level is **`العائلة` — family**, not "subcategory". Establish this early; it changes UI copy, domain class names and every test description.

| Level | Arabic (as used) | Documentation term | Use instead |
|---|---|---|---|
| 1 | فئة | Category | Category |
| 2 | **العائلة** | Subcategory | **Family** |
| 3 | اسم | Name | Name / Invitee (pending owner confirmation) |

> An earlier specialist argued `العائلة` is the *outermost* level. The storage structure disproves it (`subcatg.ctg` references `catg`; selection orders by `subcatg.ctg` then filters `where ctg = :pctn`). The valid part of that objection is retained: conceptually the **family** is the operational unit, even though `فئة` is the parent.

## 7. Modernization additions (explicitly *not* legacy behaviour)

- complete Arabic/English localization with persistent switch and first-run choice
- Unicode search that never mutates stored text
- duplicate **warnings** that never auto-merge
- archive/restore instead of hard delete
- audit trail for edit / delete / serial repair / import / export
- versioned backup with tested restore
- A4 composer with preview and print calibration
- PDF with selectable text and editable DOCX
- accessibility: keyboard-only, visible focus, screen-reader names, scalable text

## 8. Traceability record required per implemented feature

old object + event/line · old SQL and tables/columns · reconstructed rule + confidence · new screen/service/repository · tests with artifact path · owner review and any approved deviation.
