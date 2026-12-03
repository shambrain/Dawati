# Database variants — identification and lineage

**Sources:** `database-guardian` report + independent orchestration verification.
**Full technical report:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\database-guardian\DB-VARIANT-REPORT.md`
**Header/page decode:** `…\db-inspection\db-header-analysis.md`
**Safe VM procedure:** `…\db-inspection\isolated-vm-protocol.md`
**Quantitative comparison:** `…\db-inspection\db-variant-comparison.csv` (230 rows)

---

## 1. Four database byte-versions

| Label | Paths | Size | Pages @2048 | SHA-256 |
|---|---|---:|---:|---|
| **A-oct23** | `marriage-oct23\MARRIAGE.DB` | 5,414,912 | 2,644 | `fc8e0ac34bf8ea7fa4148dd08d0fdbdfdd41ed057d8f4c4961822cd997534be2` |
| **A-apr24** | `marriage-apr24\MARRIAGE.DB` | 5,414,912 | 2,644 | `a0e64e76869ef2ae0d38e8302b3d4610307d7697301b98271594dd97d20ff25d` |
| **B** | `marriage-*/backup/MARRIAGE.DB`, `marriage.zip!MARRIAGE.DB` | 3,117,056 | 1,522 | `fabfb4c09e3e70e27fcea2eb9707a751b7e7d6e4854cd1dce6482d4b49c6ab27` |
| **C** | `newmariiage.zip!MARRIAGE.DB` | 3,454,976 | 1,687 | `4a4266fa4b8f15fdd74b43fe92b7bcb562366eeff70c2546368ba43298d6db90` |

**Labels are identifiers, not chronology.** The folder names `apr24` / `oct23` are user-reported directory names and are not evidence of date. **Confidence: CONFIRMED** for the four distinct hashes; **UNKNOWN** for any dating.

## 2. What the file format proves without an engine

| Fact | Value | Confidence |
|---|---|---|
| Page size | **2,048 bytes** | **CONFIRMED** — `u32@0x1C` equals `size/2048` in 4/4 files; a second field at `0xC6` repeats it (8/8 checks) |
| Page count | 2,644 / 2,644 / 1,522 / 1,687 | **CONFIRMED** |
| Header length | 204 bytes (`0x00`–`0xCB`) | **CONFIRMED** |
| `0xCC`–`0x7FF` | repeating 53-byte Watcom copyright banner, 1,844 B, identical in all four | **CONFIRMED** |
| Engine era | Watcom / SQL Anywhere — plaintext catalog bootstrap (`create view SYS.SYSCOLUMNS…`, 30 `SYS*` names) in pages 1–3 | **CONFIRMED (text)** / STRONG INFERENCE (era) |
| Embedded DB name in plaintext | **none** — `MARRIAGE`/`marriage` appear zero times | **CONFIRMED (absence)** |
| Creation / last-modified date in bytes | **none usable** — all header fields constant across a 2007 and a 2025 file except six mutable fields of unknown meaning | **CONFIRMED (absence)** |
| Exact engine build / format version | — | **BLOCKED** |
| Code page / collation / encryption | — | **BLOCKED** |

### Correction to a circulated number
Variant C is **1,687 pages**, not 1,688. A previously circulated figure was wrong; the confirmed value comes from the header field plus exact `size / 2048` agreement.

## 3. Lineage — the important part

### 3.1 B → C (2007 pair): same day, backup then later state
- 68.4% of B's pages appear verbatim in C; 973 at the identical index.
- ZIP member timestamps: `marriage.zip` DB = **2007-12-15 09:09:42**; `newmariiage.zip` DB = **2007-12-15 11:19:42**.
- `backup\MARRIAGE.DB`'s filesystem mtime matches 09:09:42 **to the second**, and `BACKUP.BAT` in that folder is literally `pkzip marriage marriage.db`.

**Conclusion (STRONG INFERENCE):** B is a 09:09 backup; C is the 11:19 state of the same working database the same day after more data was added.

### 3.2 A-oct23 ↔ A-apr24: common lineage, **mutual divergence**

| Direction | Shared verbatim pages |
|---|---:|
| A-oct23 pages found in A-apr24 | 801 / 2,644 (30.3%) |
| A-apr24 pages found in A-oct23 | 799 / 2,644 (30.2%) |

Includes **315 byte-identical data-family pages**, 687 at identical index and 114 relocated (a B-tree reorganisation signature), plus identical header constants, banner, 48 fixed pages and catalog pages.

**Conclusion (STRONG INFERENCE):** one lineage, two frozen divergent states. **~1,843 pages of each file is absent from the other. There is no superset.** The direction of derivation and the relative recency are **UNKNOWN** — no claim is made that apr24 came after oct23.

> This is the single most consequential data finding in phase 1. It means "just use the newest file" is not a safe migration strategy: whichever file you choose, you may silently drop records that exist only in the other.

### 3.3 A-lineage vs B/C-lineage: separate record populations

Of A-oct23's 1,810 main data pages, **4** appear in B. The families `cdcad1e3 01 30`, `VCB` and `YMZ` have **zero** sharing.

**Conclusion (STRONG INFERENCE):** the 2007 pair and the 2025 pair share engine, schema and fixed structures but **not records**. They are two different populations of invitee records.

**Operational consequence:** a union of A and B/C would silently combine two different populations. Prohibited without an owner-approved rule and row-level reconciliation.

### 3.4 Schema appears unchanged 2007 → today (bounded)
Pages 1, 2, 3, 5 and 7–12 are **byte-identical in all four variants**, and the 48 zero-prefixed pages sit at identical indices (`3, 7, 38–69, 71–84`).

**STRONG INFERENCE:** the system catalog — and therefore the user schema — did not change between 2007 and 2025. **Bound:** inferred from identical catalog *pages*; catalog *rows* were not decoded. **This is not schema recovery.**

## 4. Closed-database determination

**CONFIRMED:** no `.db`, `.dba`, `.log`, `.trn`, `.tmp`, `.lsn`, `.mlg`, `.stm`, `.syb` or `.dat` file exists anywhere else in the three folders, and neither ZIP contains a log member. Every size is an exact multiple of the page size and the header page count matches the file size exactly in all four — inconsistent with a pending or partially written tail.

Two name look-alikes were ruled out rather than ignored:
- `PB6-SQLANY\DISKIMGS\DISK02\DBLOGT` and `DEV16\DISKIMGS\DISK04\DBLOGW` are **installer payload fragments** (`dblog.exe` is a registered utility in `SETUP.INF`; same fragment convention as `DBINFOT`, `DBVALIDT`, `DBUPGRDT`).
- `JCATALOG` is a Jet/ODBC catalog helper payload.

**Residual risk, not suppressed:** SQL Anywhere can run without a transaction log, and a log can be deleted. "Closed" means *no log is present*, not *a log was never used*. An unclean shutdown is possible — which is exactly why the VM protocol forbids attaching originals and requires hash-before/after measurement on a copy.

## 5. Three traps that would have produced false conclusions

1. **"100% of pages are non-zero, so 100% are in use."** False — free space is not zero-filled. The alternative hypothesis (banner pads every page tail) was tested and **refuted**: banner bytes total exactly 1,844, i.e. page 0 only.
2. **"The file fails UTF-8 validation, so the names are not Unicode."** Invalid inference — a binary container must fail UTF-8. Encoding stays BLOCKED.
3. **"Offset `0xD0` onward is a header constants region."** False — it is the repeating banner. Only `0x00`–`0xCB` are fields.

## 6. The mtime question — resolved without inventing a date

`marriage-apr24\MARRIAGE.DB` has filesystem mtime **2026-11-30 14:35:12 local (11:35:12Z)**. It **predates** the working-copy creation at 13:15Z, and its SHA-256 matches the baseline exactly, so **this session did not write it**. It reflects when the file last landed on this disk.

**This must not be read as the database's age.** The bytes carry no timestamp at all (§2). Per the project rule against inventing a year, no year may be attributed to A-apr24 from this value. It remains an **open question for the owner**, not a fact.

## 7. Snapshot selection — deliberately not made

**No canonical database is selected, and none can be selected from the available evidence.**

File size is not evidence: A-oct23 and A-apr24 are the **same size to the byte** yet differ in **54.3%** of content; and the largest file shares only 0.4% of its data pages with the 2007 pair.

Required before selection:
1. A version-matched engine session per the isolated-VM protocol.
2. Per-table `COUNT(*)` and row-level reconciliation for **all four** versions.
3. `subcatg.sn` MIN/MAX, gap analysis, duplicate-group analysis per version.
4. A written owner decision naming the active baseline **and** the disposition of every other version — including an explicit decision on whether the 2007 pair and the 2025 pair are different populations that must not be merged.

**Interim recommendation: treat all four as equally authoritative, keep them sealed, import nothing.**

## 8. Blocked — requires a version-matched engine

No guesses are offered for any of these:

exact engine product/build/format version · code page · collation · table/column names · exact types and lengths · nullability · primary keys · foreign keys · unique/check constraints · indexes · **triggers including `REFACTION`** · views · stored procedures · **row counts** · `subcatg.sn` min/max/gaps · date ranges · duplicate groups · which version is authoritative · per-page allocation status.

> Do not populate any migration mapping, schema document or traceability matrix from structural findings. The column types in `docs/LEGACY-DATABASE-ANALYSIS.md` remain inferences from DataWindow metadata, **not catalog facts**, and are not upgraded by this analysis.

## 9. Safety status

| Check | Result |
|---|---|
| Originals modified | **None** — 4/4 re-hashed as MATCH, three separate passes |
| Attributes | still `ReadOnly` |
| Legacy binary / installer executed | **None** |
| Original opened write-mode | **Never** |
| Original `.DB` content analysed | **No** — all analysis on hash-verified working copies |
| Real names emitted | **None** — aggregate counts and binary field values only |
| Credential values emitted | **None** |
| Repair / upgrade / compact / merge / dedup | **None** |
