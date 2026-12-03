# Cross-snapshot comparison and manifest reconciliation

**Generated:** 2026-11-30T13:20Z
**Question answered:** are `marriage-apr24` and `marriage-oct23` two historical snapshots, two copies of one snapshot, or something else?

---

## 1. Headline result

`marriage-apr24` and `marriage-oct23` are **the same application distribution** — 136 files each, 135 byte-identical — **with exactly one difference: the root `MARRIAGE.DB`.**

| Status | Files |
|---|---:|
| identical (path + size + SHA-256) | 135 |
| different content at the same path | 1 (`MARRIAGE.DB`) |
| only in apr24 | 0 |
| only in oct23 | 0 |

**Confidence: CONFIRMED** by SHA-256 comparison of every file in both trees.

### What this means

- The folder names do **not** label two application versions. There is one application build (binaries last written 2014-09-24) and two database states.
- The `backup/` subfolder inside each snapshot is also byte-identical between the two snapshots, including the 3.12 MB backup database.
- Both snapshots contain byte-identical `marriage.zip` and `newmariiage.zip`.
- Therefore the only genuinely distinct evidence in the apr24/oct23 pair is the pair of root databases.

This **corrects** the earlier preliminary framing in `docs/LEGACY-ARCHIVE-ANALYSIS.md`, which described "three distinct database byte-versions" derived from a single archive. With the April folder included, there are **four** distinct database byte-versions.

## 2. Complete file-level reconciliation table (non-identical rows only)

| relative_path | apr24 size | oct23 size | status |
|---|---:|---:|---|
| `MARRIAGE.DB` | 5,414,912 | 5,414,912 | **different-content, same size** |

Everything else — `marriage.exe`, `MARRIAGE.PBL`, `marriage.pbd`, all 96 DLLs, all 8 `.lib`, all 4 `.tlb`, all `.ini`, both ZIPs, `BACKUP.BAT`, `PKZIP.EXE`, `testbase.h`, and the entire `backup/` subtree — is byte-identical.

The full 136-row table is in `C:\Users\shambrain\Documents\Dawati-Forensics\inventory\cross-snapshot-comparison.csv`.

## 3. Reconciliation against the earlier archive analysis

The prior static study produced `docs/ARCHIVE-MANIFEST.csv` (285 rows: 277 outer archive files + 8 nested ZIP members). We reconciled it against the real local files.

| Result | Count |
|---|---:|
| manifest rows matching a local file by path **and** SHA-256 | **277 / 277 outer files** |
| nested-ZIP-member rows (validated separately against live archive contents) | 8 |
| local files not present in the manifest by path or hash | **1** |
| manifest rows with no local counterpart | 0 |

**The single local file absent from the earlier manifest is `marriage-apr24\MARRIAGE.DB`.**

Interpretation (STRONG INFERENCE): the earlier `Ogapp(1).zip` contained only the `marriage-oct23` tree and `PB6-SQLANY`. The `marriage-apr24` tree is a later, locally-made duplicate of that same tree with a different live database. This is consistent with the owner having continued to use the application after the archive was captured.

The reconciliation also **independently re-verified all 277 outer-file hashes** from the earlier analysis against bytes on disk. That is a meaningful cross-check: the earlier document is not merely plausible, its hashes are correct.

## 4. Nested archive members — verified live

All four nested archives are flat 4-member app backups. Members were hashed in memory (no extraction to source).

| Archive (SHA-256) | Member | Size | Member SHA-256 | Match |
|---|---|---:|---|---|
| `marriage.zip` `3fb2fbb3…` | `marriage.exe` | 27,648 | `42b63e7f…` | = `backup\marriage.exe` (older build) |
| | `marriage.pbd` | 388,608 | `c14c74bd…` | = `backup\marriage.pbd` |
| | `MARRIAGE.PBL` | 573,440 | `ac7e8a7c…` | = `backup\MARRIAGE.PBL` |
| | `MARRIAGE.DB` | 3,117,056 | `fabfb4c0…` | = `backup\MARRIAGE.DB` (**variant B**) |
| `newmariiage.zip` `b09d8253…` | `marriage.exe` | 27,648 | `941e2d27…` | **third EXE build** |
| | `marriage.pbd` | 412,160 | `011fd37c…` | **third PBD build** |
| | `MARRIAGE.PBL` | 609,280 | `7772c636…` | **third PBL build** (609,280 B) |
| | `MARRIAGE.DB` | 3,454,976 | `4a4266fa…` | **variant C** |

