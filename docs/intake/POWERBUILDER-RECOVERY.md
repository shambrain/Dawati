# PowerBuilder source recovery — results

**Status: SOURCE RECOVERED.** Not merely an object inventory — the source text, DataWindow SQL, schema definitions, validation rules, transaction handling and print properties are now readable.

**Extractor:** `C:\Users\shambrain\Documents\Dawati-Forensics\pb-exports\extract_pbl.py` (read-only, idempotent, v1.1.0)
**Verifier:** `…\pb-exports\verify_extraction.py` — independent re-parse, all checks pass
**Raw exports:** `…\pb-exports\objects\{root,backup,newmariiage}\{raw,text,compiled-strings}\`
**Data:** `pbl-object-inventory.csv` (297 rows) · `dw-schema-evidence.csv` (1,890 rows) · `object-catalogue.csv` (297 rows) · `sql-statement-index.csv` (247 statements) · `variant-diff.csv`
**Full report:** `…\reports\powerbuilder-miner\PB-RECOVERY-REPORT.md`
**Quarantine notice:** `…\pb-exports\QUARANTINE-README.md`

---

## 1. Extraction integrity

| Check | Result |
|---|---|
| Library entries found (root / backup / newmariiage) | **103 / 91 / 103** |
| Objects with byte-exact raw export | **297** |
| Size mismatches | **0** |
| Unexplained 512-byte blocks | **0** |
| Declared payload vs referenced payload | 560,684 / 529,593 / 560,682 bytes — exact |
| Source-form objects recovered | **51 / 45 / 51** — complete for every type that has a source form |
| Independent re-parse vs inventory | **297/297** |
| Re-hash of raw exports | **297/297** |
| `.srd` ↔ `.dwo` SQL consistency | **52/52** |
| Determinism (625-file snapshot re-run) | identical |

**Encoding: Windows-1256, zero undefined codes.** This is important for migration: the legacy text is a single-byte Arabic code page, not UTF-8. Any conversion must be explicit, recorded, and reversible.

`w_main.bin` is an OLE binary blob, not source — expected, not a recovery gap.

## 2. Recovered schema — now evidence, not inference

Recovered from DataWindow result-set definitions. **This replaces the "strong inference" column types in `docs/LEGACY-DATABASE-ANALYSIS.md` for these tables**, though the live catalog still must confirm nullability, constraints and indexes.

| Table | Column | Type | Key (update key) |
|---|---|---|---|
| `catg` | `ctg` | `char(15)` | **yes** |
| | `mark` | `char(1)` | — |
| `subcatg` | `ctg` | `char(15)` | **yes** |
| | `s_ctg` | `char(20)` | **yes** |
| | `sn` | `number` | — |
| | `intro_by` | `char(35)` | — |
| | `recom_by` | `char(35)` | — |
| | `intro_dt` | `date` | — |
| | `mark` | `char(1)` | — |
| `name` | `ctg` | `char(15)` | **yes** |
| | `s_ctg` | `char(20)` | **yes** |
| | `full_name` | `char(130)` | **yes** |
| | `name_1`…`name_5` | `char(26)` each | — |
| | `mr` | `char(14)` | — |
| | `last_word` | `char(10)` | — |
| | `mark` | `char(1)` | — |

### Two structural facts that change the domain model

1. **The serial number belongs to the family, not the name.** `subcatg.sn` exists; `name` has no serial column. `subcatg` is labelled **`العائلة` (family)** in the UI (see §6). The invitation unit is the family, with names hanging beneath it. **CONFIRMED** by the UI headings, every join (`name.ctg`/`name.s_ctg` → `subcatg.ctg`/`subcatg.s_ctg`), and the serial features operating on `subcatg`.
2. **The `name` update key is `(ctg, s_ctg, full_name)`** — a 3-column key with no surrogate. There is no per-row identity column. This is a real risk for migration *and* a real risk in the legacy app: two people with an identical full name in the same family are not distinguishable by key. Whether the database enforces this is **BLOCKED** (needs the engine); that it is the DataWindow's logical identity is **CONFIRMED**.

### `dberror` is a real table (CONFIRMED)

`f_dberror` runs `select err_text into :errtxt from dberror where err_code = :errcode`. Columns `err_code` and `err_text`. It is an **error-message lookup**, not a domain table. Types, defaults and row count are UNKNOWN. It must be migrated if the operator relies on localized error text, but it is not invitation data.

## 3. Field semantics — resolved

### `full_name` is derived (CONFIRMED)
From `w_namedetail`, on save:

```powerbuilder
dw_name.object.full_name[1] = trim(dw_name.object.name_1[1])+" " + &
                               trim(dw_name.object.name_2[1])+" "+ &
                               trim(dw_name.object.name_3[1])+" "+ &
                               trim(dw_name.object.name_4[1])+" "+ &
                               trim(dw_name.object.name_5[1])
