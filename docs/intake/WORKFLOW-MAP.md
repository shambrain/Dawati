# Legacy workflow map

**Basis:** recovered PowerBuilder source (see `POWERBUILDER-RECOVERY.md`), decoded `pblab60.ini`, and recovered Arabic UI labels. Every workflow below cites the object and the mechanism; anything not directly read is labelled.

**Confidence:** `CONFIRMED` = read from source · `INFERRED` = reconstructed from converging evidence · `UNKNOWN` = not established · `BLOCKED` = needs the database engine.

---

## 1. The data model the operator actually works with

```
فئة   Category  (catg)        ctg char(15), mark char(1)
  └── العائلة  Family  (subcatg)   ctg, s_ctg char(20), sn number,
        │                          intro_by char(35), recom_by char(35),
        │                          intro_dt date, mark char(1)
        └── اسم  Name (name)        ctg, s_ctg, full_name char(130),
                                    name_1..name_5 char(26),
                                    mr char(14), last_word char(10), mark char(1)
```

**A deliberate correction to the project documentation:** what `docs/LEGACY-DATABASE-ANALYSIS.md` calls a *subcategory* is, in the operator's own vocabulary, **`العائلة` — the family**. The serial number, "entered by", "recommended by" and entry date all belong to the **family**. Individual names hang under the family.

The domain should be modelled as **Category → Family → Name**, not Category → Subcategory. Arabic UI must say `العائلة`.

> **Specialist disagreement, recorded:** one specialist argued the hierarchy is inverted (family outermost). The structure disproves it: `subcatg` carries `ctg` as a key column referencing `catg`, `dw_selection_subcategory` orders by `subcatg.ctg` then `subcatg.s_ctg`, and selection filters `where ctg = :pctn`. `فئة` is the parent. The specialist's underlying point is still valid and worth keeping: **conceptually the family is the operational unit** — the operator thinks in families even though the storage nests them under a category.

## 2. Application entry and main navigation

| | |
|---|---|
| Objects | `marriage.apl` / `marriage.sra`, `w_main`, `m_main` |
| Behaviour | Connect via SQLCA (`DBMS="ODBC"`, `Database="MARRIAGE.DB"`, `UserID="DBA"`, `AutoCommit=False`, DSN `MARRIAGE`), then open `w_main` with `m_main` |
| Menu structure (recovered, Arabic) | **وحدة الادخال** Data Entry → ادخال الفئة / أدخال أسم العائلة / متفرقات / ادخال أسماء الأفراد · **الاختيار** Selection → اختيار الفئة / اختيار العائلة / اختيار أسماء الأفراد · **Auto Serial NO** · **Missing Number Report** · **التقرير** Report → طباعة الفهرس / طباعة الكشف / طباعة الملصقات / Envelope 23X16 / Label 1 X 8 / Label New 1x2 / Label 1 X 9 / Label 1 x 7 · **خروج** Exit |
| Confidence | CONFIRMED (menu labels, connect parameters with password redacted) |
| Ambiguity | Two menu items are English, not Arabic (`Auto Serial NO`, `Missing Number Report`) — the original is genuinely mixed |

**Dawati requirement:** a home screen exposing the same four tasks in plain language — enter data, select records, maintain numbering, produce outputs — with a permanent language switch. The legacy menu's Arabic wording is the vocabulary to build on; it is already reviewed by use.

## 3. Category maintenance (`فئة`)

| | |
|---|---|
| Objects | `w_maincat`, `maincategory`, `dw_ctg_select` |
| Actions | list, add, edit, delete, navigate |
| Validation | blank category refused (*"Blank Category is not allowed"*); duplicate code refused (*"Duplicate Code"*) |
| Delete | **pre-counts dependent rows**; if any exist, refuses with *"Relevant Data exist, can not delete"*. Then asks *"Are you sure"*, deletes, and on `update()` failure restores the row buffer |
| Transaction | explicit `commit using sqlca`, rollback path on failure |
| Confidence | CONFIRMED |
| Ambiguity | the pre-count query and whether it counts families or names — INFERRED as families |

**Dawati requirement:** CRUD with the same two validations, but deletion becomes **archive** with an impact preview showing affected families and names, plus restore. Never a hard delete from the everyday screen.

## 4. Family maintenance (`العائلة`)

| | |
|---|---|
| Objects | `w_subcat`, `subcategory`, `subcat_help` |
| Fields shown (Arabic headings) | فئة (category), العائلة (family), تسلسل (serial), ادخلت بوسطة (entered by), بمعرفة (recommended by), تاريخ الأدخال (entry date) |
| Delete | **does not pre-check names.** Deletes the family row, calls `update()`, and if `update()` fails restores the buffer and says *"Can not delete, Relavant Data Exist!"* |
| Guard | refuses to operate with unsaved changes: *"Please First save pending updates"* |
| Confidence | CONFIRMED (control handlers + headings) |
| Ambiguity | **BLOCKED** — whether the database *blocks* or *cascades* that delete. The application clearly *expects a refusal*. |

