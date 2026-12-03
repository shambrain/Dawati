# Legacy archive analysis — `Ogapp(1).zip`

**Review date:** 2026-11-30  
**Original archive:** `Ogapp(1).zip`  
**Archive SHA-256:** `df9c09b9d66b6369704cb1ca889c99be442735a14628b7b0b08100671686375e`

## 1. Scope and method

The supplied ZIP was enumerated and its nested ZIPs were inspected. File extensions, sizes, binary headers, configuration text, embedded strings, PowerBuilder object identifiers, DataWindow metadata/SQL strings, installer setup metadata, and SHA-256 hashes were examined. No legacy executable, installer, PowerBuilder runtime, or database engine was launched. No database was opened, repaired, upgraded, unloaded, or modified.

The archive contains 277 outer ZIP file entries (about 69 MB uncompressed), plus two nested application ZIPs with four members each. `docs/ARCHIVE-MANIFEST.csv` records size and SHA-256 for every outer file and each nested archive member. The archive itself is not copied into this project.

## 2. What the software is

The evidence identifies a **PowerBuilder 6.0 / 32-bit Windows GUI application** called `marriage.exe`, with application libraries `MARRIAGE.PBL` and `marriage.pbd`, and a Watcom/Sybase SQL Anywhere-era database called `MARRIAGE.DB`.

The UI and report names make the business purpose clear: maintaining marriage invitation-related category/subcategory and name data, selecting records, maintaining serial numbers, and arranging/printing lists, indexes, labels and envelopes. The archive does not prove all business rules or the meaning of every legacy field; those must be recovered from exported scripts and an operator walkthrough.

### Stack evidence

| Evidence | Finding | Confidence |
|---|---|---|
| `MARRIAGE.PBL` header | `HDR*PowerBuilder 0600` | Confirmed — PowerBuilder 6.0 library format |
| `marriage.pbd` header | `HDR*PowerBuilder` plus `00600F` marker | Confirmed — PB6-era compiled library |
| Runtime DLLs | `pbvm60.dll` family and other `pb*60.dll` libraries | Confirmed — PowerBuilder 6 runtime deployment |
| `marriage.exe` | PE32, x86, Win32 GUI | Confirmed — 32-bit Windows executable |
| `pbodb60.ini` | ODBC profiles including Watcom SQL / SQL Anywhere | Confirmed — PowerBuilder ODBC connectivity settings |
| `PB6-SQLANY/SETUP.INF` | `AppName=Sybase SQL Anywhere for Windows 95 and Windows NT`; destination `c:\sqlany50`; product group SQL Anywhere 5.0 | Confirmed — included installer targets SQL Anywhere 5.0 |
| `MARRIAGE.DB` header | `WATCOM International Corp Copyright 1987,1994` string | Confirmed — Watcom database file family; exact DB engine version not proven |

The installer establishes that SQL Anywhere 5.0 materials were bundled, but do not assume that every database copy was last opened or created by precisely that engine version. Query the DB version using a compatible engine on a disposable copy.

## 3. Outer archive map

| Area | Count | What it contains |
|---|---:|---|
| `marriage-oct23/` direct children | 69 | Current-looking app bundle: DB, EXE, PBL/PBD, PowerBuilder 6 runtime DLLs, ODBC/font/label settings, registry settings, legacy backup script, nested ZIPs and helper files |
| `marriage-oct23/backup/` | 67 | Older app/runtime/database snapshot, including another EXE/PBL/PBD/DB variant and runtime files |
| `PB6-SQLANY/` | 141 | Old SQL Anywhere 5.0 setup package split into install media/disk images, with database engine, ODBC, SQL tools and documentation components |
| **Total outer files** | **277** | — |

### Important application files

| Path | Size | Purpose / finding |
|---|---:|---|
| `marriage-oct23/marriage.exe` | 27,648 B | Main 32-bit GUI executable |
| `marriage-oct23/MARRIAGE.PBL` | 608,768 B | PB6 application/source library; 103 object entries recovered from its library directory |
| `marriage-oct23/marriage.pbd` | 412,160 B | Compiled PowerBuilder library |
| `marriage-oct23/MARRIAGE.DB` | 5,414,912 B | Largest included database copy; not proven canonical solely because it is largest |
| `marriage-oct23/pbodb60.ini` | 62,001 B | PowerBuilder ODBC driver/profile configuration; includes Watcom/SQL Anywhere profile sections |
| `marriage-oct23/pblab60.ini` | 26,668 B | Legacy label-stock/printer definitions, including A4 label formats |
| `marriage-oct23/pbfnt60.ini` | 179 B | Legacy font substitution configuration |
| `marriage-oct23/pbappl.reg` | 1,924 B | PowerBuilder.Application.6 automation/ProgID registration |
| `marriage-oct23/pbgreg.ini` | 172 B | PB registration/component mapping |
| `marriage-oct23/BACKUP.BAT` | 70 B | Legacy database-only ZIP-to-floppy backup routine; see section 8 |
| `marriage-oct23/PKZIP.EXE` | 31,408 B | Old ZIP utility used by the backup routine |
| `marriage-oct23/testbase.h` | 10,461 B | Test-tool/PowerBuilder COM harness API header; ancillary, not core marriage domain logic |

