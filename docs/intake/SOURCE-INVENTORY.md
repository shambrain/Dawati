# Source inventory — three legacy folders

**Generated:** 2026-11-30T13:13Z
**Method:** read-only recursive enumeration + SHA-256 of every file; ZIP members hashed in memory without extraction.
**Machine-readable manifests (external, never in Git):**

- `C:\Users\shambrain\Documents\Dawati-Forensics\inventory\source-inventory-all.csv` — 413 rows, all columns
- `…\manifest-marriage-apr24.csv`, `…\manifest-marriage-oct23.csv`, `…\manifest-PB6-SQLANY.csv`
- `…\nested-archive-inventory.csv` — 16 archive members
- `…\duplicate-hash-report.csv` (77 duplicate groups), `…\name-collision-report.csv`
- `…\cross-snapshot-comparison.csv`
- `…\manifest-vs-local-reconciliation.csv`
- `…\inventory-summary.json`

Inventory columns: `snapshot_id, root_folder, relative_path, file_name, extension, size_bytes, sha256, modified_utc, created_utc, attributes, archive_parent, classification, sensitive_risk, inspection_status, notes`.

---

## 1. Totals

| Metric | Value |
|---|---:|
| Total files enumerated | 413 |
| Total bytes | 121,296,985 |
| Distinct SHA-256 values | 210 |
| Hash failures | 0 |
| Folders | 3 (+ `backup/` subfolder in each app snapshot) |

## 2. Composition by classification

| snapshot | classification | count |
|---|---|---:|
| marriage-apr24 | runtime-library (.dll) | 96 |
| marriage-apr24 | configuration (.ini) | 8 |
| marriage-apr24 | link-library (.lib) | 8 |
| marriage-apr24 | executable (.exe) | 4 |
| marriage-apr24 | type-library (.tlb) | 4 |
| marriage-apr24 | powerbuilder-dynamic-library (.pbd) | 4 |
| marriage-apr24 | database (.DB) | 2 |
| marriage-apr24 | powerbuilder-library (.PBL) | 2 |
| marriage-apr24 | archive (.zip) | 2 |
| marriage-apr24 | registry-config (.reg) | 2 |
| marriage-apr24 | script (.bat) | 2 |
| marriage-apr24 | source-header (.h) | 2 |
| marriage-oct23 | *(identical distribution to above)* | — |
| PB6-SQLANY | extensionless binary | 114 |
| PB6-SQLANY | installer disk volume (.1/.2/.3) | 17 |
| PB6-SQLANY | setup-info (.INF) | 4 |
| PB6-SQLANY | executable (.EXE) | 4 |
| PB6-SQLANY | response-file (.RSP) | 1 |
| PB6-SQLANY | runtime-library (.DLL) | 1 |

## 3. Key application evidence (per snapshot; both snapshots identical unless noted)

| File | Size (B) | SHA-256 | Role | Confidence |
|---|---:|---|---|---|
| `marriage.exe` | 27,648 | `7d9c5ce8…8fbaa6` | 32-bit GUI client | CONFIRMED PE32 |
| `MARRIAGE.PBL` | 608,768 | `cbaac358…cd9e32` | PB6 source library, 103 entries | CONFIRMED `HDR*PowerBuilder…0600` |
| `marriage.pbd` | 412,160 | `70cd6ab6…2cab71` | PB6 compiled library | CONFIRMED |
| `MARRIAGE.DB` | 5,414,912 | *differs between snapshots* | live database | CONFIRMED — see `DATABASE-VARIANTS.md` |
| `pbodb60.ini` | 62,001 | — | ODBC driver profile catalogue | CONFIRMED (driver metadata, not app config) |
| `pblab60.ini` | 26,668 | — | label stock / printer definitions | CONFIRMED — decoded by document engineer |
| `pbfnt60.ini` | 179 | — | font substitution | CONFIRMED |
| `pbappl.reg` | 1,924 | — | PB.Application.6 automation ProgID | CONFIRMED |
| `pbgreg.ini` | 172 | — | PB registration map | CONFIRMED |
| `BACKUP.BAT` | 70 | `87bf04e7…32699` | delete-then-zip-to-A: backup | CONFIRMED (destructive; see security report) |
| `PKZIP.EXE` | 31,408 | `1493c0d2…7425b` | legacy zip utility | CONFIRMED |
| `testbase.h` | 10,461 | — | test harness header, not domain logic | STRONG INFERENCE |
| `marriage.zip` | 965,071 | `3fb2fbb3…09bc6` | 4-member nested app archive | CONFIRMED |
| `newmariiage.zip` | 1,062,207 | `b09d8253…9f9c7ae` | 4-member nested app archive (different build) | CONFIRMED |

