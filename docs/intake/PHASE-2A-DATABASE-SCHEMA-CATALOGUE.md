# Phase 2A — Database schema catalogue

**Status: PARTIAL.** Column names and application-level types are evidenced from two independent sides. Nullability, keys, indexes, triggers, defaults and exact catalog types remain **BLOCKED** on the engine.

**Why partial is still useful:** it means the VM session now has a *known target* to verify rather than a blank page, and any disagreement between the catalogue and the live catalog becomes a finding rather than a surprise.

---

## 1. Two independent sources of schema evidence

| Source | What it gives | Strength |
|---|---|---|
| Recovered PowerBuilder DataWindow definitions | column names, DB types, widths, update keys, values domains | CONFIRMED (byte-exact source) |
| Identifier scan of the database bytes | proves the same names exist *inside the database* | CONFIRMED (presence) |

The identifier scan searched all four variants for the exact tokens used by the application. Every application identifier was found in every variant:

| Token | A-oct23 | A-apr24 | B | C |
|---|---:|---:|---:|---:|
| `catg` | 5 | 4 | 6 | 4 |
| `subcatg` | 11 | 10 | 12 | 10 |
| `dberror` | 5 | 4 | 6 | 4 |
| `ctg` | 14 | 14 | 14 | 14 |
| `s_ctg` | 5 | 5 | 5 | 5 |
| `sn` | 2 | 2 | 2 | 2 |
| `intro_by` | 2 | 2 | 2 | 2 |
| `recom_by` | 2 | 2 | 2 | 2 |
| `intro_dt` | 2 | 2 | 2 | 2 |
| `name_1` … `name_5` | 2 each | 2 each | 2 each | 2 each |
| `full_name` | 2 | 2 | 2 | 2 |
| `last_word` | 2 | 2 | 2 | 2 |
| `mark` | 6 | 6 | 6 | 6 |
| `err_code`, `err_text` | 2 each | 2 each | 2 each | 2 each |

The identical counts across variants are themselves evidence that **the schema did not change between 2007 and 2025** — consistent with Phase 1's finding that catalog pages 1, 2, 3, 5 and 7–12 are byte-identical in all four.

## 2. Application tables

### `catg` — category
| Column | Type (source-derived) | Notes |
|---|---|---|
| `ctg` | `char(15)` | update key |
| `mark` | `char(1)` | `'1'`/`'0'` print selection |

### `subcatg` — family (`العائلة`)
| Column | Type | Notes |
|---|---|---|
| `ctg` | `char(15)` | key, parent category |
| `s_ctg` | `char(20)` | key, family name/code |
| `sn` | `number` | serial number (nullable status unknown) |
| `intro_by` | `char(35)` | "entered by" |
| `recom_by` | `char(35)` | "by/through" — meaning to confirm |
| `intro_dt` | `date` | entry date |
| `mark` | `char(1)` | `'1'`/`'0'` |

### `name` — individual
| Column | Type | Notes |
|---|---|---|
| `ctg` | `char(15)` | key |
| `s_ctg` | `char(20)` | key |
| `full_name` | `char(130)` | key; stored **and** recomputed on save |
| `name_1` … `name_5` | `char(26)` ×5 | five components |
| `mr` | `char(14)` | leading honorific |
| `last_word` | `char(10)` | trailing honorific |
| `mark` | `char(1)` | `'1'`/`'0'` |

### `dberror` — error message lookup
| Column | Type | Notes |
|---|---|---|
| `err_code` | unknown | numeric error code |
| `err_text` | unknown | message text |

Not domain data: `f_dberror` uses it to translate a SQL error code into a message.

## 3. PowerBuilder catalog tables are inside the database

**CONFIRMED by identifier presence:** `pbcattbl`, `pbcatcol`, `pbcatfmt`, `pbcatvld` all exist in every variant.

These are PowerBuilder's own metadata tables — they store DataWindow column metadata, display formats, validation rules and table/column comments **including the font face names**. The evidence is visible in the bytes: the string `arial (arabic)` appears in the database next to `subcatg` and `dba`, which is exactly the shape of a `pbcatfmt`/`pbcatcol` row.

**Consequences:**
- The `Arial (Arabic)` font evidence is therefore duplicated in the DB, not only in the PBL.
- These tables must be **classified and decided upon**, not silently imported as domain data. They are application metadata; a modern app does not need them, but they are useful forensic corroboration and should be archived.
- They inflate any naive table count. A row count of "6 user tables" would be wrong; it is 4 application tables + 4 PowerBuilder metadata tables (plus system catalogs).

## 4. System catalog objects present

