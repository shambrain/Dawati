# Legacy behaviour reference

A single, evidence-tagged summary of what the recovered PowerBuilder 6 application actually
does. It exists so that DawatiHub can be checked against behaviour rather than against object
names.

**Evidence sources**

- `docs/intake/POWERBUILDER-RECOVERY.md` — recovered source, DataWindow SQL, validation,
  print properties (297 objects recovered, 52/52 `.srd`↔`.dwo` SQL consistent).
- `docs/intake/PRINT-GEOMETRY-EVIDENCE.md` — `pblab60.ini` decoded by arithmetic.
- `docs/intake/WORKFLOW-MAP.md`, `docs/intake/DOMAIN-MAPPING.md` — workflow and field mapping.
- `docs/intake/PHASE-2A-DATABASE-SCHEMA-CATALOGUE.md` — live schema read from a disposable copy.

**Confidence labels**

| Label | Meaning |
|---|---|
| **CONFIRMED** | Read directly from recovered source or measured from data. |
| **STRONG INFERENCE** | Converging evidence, no single decisive artifact. |
| **UNKNOWN** | Not established; must not be guessed. |
| **BLOCKED** | Needs the database engine, the owner, or hardware. |

---

## 1. The three-level data model

```
catg (فئة, category)
  └── subcatg (العائلة, family)  ← carries the serial number
        └── name (اسم, individual)  ← five name parts + honorifics
```

**CONFIRMED** from recovered keys and every join: `name.ctg`/`name.s_ctg` reference
`subcatg.ctg`/`subcatg.s_ctg`, and `subcatg.ctg` references `catg.ctg`.

### Recovered columns

| Table | Column | Type | Update key |
|---|---|---|---|
| `catg` | `ctg` | `char(15)` | yes |
| | `mark` | `char(1)` | |
| `subcatg` | `ctg` | `char(15)` | yes |
| | `s_ctg` | `char(20)` | yes |
| | `sn` | `number` | |
| | `intro_by` | `char(35)` | |
| | `recom_by` | `char(35)` | |
| | `intro_dt` | `date` | |
| | `mark` | `char(1)` | |
| `name` | `ctg` | `char(15)` | yes |
| | `s_ctg` | `char(20)` | yes |
| | `full_name` | `char(130)` | yes |
| | `name_1`…`name_5` | `char(26)` each | |
| | `mr` | `char(14)` | |
| | `last_word` | `char(10)` | |
| | `mark` | `char(1)` | |

**Structural consequences**

1. The serial number belongs to the **family**, not the individual. `name` has no serial.
2. The `name` logical identity is `(ctg, s_ctg, full_name)` — three columns, no surrogate.
   Two identical full names inside one family are not distinguishable by key.
3. `dberror(err_code, err_text)` is a real lookup table used by `f_dberror`; it is error text,
   not invitation data. **CONFIRMED.**

## 2. Field semantics

### `full_name` — derived on save, stored as text

On save, `w_namedetail` computes:

```powerbuilder
dw_name.object.full_name[1] = trim(name_1)+" "+trim(name_2)+" "+trim(name_3)+" "+trim(name_4)+" "+trim(name_5)
```

All five parts are always joined by single spaces, with **no final trim**, so unused trailing
parts leave trailing spaces inside `char(130)`. Historic rows may predate this path.
**CONFIRMED (rule) / UNKNOWN (whether every historical row matches).**

Rule for Dawati: preserve the stored value; recompute only when the operator edits the record,
and show the recomputed value as a diff before saving.

### `mr` and `last_word` — leading and trailing honorifics

The label expression is decisive:

```powerbuilder
trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)
```

- `mr` is printed **before** the name (default `السيد/ `), `char(14)`, required.
- `last_word` is printed **after** the name following **five literal spaces** (default
  `المحترم`), `char(10)`, required.
- **CONFIRMED.** The earlier "Cast:" hypothesis is retired.

### `mark` — a print/selection flag, not a status

Domain `'1'` / `'0'`, set at three levels:

| Level | Recovered statement |
|---|---|
| category | `update catg set mark='1'` then cascade to families and names |
| family | `update subcatg set mark = 1 where sn between :fsn and :lsn and ctg = :pctn` |
| name | per-row checkbox in the grid |

All print DataWindows filter `name.mark = '1'`. **CONFIRMED.** Treat it as selection only.
Do not reinterpret it as archived/active.

### `subcatg.sn` — the family serial

Renumbered wholesale by the "automatic serial" action, not gap-filled. **CONFIRMED.**
Whether the database enforces uniqueness is **BLOCKED**.

### Event / year