### Three distinct application builds are in evidence

| Build | EXE | PBL | PBD | Where |
|---|---|---|---|---|
| **1 (oldest?)** | `42b63e7f` | `ac7e8a7c` (573,440) | `c14c74bd` (388,608) | `backup\`, `marriage.zip` |
| **2 (current)** | `7d9c5ce8` | `cbaac358` (608,768) | `70cd6ab6` (412,160) | both roots |
| **3** | `941e2d27` | `7772c636` (609,280) | `011fd37c` (412,160) | `newmariiage.zip` only |

Note build 3's PBL is **1 KB larger** than build 2's while its PBD is the **same size**. That is a real source difference, not a rename. Chronology is **UNKNOWN** — do not infer from the misspelled archive name, the file sizes, or the folder months.

## 5. Database variants (summary — detail in `DATABASE-VARIANTS.md`)

| Variant | Paths | Size | SHA-256 |
|---|---|---:|---|
| **A-oct23** | `marriage-oct23\MARRIAGE.DB` | 5,414,912 | `fc8e0ac34bf8ea7fa4148dd08d0fdbdfdd41ed057d8f4c4961822cd997534be2` |
| **A-apr24** | `marriage-apr24\MARRIAGE.DB` | 5,414,912 | `a0e64e76869ef2ae0d38e8302b3d4610307d7697301b98271594dd97d20ff25d` |
| **B** | `*\backup\MARRIAGE.DB`, `marriage.zip!MARRIAGE.DB` | 3,117,056 | `fabfb4c09e3e70e27fcea2eb9707a751b7e7d6e4854cd1dce6482d4b49c6ab27` |
| **C** | `newmariiage.zip!MARRIAGE.DB` | 3,454,976 | `4a4266fa4b8f15fdd74b43fe92b7bcb562366eeff70c2546368ba43298d6db90` |

A-apr24 and A-oct23 share an identical byte length and an identical structure, which is consistent with **the same database file captured at two different times** rather than two independently created databases. Block-level analysis (2,048-byte page size, proven) confirms common lineage but reveals **mutual divergence**: they share only ~30% of pages verbatim, and each is missing ~1,843 pages present in the other. **There is no superset — neither file contains everything the other does.** Strengthened detail in `DATABASE-VARIANTS.md`.

The 2007-era pair (B, C) and the 2025-era pair (A) share engine, schema and fixed structures but **essentially zero record pages**. They are separate record populations; merging them would combine two different sets of invitee records.

## 6. Conclusions and confidence

| Statement | Confidence |
|---|---|
| apr24 and oct23 are one application build with two database states | **CONFIRMED** |
| The earlier manifest's 277 outer hashes are correct for the files on disk | **CONFIRMED** |
| `marriage-apr24\MARRIAGE.DB` is the only evidence not covered by the earlier analysis | **CONFIRMED** |
| There are four distinct database byte-versions | **CONFIRMED** |
| There are three distinct application builds | **CONFIRMED** |
| A-apr24 and A-oct23 are the same database lineage at two divergent states | **STRONG INFERENCE** (identical size/structure, 30% shared pages, mutual loss) |
| Neither A file is a superset of the other | **STRONG INFERENCE** (~1,843 pages of each absent from the other) |
| B → C is a same-day backup → later-state pair (2007-12-15) | **STRONG INFERENCE** (ZIP member timestamps 09:09:42 → 11:19:42 + `BACKUP.BAT`) |
| A-lineage and B/C-lineage are separate record populations | **STRONG INFERENCE** (4 of 1,810 A data pages appear in B) |
| Which database is authoritative / most complete | **UNKNOWN** — requires engine inspection and owner decision |
| Build order 1 → 2 → 3 | **UNKNOWN** — no reliable chronological evidence |

## 7. Prohibition reminder

Do not merge, deduplicate, or overwrite any of these variants. Every variant must be retained permanently and imported (if at all) as a separate, provenance-tagged source.