Referenced in the database bytes: `systable`, `syscolumn`, `sysindex`, `systrigger`, `sysprocedure`, `sysforeignkey`, `syscollation`, `syscharsets`, `sysuserperm`, `sysdomain`-family identifiers.

**Notably absent:** `sysview` (0 occurrences) and `syscheck` (0 occurrences).

### ⚠️ Correction to the catalog object names

A deeper read of the database's own plaintext bootstrap (done during Phase 2A by the database guardian) **corrects two object names that this document originally assumed**:

| Assumed | Actual, per the database's own bootstrap | Consequence |
|---|---|---|
| `SYS.SYSVIEW` | **`SYS.SYSVIEWS`** (plural) | a query against `SYS.SYSVIEW` would fail |
| `SYS.SYSCHECK` | **does not exist at all** in this engine version | CHECK constraints are not a separate catalog object here |
| `SYS.SYSCOLUMNS` | **is a view**, with a fully recoverable column list in the bootstrap | query the view, or `syscolumn` directly |
| `SYSTRIGGER` | present, declared `SYSTRIGGER BASE` | triggers are supported by this engine |

The zero-count for `syscheck` is therefore **not** a defect in the database — it reflects that this SQL Anywhere generation has no such catalog object. It is a **version clue**, consistent with the 5.5 media rather than 6.x.

This is exactly why the VM session must first dump `sys.systable` and read the catalog's own definitions before running any prepared query.

`systrigger` **is** present, so the engine supports triggers. Whether any **user** trigger exists on `subcatg` is still unknown (Correction D).

## 5. Character set and collation — deliberately unresolved

Correction C requires separating PowerBuilder source encoding from database encoding. What the bytes do and do not show:

| Probe | Result in A-oct23 |
|---|---|
| `cp1256` | **0** |
| `1256` | **0** |
| `windows-1256` | **0** |
| `unicode` | 0 |
| `iso8859` | 0 |
| `utf8` | 1 (incidental) |
| `collation` | 10 — all in `syscollation` definitions |
| `charset` | 2 — in a `create view dbo.syscharsets(...)` definition |
| `arabic` | **1 — and it is the string `arial (arabic)`, a font name, not a charset** |

**Conclusion:** the database does **not** self-describe its character set in plain text. The catalog *objects* that would answer it (`syscharsets` with columns `type, id, csid, status, name, description, definition`, and `syscollation` with `collation_order, collation_name, collation_label`) are present, but their **rows** must be read by the engine.

**Therefore: database code page and collation remain BLOCKED.** The CP1256 finding applies only to the PowerBuilder source text.

> Practical note for the VM session: the first queries to run are `SELECT * FROM syscharsets` and `SELECT * FROM syscollation`, because encoding determines how every Arabic value must be read and compared. Do not export data before this is known.

## 6. What the VM session must fill in

| Item | Query / method |
|---|---|
| **First: enumerate the catalog itself** | `SELECT * FROM SYS.SYSTABLE` — do this **before** any prepared query, then adjust |
| Exact types, widths, precision | `syscolumn` (and the `SYS.SYSCOLUMNS` view) |
| Nullability | `syscolumn` null flag (name to confirm on 5.5) |
| Defaults | `syscolumn` default / `sysdefault` (confirm existence) |
| Primary keys | `sysindex` where the index type is primary (confirm flag) |
| Foreign keys + referential actions | `sysforeignkey` — **this is the query that settles Correction D** |
| Indexes | `sysindex` (+ `sysindexcolumn` if present) |
| Triggers (incl. any on `subcatg`) | `SELECT * FROM SYS.SYSTRIGGER` |
| Views | **`SYS.SYSVIEWS`** (plural) and/or `systable` view-type rows |
| Procedures + parameters | `sysprocedure` (+ `sysprocparm` if present) |
| Charset / collation | `syscharsets`, `syscollation` |
| Row counts | `SELECT COUNT(*)` per table per variant |
| Serial distribution | `MIN/MAX sn`, counts of NULL and duplicates per category |

> **Do not trust any object or column name in this table until the first `SYS.SYSTABLE` dump confirms it.** Three names here were already corrected once (`SYSVIEWS`, `SYSCHECK`, and `SYSCOLUMNS` being a view). The catalog is the authority; this table is a starting hypothesis.

## 7. Data statistics — all BLOCKED

Record counts, NULL/empty/space distinctions, duplicate groups, category/family/name counts, serial distributions, date ranges, orphaned references and invalid relationships all require the engine. None are estimated here.

The one aggregate available without the engine is the content volume measured in `PHASE-2A-LOGICAL-RECORD-COMPARISON.md` — and that is string counts, not rows.