```

Always all five parts joined by single spaces, so unused trailing parts leave **trailing spaces** inside a `char(130)`. Historic values should therefore match the concatenation — but this must be **verified per row**, not assumed, because rows edited by older builds or outside this path may differ. **Preserve the stored value; recompute only when the operator edits the record.**

### `mr` and `last_word` are leading and trailing honorifics (CONFIRMED)
The label print expression is decisive:

```powerbuilder
trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)
```

`mr` precedes the name; `last_word` follows it after **five literal spaces**. The validation messages agree: "First respected word is required" (`mr`) and "last respected word is required" (`last_word`).

**This overturns the earlier hypothesis that `last_word` might be a "Cast:" field.** It is a trailing honorific. It must still be preserved verbatim — but its meaning is no longer unknown.

### `mark` is a three-level print tag (CONFIRMED)
Domain is `'1'` / `'0'` and it is set at three levels:

| Level | Evidence |
|---|---|
| category | `update catg set mark='1'` cascades to `subcatg` and `name` |
| subcategory | `update subcatg set mark = 1 where sn between :fsn and :lsn and ctg = :pctn` — **serial-range selection confirmed** |
| name | per-row mark from the grid |

All print DataWindows filter on `name.mark = '1'`.

### `REFACTION` — not present in the source, and the cascade assumption is now doubtful
`REFACTION` **does not appear anywhere in any of the three libraries.** The earlier analysis's claim that a trigger "runs after deleting from subcatg and deletes associated name rows" is **not supported by the recovered application source** and should not be treated as established.

What the source actually shows:
- `w_maincat` (category delete) **pre-counts dependents** and refuses: *"Relevant Data exist, can not delete"*.
- `w_subcat` (subcategory delete) does **not** pre-check names. It deletes and calls `update()`; if `update()` fails it restores the row buffer and shows *"Can not delete, Relavant Data Exist!"*.

So the protection appears to be **database-side restriction**, and the application *expects the database to refuse* a delete that would orphan names — the opposite of a silent cascade. **STRONG INFERENCE**, not proof: the actual constraint or trigger still requires the engine. Status remains **BLOCKED** for the DDL, but the "silent cascade deletion" risk that the project brief anticipated is now **less likely than assumed, and was assumed too confidently before**.

## 4. Validation rules recovered (CONFIRMED)

From `w_namedetail` save path, in order:

| Rule | Message shown |
|---|---|
| category required | "Category required" |
| subcategory required | "Sub Category required" |
| `mr` required | "First respected word is required" |
| `last_word` required | "last respected word is required" |
| `name_1` required | "First name is required" |
| `full_name` non-blank | "Atleast one name is required" |
| category code unique | "Duplicate Code" |
| category name not blank | "Blank Category is not allowed" |
| no unsaved changes before delete | "Please First save pending updates" |

Transaction handling is explicit and correct-shaped:

```powerbuilder
cup = dw_name.update()
if cup <> 1 then
    rollback using sqlca;
    return