Full-file hashes: see the external CSV. The truncated hashes above are for readability only — quote the CSV when accuracy matters.

## 4. `PB6-SQLANY` — two disjoint installer trees

| Tree | Files | Distinct hashes | Product string |
|---|---:|---:|---|
| root + `DISKIMGS\` | 86 | 85 | `AppName=Sybase SQL Anywhere for Windows 95 and Windows NT`; uninstall entry `Sybase SQL Anywhere 5.0` |
| `DEV16\` + `DEV16\DISKIMGS\` | 55 | 54 | `AppName=Sybase SQL Anywhere for Windows` |

Only **3 hashes** are shared between the two trees, so these are two different installer builds, not a duplicated folder.

Two distinct `SETUP.EXE` builds exist: 729,088 B (`ce6606ec…`) and 423,120 B (`1f7e6d5a…`).
Four distinct `SETUP.INF` builds exist: 49,034 / 49,052 / 42,608 / 42,626 B.

**Conclusion:** `PB6-SQLANY` is toolchain/installer media, not a database snapshot. The presence of a SQL Anywhere **5.0** installer is CONFIRMED; it is evidence of era, **not** proof of the internal version of any `MARRIAGE.DB` on disk.

## 5. Duplicates and name collisions

- **77 groups of identical content at more than one path** — overwhelmingly the apr24/oct23 mirror (96 runtime DLLs, 8 libs, 4 tlbs, etc.).
- Same-name/different-hash collisions worth attention:

| File name | Distinct hashes | Distinct sizes | Meaning |
|---|---:|---|---|
| `MARRIAGE.DB` | 3 (across 4 paths) | 3,117,056 / 5,414,912 | four physical DB files, three distinct hashes — **plus** `newmariiage.zip` member, making four distinct DB byte-versions overall |
| `MARRIAGE.PBL` | 2 | 573,440 / 608,768 | older vs current source library |
| `marriage.pbd` | 2 | 388,608 / 412,160 | matching compiled pair |
| `marriage.exe` | 2 | 27,648 / 27,648 | **same size, different hash** — different build of the same-length binary |
| `SETUP.EXE` | 2 | 423,120 / 729,088 | two SQL Anywhere installer builds |
| `SETUP.INF` | 4 | 4 sizes | installer variants |

## 6. Timestamps as provenance (metadata only, not proof of chronology)

| Modified date | Files | Reading |
|---|---:|---|
| 1997 series (Aug–Nov) | ~250 | original SQL Anywhere / PowerBuilder runtime build dates |
| 2004-01-26 | 6 | — |
| 2007-12-15 | 6 | the 3.12 MB backup DB and companions |
| 2014-09-24 | 6 | `marriage.exe`, `marriage.pbd`, `MARRIAGE.PBL` in both snapshots — **the application build date** |
| 2025-01-09 | 1 | `marriage-oct23\MARRIAGE.DB` |
| **2026-11-30** | **1** | **`marriage-apr24\MARRIAGE.DB` — same day as this analysis** |

The 2026-11-30 timestamp on `marriage-apr24\MARRIAGE.DB` (11:35:12Z) is **earlier than the folder's own creation time** (12:54Z), so it travelled with the file and was not assigned by extraction. Whether the content was changed that day cannot be determined from metadata alone. **This must be explained by the owner before that file is used as a migration source.** Recorded as an open question, not as an assumption.

File attributes: 409 files are `Archive`-only; exactly 4 are `ReadOnly, Archive` — the four `MARRIAGE.DB` files. Those were already read-only before this session; no attribute was changed by us.

## 7. Archive extraction-risk assessment

| Risk | Assessment |
|---|---|
| Path traversal (`..\`) in members | none observed — all 16 members are flat filenames |
| Absolute paths in members | none observed |
| Nested ZIP recursion | two levels only (`marriage.zip`, `newmariiage.zip` are flat 4-member archives) |
| Extraction over originals | not performed; members were hashed in memory from a read-only handle |
| Executable members | yes (`marriage.exe`); never executed |
| Encrypted members | no evidence of encryption |

**Nothing was extracted onto a source folder at any point.**

## 8. What this inventory does *not* establish

- Which database is authoritative — **UNKNOWN**, requires owner + row-level comparison.
- Whether the 1997/2007/2014/2025 timestamps describe real business chronology — **UNKNOWN**.
- Internal DB engine version, page layout semantics, table/column definitions — **BLOCKED** without a compatible engine.
- PowerBuilder object semantics — in progress, see `POWERBUILDER-RECOVERY.md`.
