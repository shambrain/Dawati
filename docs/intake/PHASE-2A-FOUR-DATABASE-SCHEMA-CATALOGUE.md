# Phase 2A — Four-database schema catalogue

**Status: names and application-level types CONFIRMED from two independent sides; constraints, keys, triggers and counts BLOCKED on the engine.**
**Supersedes:** `PHASE-2A-DATABASE-SCHEMA-CATALOGUE.md` (Phase 2A first pass) — kept for history.

---

## 1. Tables evidenced in the database bytes (all four variants)

Identifier scan of each `.DB` returned identical presence in A-oct23, A-apr24, B and C:

| Table | Nature |
|---|---|
| `catg` | application — category (`فئة`) |
| `subcatg` | application — family (`العائلة`) |
| `name` | application — individual (`اسم`) |
| `dberror` | application — error-message lookup |
| `pbcattbl`, `pbcatcol`, `pbcatfmt`, `pbcatvld` | **PowerBuilder metadata**, not domain data |

The identical counts across variants (e.g. `subcatg` = 11/10/12/10; `ctg` = 14 in all four) support the earlier finding that **the schema did not change between 2007 and 2025**.

## 2. Columns

| `catg` | `subcatg` | `name` | `dberror` |
|---|---|---|---|
| `ctg char(15)` | `ctg char(15)` | `ctg char(15)` | `err_code` |
| `mark char(1)` | `s_ctg char(20)` | `s_ctg char(20)` | `err_text` |
| | `sn number` | `full_name char(130)` | |
| | `intro_by char(35)` | `name_1 … name_5 char(26)` | |
| | `recom_by char(35)` | `mr char(14)` | |
| | `intro_dt date` | `last_word char(10)` | |
| | `mark char(1)` | `mark char(1)` | |

Types/widths are from the recovered DataWindow result-set definitions (byte-exact source). `dberror` types are unknown.

## 3. What the engine's own documentation settles

From `C:\sqlany50\win32\dbeng50w.hlp` — documentation for **this exact build**:

- Catalog objects: `SYS.SYSTABLE`, `SYS.SYSTABLEPERM`, `SYS.SYSCOLUMN`, **`SYS.SYSVIEWS`**, `SYS.SYSTRIGGER`, `SYS.SYSFOREIGNKEY`, `SYS.SYSINDEX`, `SYS.SYSPROCEDURE`, `SYS.SYSDOMAIN`, `SYS.SYSUSERPERM`, `syscollation`.
- **`SYS.SYSCHECK` does not exist** in this generation (0 occurrences in the help).
- One `create view SYS.SYSCOLUMNS (…)` definition was recovered from the database's own bootstrap (`…\vm\db-catalog-bootstrap-ddl.txt`), giving the exact column list for that view in this file.

**Three names were corrected as a result** (`SYS.SYSVIEWS` plural, no `SYS.SYSCHECK`, `SYS.SYSCOLUMNS` is a view). Prepared queries from Phase 2A that used the wrong names would have failed.

## 4. Charset and collation — still blocked, and why

Plaintext probes of A-oct23 returned **0** for `cp1256`, `1256`, `windows-1256`, `unicode`, `iso8859`. The only `arabic` hit is **`arial (arabic)`**, a font name inside PowerBuilder metadata.

So the database does not describe its own charset in text. The catalog objects that would answer it exist (`syscharsets` with `type, id, csid, status, name, description, definition`; `syscollation` with `collation_order, collation_name, collation_label`) but their **rows** require the engine.

**The CP1256 finding applies only to PowerBuilder source text.** Database code page and collation: **BLOCKED**.

## 5. Blocked — requires execution

Exact catalog types and precisions · nullability · defaults · primary keys · foreign keys **and referential actions** · unique/check constraints · indexes · **triggers (including any on `subcatg`)** · views · stored procedures · per-table row counts · `sn` min/max/NULL/duplicate distribution · date ranges · orphaned references · per-page allocation.

## 6. The query plan for the lab (prepared)

Order matters — enumerate the catalog before trusting any prepared query:

1. `SELECT * FROM SYS.SYSTABLE` — confirm object names, then adjust.
2. `syscolumn` / `SYS.SYSCOLUMNS` — types, widths, nullability, defaults.
3. `SYS.SYSINDEX` — keys and indexes.
4. `SYS.SYSFOREIGNKEY` — **settles the family-deletion question**.
5. `SYS.SYSTRIGGER` — **settles whether `REFACTION`-like triggers exist**.
6. `SYS.SYSVIEWS`, `SYS.SYSPROCEDURE`.
7. `syscharsets`, `syscollation` — **before any Arabic data is read**.
8. `COUNT(*)` per table per variant; `MIN/MAX(sn)`; NULL/duplicate counts; `full_name` vs component comparison (see `PHASE-2A-DOMAIN-MAPPING.md` §8).

Every object name above is still a **hypothesis** until step 1 confirms it. One round of wrong names has already been caught; do not assume another cannot exist.