The owner says the database was reused over many years. No year column is proven.
**UNKNOWN.** Dawati never infers a year.

## 3. Validation rules (order as executed)

| Rule | Message |
|---|---|
| category required | "Category required" |
| family required | "Sub Category required" |
| `mr` required | "First respected word is required" |
| `last_word` required | "last respected word is required" |
| `name_1` required | "First name is required" |
| `full_name` non-blank | "Atleast one name is required" |
| category code unique | "Duplicate Code" |
| category name not blank | "Blank Category is not allowed" |
| no unsaved changes before delete | "Please First save pending updates" |

**CONFIRMED.** Transactions are explicit: `update()` → on failure `rollback using sqlca`,
otherwise `commit using sqlca`.

## 4. Selection workflow

Three stages, writing `mark` at each level: category → family → individual name.
The family stage also supports a **serial range** (`sn between from and to`, inclusive) inside
the chosen category. **CONFIRMED.**

## 5. Serial numbering

The "automatic serial" window (`w_autosno_change`) **renumbers every family in a category to
1..N**, committing per category. It is not a gap-filler. **CONFIRMED.**

The missing-number report (`w_missing_no_list`, `dw_missing_sno`) computes 1..max gaps in
PowerScript. It includes **trailing** gaps, but the recovered algorithm **hangs** on duplicate
serials or NULL serials. **CONFIRMED.** Dawati must not reproduce the hang.

## 6. Deletion behaviour

- Category delete **pre-counts dependents and refuses**: *"Relevant Data exist, can not delete"*.
- Family delete **does not pre-check names**; it deletes, calls `update()`, and on failure
  restores the row buffer and shows *"Can not delete, Relavant Data Exist!"*.
- `REFACTION` appears in **no** library. The earlier claim of a silent cascade trigger is
  **not supported by the application source**. The protection appears to be database-side
  restriction. **STRONG INFERENCE / BLOCKED (DDL).**

Dawati replaces hard delete with archive + impact preview and `ON DELETE RESTRICT`
(`docs/adr/0003-archive-instead-of-delete.md`).

## 7. Print behaviour

### Paper and margins

Every report that declares paper uses **A4** (PowerBuilder paper code `9`; the code→DMPAPER
mapping is STRONG INFERENCE, the stored code is CONFIRMED). Margins are recorded in
1/1000 inch as **L / R / T / B**:

| DataWindow | Orientation | Margins L / R / T / B | Millimetres L / R / T / B |
|---|---|---|---|
| `dwr_mainlist` | landscape | 200 / 110 / 96 / 96 | 5.08 / 2.79 / 2.44 / 2.44 |
| `dwr_index` | landscape | 400 / 110 / 96 / 96 | 10.16 / 2.79 / 2.44 / 2.44 |
| `dwr_label1x7` | landscape | 0 / 0 / 20 / 0 | 0 / 0 / 0.51 / 0 |
| `dwr_label2` | landscape | 0 / 0 / 100 / 0 | 0 / 0 / 2.54 / 0 |
| `dwr_label2_new` | landscape | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| `dwr_label2x8` | landscape | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| `dw_label2x7` | landscape | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| `dw_labelx2` | landscape | 0 / 0 / 25 / 25 | 0 / 0 / 0.64 / 0.64 |
| `dwr_envelope1` | **portrait** | 110 / 110 / 96 / 96 | 2.79 / 2.79 / 2.44 / 2.44 |
| `dw_missing_sno` | landscape | 110 / 110 / 96 / 96 | 2.79 / 2.79 / 2.44 / 2.44 |

### Labels

`dwr_label1` is the **only self-describing label layout**: it names the real stock
`"Laser Address 0.50 x 1.75 5267"`, uses `units=2` (0.001 in), cells **5.5 × 1.0 inch**,
**6 rows × 1 column**, `topdown=yes`. Every other label DataWindow sets only A4 + landscape
and no `label.*` block, so its stock was chosen in the printer driver at print time.
**CONFIRMED.**

`pblab60.ini` defines **97 stocks** in two unit systems:

- `units=2` = 0.001 inch (75 stocks), proven on Avery 5160 → exactly 8.500 × 11.000 in.
- `units=3` = 0.01 millimetre (22 stocks), proven on L7160/L7167 → exactly 210.000 × 297.000 mm.

Decoded counts: **20 exactly A4**, **39 exactly US Letter**, **36 continuous pin-fed**,
2 A4-named but defective. **CONFIRMED BY ARITHMETIC.**

The two defective stocks are legacy data defects and are preserved, not corrected:

| Stock | Symptom | Cause |
|---|---|---|
| `L7164` | page height 295.80 mm | cell height `71.67` (sibling uses `71.97`) |
| `L7656` | page width 260.04 mm | left margin `55.60` (factor-of-ten slip) |

### Envelope contradiction

`dwr_envelope1` declares **A4 portrait**, but the menu caption says **"Envelope 23X16"**
(C5). **UNKNOWN** which the operator actually used; owner decision required.

### Pagination and numbering

| Report | Grouping | Numbering |
|---|---|---|
| `dwr_mainlist` | `(subcatg_sn, name_ctg, name_s_ctg)` with `newpage=yes` → **each family starts a new page; a large family continues onto further pages** | `cumulativeSum(1 for group 1)` — restarts at 1 for each family and continues across that family's continuation pages |
| `dwr_envelope1` | by `full_name`, `newpage=yes` | — |
| `dwr_index` | — | footer `'Page ' + page() + ' of ' + pageCount()` (English) |

The main-list footer is Arabic (`'صفحة ' + page()`); the index footer is English.
**CONFIRMED.** A bilingual replacement must decide per template, not globally.

### Known legacy label defects (do not reproduce)

- `dwr_index` captions the serial column `رقم الصفحة` ("page number") — a mislabel.
- `subcategory` spells `ادخلت بوسطة` (typo for `بواسطة`).

## 8. Which build shipped, and dead code

`marriage.pbd` matches the **root** PBL's compiled entries **51 of 51 byte-identically**, so the
deployed binary is the root build. **CONFIRMED.**

Two shipped windows are dead code and must not be revived without asking the owner:

- `w_label1x8` — no dispatch case anywhere.
- `w_label2x7` — has a dispatch case (`"LABEL2x7"`) but no menu item sends it.

Variant lineage by content is `backup ⊂ newmariiage ⊂ root` (**STRONG INFERENCE**, not a date
claim).

## 9. The legacy UI is mixed, not English

| Object type | Files | Contain Arabic |
|---|---:|---:|
| DataWindows | 24 | 11 |
| Menus | 3 | 1 (`m_main`, 298 Arabic characters) |
| Windows | 21 | 4 (small amounts) |
| Application | 1 | 1 |

Arabic menu and Arabic column headings; **English message boxes and print menus** (all 52
`MessageBox` calls are English). **CONFIRMED.** `dwr_envelope1` uses
`font.face="Arial (Arabic)"`, `charset="178"` (ARABIC_CHARSET).

### Operator vocabulary

| Arabic as stored | Meaning | Entity |
|---|---|---|
| وحدة الادخال | Data Entry Unit | menu |
| ادخال الفئة | Enter Category | `catg` |
| أدخال أسم العائلة / متفرقات | Enter Family Name / Miscellaneous | `subcatg` |
| ادخال أسماء الأفراد | Enter Individual Names | `name` |
| الاختيار | Selection | menu |
| التقرير | Report | menu |
| طباعة الفهرس | Print Index | `dwr_index` |
| طباعة الكشف | Print the List | `dwr_mainlist` |
| طباعة الملصقات | Print Labels | `dwr_label*` |
| خروج | Exit | |
| فئة | Category | `catg` |
| **العائلة** | **Family** | **`subcatg`** |
| اسم | Name | `name` |
| تسلسل | Serial | `subcatg.sn` |
| ادخلت بوسطة | Entered by | `intro_by` |
| بمعرفة | By / with the knowledge of | `recom_by` |
| تاريخ الأدخال | Entry date | `intro_dt` |

**"Subcategory" in the old documentation is the family (`العائلة`).** Dawati uses
**Family** in code and `العائلة` in the Arabic UI.

## 10. Backup behaviour — not preservable

`BACKUP.BAT` deletes the previous archive, creates a new zip beside the live database and
copies it to `A:` without checking status. It backs up only `marriage.db`. **CONFIRMED.**
This is explicitly **not** carried forward; Dawati uses versioned, checksummed,
restore-tested backups.

## 11. What remains unknown or blocked

| Item | Status |
|---|---|
| DDL, nullability, PK/FK, indexes | **BLOCKED** — engine |
| Trigger/procedure/view bodies (including any cascade) | **BLOCKED** — DB-only |
| Row counts, serial/date ranges, duplicate groups | measured for the chosen snapshot only |
| DB collation confirmation | **BLOCKED** |
| Which stock each `w_label*` window used at print time | **UNKNOWN** — driver-side |
| Envelope paper actually used | **UNKNOWN** — owner |
| Exact legacy screen geometry in millimetres | not needed; **UNKNOWN** |
| Physical printer calibration | **BLOCKED** — hardware |