> **This corrects an earlier assumption.** `docs/LEGACY-DATABASE-ANALYSIS.md` asserted a `REFACTION` trigger that deletes related name rows. `REFACTION` **does not appear in any of the three libraries** (0 occurrences in 297 entries, text and compiled). The application's own error message implies the database **refuses** the delete. The "silent cascade" risk the brief warned about is therefore **less likely than assumed** — but it is not disproved, and must not be assumed either way before the engine is read.

**Dawati requirement:** deleting a family must show exactly which names would be affected, default to archive, require confirmation, and write an audit entry.

## 5. Name entry (`اسم`)

| | |
|---|---|
| Objects | `w_namedetail`, `dw_name`, `dw_name_help`, `dw_delete_name` |
| Fields | name_1…name_5, `mr` (leading honorific), `full_name`, `last_word` (trailing honorific), `mark` |
| Derived field | on save, `full_name` is rebuilt as `trim(name_1)+" "+…+trim(name_5)` — **always all five parts, no final trim** |
| Required | category, family, `mr`, `last_word`, `name_1`, non-blank `full_name` |
| Defaults | `mr` = `السيد/ `, `last_word` = `المحترم` |
| Delete | confirm → delete row → `update()`; on failure restore buffer |
| Confidence | CONFIRMED |
| Ambiguity | exact keystroke behaviour, tab order, field-level masks — UNKNOWN |

**Dawati requirement:** keep all five parts and **both honorifics** as first-class inputs with those defaults, but do **not** silently overwrite a stored `full_name` the operator did not touch. Where the recomputed value would differ from the stored value, show the difference and let the operator choose. That is a deliberate improvement over the legacy silent overwrite.

## 6. Selection and marking (`الاختيار`)

Three-stage flow, all writing to `mark`:

| Stage | Object | Mechanism (CONFIRMED) |
|---|---|---|
| by category | `w_selection_category` | `update catg set mark='1'` then cascades `subcatg` and `name` for that category; the inverse sets `'0'` |
| by family / serial range | `w_selection_subcategory` | `update subcatg set mark = 1 where sn between :fsn and :lsn and ctg = :pctn;` then `update name set mark = 0` and per-family assignment |
| by name | `w_selection_name` | per-row `mark` from the grid |

- `mark` values are `'1'` / `'0'`, `char(1)`. **CONFIRMED.**
- All print DataWindows filter `name.mark = '1'`. **CONFIRMED.**
- Ordering in the family selection grid is by `subcatg.ctg`, then `subcatg.s_ctg` — **family code, not serial**.

**Dawati requirement:** a modern selection model separate from the legacy flag, showing a live count, with explicit select-range and clear-selection. The legacy tri-level cascade must be preserved as behaviour but must be visible: an operator should always see *what* is selected and at which level.

## 7. Serial-number maintenance — **the most dangerous legacy behaviour**

### 7.1 "Fill missing numbers" is actually a full renumber (`w_autosno_change`)

The menu calls it filling missing numbers. The code does this, per category:

```powerbuilder
pyesno = messagebox("Message","This action will fill all missing serial number, Are you sure",...)
if pyesno = 2 then return
do while cnt <= nrw                      // for each category
    pctg = dw_2.object.ctg[cnt]
    dw_1.Retrieve(pctg)                  // subcatg ORDER BY ctg, sn
    for i = 1 to mrw
        dw_1.object.sn[i] = i            // <-- assigns 1..N to EVERY row
    next
    chk = dw_1.update()
    if chk <> 1 then rollback using sqlca; return
    commit using sqlca                   // <-- commits once per category
loop
```

**Three properties that matter:**

1. It does **not** fill gaps. It **renumbers every family to 1..N** in existing-serial order. Any intentional numbering scheme is destroyed.
2. It **commits per category**, so a failure partway leaves some categories renumbered and others untouched — the operation is not atomic.
3. Ordering depends on the grid's `ORDER BY subcatg.ctg, subcatg.sn`. Rows with **NULL `sn`** sort unpredictably, so the resulting numbering for those is engine-dependent.

**Dawati requirement:** this must never run automatically or silently. It needs a **before/after mapping table** (old serial → new serial, per family, per category), a count of exactly which rows change and which do not, an explicit confirmation, a **single transaction**, an audit record, and **undo**. The button must not be labelled "fill missing numbers", because that is not what it does.

### 7.2 Missing-number report (`w_missing_no_list`) — has a defect

Algorithm (recovered): for each category, retrieve families ordered by serial; walk `chkno` from 1; while the row's serial is greater than `chkno`, emit `chkno` as missing and increment; when equal, advance.

**Two real defects, both CONFIRMED from the code path:**

1. **Trailing gaps are never reported.** The loop stops after the last row, so a category whose highest serial is 7 with 20 families gets no report at all.
2. **Duplicates or NULLs cause an unbounded loop.** If a row's serial is *lower* than `chkno` (a duplicate), the `do while true` never exits and rows are inserted into the report indefinitely. A NULL serial behaves the same way, because `sn = chkno` evaluates to NULL, which is not true.