end if
commit using sqlca;
```

## 5. Print properties — every report, measured

Extracted from all 24 `.srd` files with `…\pb-exports\print-properties.py`.

| DataWindow | Orientation | Paper | Margins (PB units, 1/1000 in) L / R / T / B |
|---|---|---|---|
| `dwr_mainlist` | landscape | **A4** | 200 / 110 / 96 / 96 |
| `dwr_index` | landscape | **A4** | 400 / 110 / 96 / 96 |
| `dwr_label1` | **physically absolute label stock** | `label.name="Laser Address 0.50 x 1.75 5267"`, `units=2` → cells **5.5 × 1.0 in**, 6 rows × 1 column, `topdown=yes` | — |
| `dwr_label1x7` | landscape | **A4** | 0 / 0 / 20 / 0 |
| `dwr_label2` | landscape | **A4** | 0 / 0 / 100 / 0 |
| `dwr_label2_new` | landscape | **A4** | 0 / 0 / 0 / 0 |
| `dwr_label2x8` | landscape | **A4** | 0 / 0 / 0 / 0 |
| `dw_label2x7` | landscape | **A4** | 0 / 0 / 0 / 0 |
| `dw_labelx2` | landscape | **A4** | 0 / 0 / 25 / 25 |
| `dwr_envelope1` | **portrait** | **A4** | 110 / 110 / 96 / 96 |
| `dw_missing_sno` | landscape | **A4** | 110 / 110 / 96 / 96 |

Conversions: 96 → 2.44 mm, 110 → 2.79 mm, 200 → 5.08 mm, 400 → 10.16 mm, 100 → 2.54 mm.

**Findings:**
- Paper code **9 = DMPAPER_A4** on every report that specifies paper. The earlier caution "do not assume all old forms are A4" is now answered: **they are all A4**. (The PB-code → DMPAPER mapping is STRONG INFERENCE; the stored code `9` is CONFIRMED per file.)
- **`dwr_label1` is the only physically absolute layout** — it names a real stock and gives dimensions in `units=2` (0.001 in), so its cells are exactly 5.5 × 1.0 inch, 6 down × 1 across. Every other label DataWindow sets only A4 + landscape and **no** `label.*` block, meaning their stock is chosen in the printer driver at print time, not in the source. That is a significant difference: only one label report is self-describing.
- **The envelope contradicts its own menu caption.** `m_main` offers **"Envelope 23X16"** (C5, DMPAPER 28) but `dwr_envelope1` declares **A4 portrait**. Either the operator overrides paper at print time, or the menu label is stale. **UNKNOWN** which; must not be guessed.
- Arabic font evidence exists here: `dwr_envelope1` uses `font.face="Arial (Arabic)"`, `font.charset="178"` (ARABIC_CHARSET). This closes the earlier BLOCKED item about Arabic fonts in the app.

## 6. The legacy UI is **mixed** — Arabic menus and headings, English dialogs

An earlier draft of this report said "the UI is English". **That was wrong**, and it is corrected here.

Measured across the decoded exports:

| Object type | Files | Contain Arabic |
|---|---:|---:|
| DataWindows (`.srd`) | 24 | **11** |
| Menus (`.srm`) | 3 | **1** (`m_main`, 298 Arabic characters) |
| Windows (`.srw`) | 21 | 4 (small amounts) |
| Application (`.sra`) | 1 | 1 |

So the picture is: **Arabic main menu and Arabic column headings; English message-boxes and English print menus.** All 52 `MessageBox` calls are English, while `m_main` is Arabic.

### The operator's real vocabulary (evidence, not a proposal)

Recovered from `m_main` and the DataWindow headings — this is what the business actually calls things:

| Arabic as stored | Meaning | Note |
|---|---|---|
| وحدة الادخال | Data Entry Unit | top-level menu |
| ادخال الفئة | Enter Category | |
| أدخال أسم العائلة / متفرقات | Enter Family Name / Miscellaneous | |
| ادخال أسماء الأفراد | Enter Individual Names | |
| الاختيار | Selection | |
| اختيار الفئة | Select Category | |
| اختيار العائلة / متفرقات | Select Family / Miscellaneous | |
| اختيار أسماء الأفراد | Select Individual Names | |
| التقرير | Report | |
| طباعة الفهرس | Print Index | |
| طباعة الكشف | Print the List | |
| طباعة الملصقات | Print Labels | |
| خروج | Exit | |

| Column heading | Meaning | Maps to |
|---|---|---|
| فئة | Category | `catg` |
| **العائلة** | **Family** | **`subcatg`** |
| اسم | Name (individual) | `name` |
| تسلسل | Serial / sequence | `subcatg.sn` |
| الاسم الاول … الخامس | First … fifth name | `name_1..name_5` |
| ادخلت بوسطة | Entered by | `intro_by` |
| بمعرفة | By / with the knowledge of | `recom_by` |
| تاريخ الأدخال | Entry date | `intro_dt` |

### The consequence: "subcategory" is actually **family**

`العائلة` means *the family*. The entity the documentation calls "subcategory" is the **family**: it carries the serial number, who entered it, who recommended it, and the date. Individual names hang beneath the family.

This is coherent with the business: a marriage invitation goes to a **family**, numbered by serial, with the individual members listed under it. The domain model should use **Family**, not "Subcategory", and the Arabic UI should say `العائلة`.

Two legacy label defects are also visible and must not be reproduced:
- `dwr_index` captions the serial column `رقم الصفحة` ("page number") — a mislabel.
- `subcategory` spells it `ادخلت بوسطة` (typo for `بواسطة`); preserved here only as evidence.

## 7. Which build the operator actually ran (CONFIRMED)

`marriage.pbd` — 412,160 B, 51 compiled entries — matches the **root** PBL's compiled entries **51 of 51 byte-identically**. The deployed binary is therefore the root build, and the 26-object project list did not limit what shipped.

**Two shipped windows are dead code:**
- `w_label1x8` — no dispatch case anywhere.
- `w_label2x7` — has a dispatch case (`"LABEL2x7"`) but **no menu item sends it**.

Both still ship in the PBD. They should not be rebuilt as working features without asking the owner whether they were ever used.

**Variant lineage by content (STRONG INFERENCE):** `backup` ⊂ `newmariiage` ⊂ `root`. The root build adds 12 label objects, `m_label1x7` menu wiring, two `w_print` cases and enlarged 2-up geometry. This is a content-based order, not a date claim.

## 8. Pagination and numbering semantics (CONFIRMED)

| Report | Grouping | Row numbering |
|---|---|---|
| `dwr_mainlist` | groups by `(subcatg_sn, name_ctg, name_s_ctg)` with `newpage=yes` — **one page per family** | `cumulativeSum(1 for group 1)` — continuous across the report |
| `dwr_envelope1` | groups by `full_name`, `newpage=yes` | — |
| `dwr_index` | — | footer `'Page ' + page() + ' of ' + pageCount()` (**English**) |

The main list's page footer is Arabic (`'صفحة ' + page()`) while the index footer is English. A bilingual replacement must decide per template, not globally.

## 9. What is still not recovered

| Item | Status |
|---|---|
| Database DDL, nullability, PK/FK, indexes | **BLOCKED** — needs engine |
| Trigger/procedure/view bodies (incl. any `REFACTION`) | **BLOCKED** — DB-only, absent from PBL |
| Row counts, serial ranges, date ranges, duplicate groups | **BLOCKED** — needs engine |
| DB code page / collation confirmation | **BLOCKED** — file encoding is CP1256, DB collation unknown |
| PB drawing units → millimetres for window layout | not needed for documents; **UNKNOWN** for exact legacy screen geometry |
| Physical print calibration | **not attempted** |
| Meaning of project build flags | **UNKNOWN** |

## 9. Data safety

- Originals never written; hashes verified before and after.
- No legacy binary executed, no database opened.
- Extractor opens inputs `'rb'` only and is idempotent.
- The credential is **not** reproduced in any report. Three byte-exact `raw\marriage.sra` exports necessarily contain it; they are quarantined, read-only, outside Git, and covered by `QUARANTINE-README.md`.
- A credential-assignment scan across `pb-exports\` found unredacted occurrences **only** in those three files; all 147 decoded text exports are redacted.