The remaining `pb*60.dll`, `.lib` and `.tlb` files are old PowerBuilder runtime/compiler/driver/support dependencies. They are deployment evidence, not reusable components for Dawati. The new app should not ship or depend on them.

### SQL Anywhere installer contents

The installer setup file names the product **Sybase SQL Anywhere 5.0** and describes a Windows 95 / Windows NT installation. The media includes (among others) `dbeng50.exe`, `dbunload.exe`, `dbupgrad.exe`, `dbbackup.exe`, `dbvalid.exe`, `dbinit.exe`, `dbinfo.exe`, `isql.exe`, ODBC pieces such as `wod50t.dll` / `wodbcnt`, and SQL Central / administration tools. Preserve this installer only as a forensic compatibility resource. Do not run it on a modern host; use an isolated legacy VM and inspect licensing/security implications.

## 4. Three distinct database byte-versions — do not merge blindly

There are four physical references to DB data across the archive, but only **three distinct database SHA-256 values**. Two locations contain byte-identical copies of the 3.12 MB snapshot.

| Snapshot label (inventory label only) | Location | Size | SHA-256 | Relationship |
|---|---|---:|---|---|
| A — root app DB | `marriage-oct23/MARRIAGE.DB` | 5,414,912 B | `fc8e0ac34bf8ea7fa4148dd08d0fdbdfdd41ed057d8f4c4961822cd997534be2` | Unique 5.41 MB database copy |
| B — backup DB | `marriage-oct23/backup/MARRIAGE.DB` | 3,117,056 B | `fabfb4c09e3e70e27fcea2eb9707a751b7e7d6e4854cd1dce6482d4b49c6ab27` | Unique 3.12 MB copy |
| B — nested copy | member `MARRIAGE.DB` inside `marriage-oct23/marriage.zip` | 3,117,056 B | `fabfb4c09e3e70e27fcea2eb9707a751b7e7d6e4854cd1dce6482d4b49c6ab27` | Byte-identical to snapshot B |
| C — alternate app ZIP DB | member `MARRIAGE.DB` inside `marriage-oct23/newmariiage.zip` | 3,454,976 B | `4a4266fa4b8f15fdd74b43fe92b7bcb562366eeff70c2546368ba43298d6db90` | Unique 3.45 MB copy |

These are not merely renamed copies. The files differ in size and hash. The archive does not identify which DB is authoritative, the time span represented by each, whether one was a test copy, or whether all contain complementary data. A larger binary may contain more pages or free space, not necessarily more records. The owner must select the source baseline after row-count, date-range, field-value and business review. Retain all three source variants permanently.

## 5. Application executable/library variants

The root app, backup folder and nested ZIPs also contain different EXE/PBL/PBD versions. They should be treated as separate builds.

| Variant | Executable | PBL | PBD | DB |
|---|---:|---:|---:|---:|
| Root `marriage-oct23/` | 27,648 B | 608,768 B | 412,160 B | 5,414,912 B |
| `marriage-oct23/backup/` | 27,648 B | 573,440 B | 388,608 B | 3,117,056 B |
| `marriage.zip` nested members | 27,648 B | 573,440 B | 388,608 B | 3,117,056 B |
| `newmariiage.zip` nested members | 27,648 B | 609,280 B | 412,160 B | 3,454,976 B |

The `marriage.zip` nested app files match the backup variant byte-for-byte. The `newmariiage.zip` application files are another build and are not byte-identical to the root files. Selected hashes:

| Variant | EXE SHA-256 | PBL SHA-256 | PBD SHA-256 |
|---|---|---|---|
| Root app | `7d9c5ce879b57f19e02a2d6b1747ebe22cb42df0a94f0c699dd51df3258fbaa6` | `cbaac3581032a03e5fdd3cafe146d5a5bf15037101cfd686fa7d234dfdcd9e32` | `70cd6ab608d4a354ab7adeb4056e1e3c1e04cad434dca210592888025f2cab71` |
| Backup / `marriage.zip` | `42b63e7f67dcc9d47311d4162fe8998dd79f06ce2e2a12a354255e0d7bc7f860` | `ac7e8a7cd43f7e16e4d4cad7603e1572b81e09d62254fe755eac7267767b7d75` | `c14c74bda65c77f666a764e660e9a7c94c79a6bca5a750f7fa2858d830c621f6` |
| `newmariiage.zip` | `941e2d27a83c95e301bd0856c8d96a4e59f0f99d54feb4dec59928e58fa05fb2` | `7772c636d35f3dbbcfce1e3e82bce59ff6a149776e585917eb241c752d88f3a1` | `011fd37ccb631a23618ac705af98f0f3089f2c1c691874ecaf54b3e5d55c1c2a` |

Do not infer chronology from the misspelled archive name or file size. The full manifest contains the hashes of every file and nested member.

## 6. PowerBuilder application structure and workflows