**Dawati requirement:** a correct gap report — leading, interior **and trailing** gaps — that is safe against duplicates and NULLs, and that surfaces both as data-quality warnings instead of hanging. This is a case where reproducing legacy behaviour would be actively harmful.

## 8. Printing and preview

| | |
|---|---|
| Objects | `w_print`, `w_print_anc`, `m_prn`, `m_prn_anc` |
| Zoom levels | 20%, 40%, 60%, 80%, 100%, 200% (from earlier analysis; consistent with the print menus) |
| Behaviour | print/preview the currently marked selection |
| Confidence | CONFIRMED (zoom list from menu scripts; exact preview controls UNKNOWN) |

**Dawati requirement:** preview with page count, zoom, margin display and overflow warnings; a distinct "print one calibration sheet" path; never mutate layout on zoom.

## 9. Reports and their geometry

| Report | Object | Grouping / pagination | Paper |
|---|---|---|---|
| Main list / الكشف | `w_mainlist`, `dwr_mainlist` | group `(sn, ctg, s_ctg)` with `newpage=yes` → **one page per family**; rows numbered `cumulativeSum(1 for group 1)` | A4 landscape, margins 200/110/96/96 |
| Index / الفهرس | `w_index`, `dwr_index` | footer `'Page ' + page() + ' of ' + pageCount()` (English) | A4 landscape, margins 400/110/96/96 |
| Labels ×7 variants | `w_label1..3`, `w_label2_new`, `w_label2x7`, `w_label1x7`, `w_label1x8` | `dwr_label1` is the only one with an absolute stock: **"Laser Address 0.50 x 1.75 5267"**, cells 5.5 × 1.0 in, 6 rows × 1 col, top-down | A4 landscape for the rest, stock chosen in the driver |
| Envelope / ظرف | `w_envelope1`, `dwr_envelope1` | group by `full_name`, `newpage=yes` | **A4 portrait** in the object, but the menu says **"Envelope 23X16"** (C5) |
| Missing numbers | `w_missing_no_list`, `dw_missing_sno` | computed in script | A4 landscape, margins 110/110/96/96 |

All label/main-list text uses `trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)` — five literal spaces before the trailing honorific.

**Ambiguities that must not be guessed:**
- **Envelope:** object says A4 portrait, menu says 23×16 (C5). Which is real? The operator must confirm.
- **Six of seven label reports** carry no stock definition; the stock is whatever the print driver has selected. A replacement cannot "reproduce" that — it must ask.
- **Two shipped windows are dead:** `w_label1x8` has no dispatch case; `w_label2x7` has a case but no menu item sends it.
- **`dwr_index` mislabels** the serial column as `رقم الصفحة` ("page number"). Do not reproduce the mislabel; confirm with the owner that it is indeed a serial column.

## 10. Backup

`BACKUP.BAT` is `del marriage.zip` → `pkzip marriage marriage.db` → `copy marriage.zip a:`. It **deletes the previous archive before creating the next**, stores it beside the live database, and copies to a floppy without checking success. No checksum, no versioning, no restore test.

**Dawati requirement:** replace entirely. Versioned, checksummed, atomic snapshot to an independent location, with retention and a **demonstrated restore**.

## 11. Cross-cutting

| Concern | Legacy | Dawati |
|---|---|---|
| Transactions | `AutoCommit=False`, explicit `commit`/`rollback using sqlca` per operation | explicit transactions per use case, rollback on any failure |
| Errors | `f_dberror` looks up `dberror(err_code, err_text)`; raw `sqlca.sqlerrtext` shown in message boxes | plain-language localized messages; technical detail only in privacy-filtered logs |
| Concurrency | single user, file-based DB | single-writer local SQLite; multi-user only via a service |
| Undo | none beyond the current DataWindow buffer | undo for edits, selection and serial repair; audit trail |

## 12. Required parity tests per workflow

1. Category create / rename / duplicate rejected / blank rejected / archive / restore.
2. Family create / edit / delete blocked when names exist / impact preview accurate.
3. Name entry: five parts, both honorifics, defaults, required-field messages, `full_name` recomputation shown as a diff not a silent overwrite.
4. Selection: by category, by serial range (inclusive boundaries), by name; live count matches marking; clearing works.
5. Serial renumber: preview mapping exactly matches the applied change; single transaction; cancel changes nothing; undo restores exact previous values.
6. Missing-number report: leading, interior **and trailing** gaps; duplicate serial does not hang; NULL serial does not hang.
7. Each report: page geometry measured; grouping and page-per-family behaviour reproduced; row numbering continuous.
8. Label stock: `dwr_label1` reproduces 5.5 × 1.0 in cells at 100%; other labels require an explicit stock choice.
9. Envelope: owner-confirmed size before implementation.
10. Backup: restore into a fresh location and verify counts and hashes.