The main PBL yielded 103 library object entries: 24 `.srd`, 24 `.dwo`, 21 `.win`, 21 `.srw`, three `.men`, three `.srm`, and one each of `.apl`, `.sra`, `.pra`, `.fun`, `.srf`, `.bin`, `.srj`. The older backup PBL yielded 91 entries. See the complete object names in `LEGACY-OBJECT-CATALOG.md`.

### Recovered workflow map

1. **Application startup:** `marriage.apl` starts the application, connects through PowerBuilder's SQLCA/ODBC configuration, and opens `w_main`.
2. **Main navigation:** `w_main` and `m_main` act as the main launcher/menu.
3. **Master data:** `w_maincat`, `w_subcat`, `w_namedetail` edit category, subcategory and name-related data; related DataWindows supply the actual columns and SQL.
4. **Guided selection:** `w_selection_category`, `w_selection_subcategory`, and `w_selection_name` expose a staged category → subcategory → name selection flow.
5. **Selection/marking:** SQL/DataWindow strings refer to mark values and selection by category and serial-number range. `mark` should be preserved as a selection state pending full script review.
6. **Serial-number repair:** `w_missing_no_list` displays missing serial numbers and supports printing. `w_autosno_change` confirms before filling missing serial numbers and has a success message. Preserve the explicit action, preview, scope and outcome; do not auto-renumber on import.
7. **Print/preview:** `w_print` and `w_print_anc` are print windows with zoom menu choices (20%, 40%, 60%, 80%, 100%, 200%).
8. **Reports:** main list, index, labels, label variants and envelope output are represented by separate windows/DataWindows. The legacy labels include names such as `w_label1`, `w_label2`, `w_label3`, `w_label2_new`, `w_label2x7`, `w_label1x8`, `w_label1x7`, and `w_envelope1`.

This is a source-object-based functional map, not a complete screen-by-screen validation. The PB source export and a safe operator walkthrough must establish exact button captions, field ordering, keyboard behavior, report filters, and all save/commit/rollback semantics.

## 7. Print and font evidence

The archive includes a `pblab60.ini` with legacy label-stock definitions, including A4 label configurations. The DataWindow resources include main-list, index, label and envelope layouts. At least one recovered DataWindow descriptor indicates the Windows A4 paper-size code; this does **not** prove that every report uses A4. Each individual DataWindow must be inspected and measured.

Legacy font strings include Arabic-capable fonts such as `Arial (Arabic)` and `Simplified Arabic`, plus a proprietary/legacy MCS Arabic font name and an Arabic charset marker (178). Some window metadata contains RTL-related flags. This suggests Arabic output was anticipated in parts of the program, but it is not evidence of complete Unicode, mixed-direction, or modern OS compatibility. The encoding/code page used by the stored database text is unknown until the DB connection metadata and sample bytes are inspected.

Preserve original fonts/configuration as evidence. Do not install proprietary/old font files into the new product or replace glyphs in stored data. Select properly licensed modern Arabic fonts after visual proof testing.

## 8. Legacy backup behavior — serious weakness

`BACKUP.BAT` contains exactly:

```bat
 del marriage.zip
 pkzip marriage marriage.db
 copy marriage.zip a:
```

It deletes a previous `marriage.zip`, zips only `marriage.db`, then copies the resulting archive to drive `A:`. It does not back up the EXE, PBL/PBD, runtime, configuration, schema export, user preferences or logs. The script has no visible checksum, retention, verification, restore test, timestamped naming, off-device destination, or failure reporting. It deletes the previous ZIP before the replacement is proven good.

Dawati must replace this with versioned, non-destructive backups: atomic/consistent database snapshot, checksum, backup metadata, retention policy, optional encrypted copy, independent destination and a scheduled restore-validation test. Never carry forward the old delete-first behavior.

## 9. Security finding

A database login name and password are embedded in a PowerBuilder application/library connection script. The exact password is intentionally withheld from this report. Treat it as compromised: do not reuse it, do not expose it in further exports or logs, and rotate it if the old database/server is still in use. The new app must not use hard-coded database credentials. Use OS-protected local secrets or a central identity/secret mechanism appropriate to the deployment model.

## 10. What static inspection could not establish

No SQL Anywhere server/ODBC engine or PowerBuilder IDE was used to open the DB/PBL in this session. The following remain **Unknown / unverified**:

- Internal database version/page size, encoding/code page, collation, encryption status and database validity.
- Actual row counts, primary/foreign keys, check constraints, indexes, default values, nullability and exact column widths from the live catalog.
- Full trigger/procedure definitions and all dependencies (some SQL strings were visible, but not a complete catalog dump).
- Whether the three DB variants represent successive yearly data, partial exports, test data, or independent states.
- Whether a separate year/event dimension exists in the database.
- Whether `full_name` is manually entered, generated, or maintained by scripts; what `last_word` means; whether `mr` is a title/honorific field; and whether leading/trailing spaces have business meaning.
- Every report's exact paper size, orientation, margins, label measurements, sort order, font and printer-driver assumptions.
- Application behavior not represented in the recovered strings, including all validation, transaction, delete and error-recovery paths.

The first implementation milestone is to close these evidence gaps with non-destructive export and reconciliation, not to build a guessed schema.
