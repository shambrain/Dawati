# Legacy database analysis — inferred structure and migration safeguards

## 1. Evidence level

This is a **static inference from PBL/DataWindow metadata, SQL strings and configuration**, not a live catalog export. The database files were not opened in this review. The app stores `MARRIAGE.DB`, uses a Watcom/Sybase SQL Anywhere-era ODBC connection, and the archive bundles a SQL Anywhere 5.0 installer. Exact engine version, code page and catalog constraints remain unknown.

## 2. App-facing entities visible in recovered metadata

### `catg` — category

| Column | Recovered type | Interpretation | Confidence |
|---|---|---|---|
| `ctg` | `CHAR(15)` | Category label/key used by related queries | Strong inference |
| `mark` | `CHAR(1)` | Legacy mark/selection state | Strong inference; exact values from script strings include 0/1 behavior |

### `subcatg` — subcategory

| Column | Recovered type | Interpretation | Confidence |
|---|---|---|---|
| `sn` | `NUMBER` | Serial/sequence number used by missing-number and range selection windows | Strong inference |
| `intro_by` | `CHAR(35)` | Introduction metadata / “introduced by” | Strong inference from field name |
| `recom_by` | `CHAR(35)` | Recommendation metadata / “recommended by” | Strong inference from field name |
| `intro_dt` | `DATE` | Introduction date | Strong inference from field name |
| `mark` | `CHAR(1)` | Mark/selection flag | Strong inference |
| `ctg` | `CHAR(15)` | Parent category reference | Strong inference from DataWindow joins |
| `s_ctg` | `CHAR(20)` | Subcategory key/label | Strong inference from joins and object names |

### `name` — invitation/name record

| Column | Recovered type | Interpretation | Confidence |
|---|---|---|---|
| `ctg` | `CHAR(15)` | Category association | Strong inference |
| `s_ctg` | `CHAR(20)` | Subcategory association | Strong inference |
| `name_1` | `CHAR(26)` | Name component 1 | Strong inference; order and labels must be inspected |
| `name_2` | `CHAR(26)` | Name component 2 | Strong inference |
| `name_3` | `CHAR(26)` | Name component 3 | Strong inference |
| `name_4` | `CHAR(26)` | Name component 4 | Strong inference |
| `name_5` | `CHAR(26)` | Name component 5 | Strong inference |
| `mr` | `CHAR(14)` | Likely title/honorific field; do not hard-code that meaning until verified | Inference |
| `full_name` | `CHAR(130)` | Full display name | Confirm the relationship to component fields; preserve independently |
| `last_word` | `CHAR(10)` | Separate legacy field; exact semantics unconfirmed | Unknown |
| `mark` | `CHAR(1)` | Selection/print mark | Strong inference |

The DataWindow SQL uses `trim(mr)`, `trim(full_name)` and `trim(last_word)` in display/print expressions. It also joins `name` to `subcatg` on `ctg` and `s_ctg`, and uses category/subcategory and serial order. Some report queries select marked rows and order by category, `subcatg.sn`, and `full_name`.

### `dberror` — error information

Recovered application strings include `err_text` and `err_code`, and objects `f_dberror.fun` / `f_dberror.srf` exist. Confirm whether `dberror` is a persistent table or only a naming convention/runtime object, and inspect the actual database catalog before treating it as a business entity.

### PowerBuilder catalog objects

The database strings include PowerBuilder catalog names such as `pbcatedt`, `pbcatvld`, `pbcatfmt`, `pbcatcol`, and `pbcattbl`. These support PowerBuilder metadata and are not invitation-domain tables. Preserve/extract them during forensic work, then determine whether any catalog data is still required by the modern app; do not blindly port them as domain tables.

## 3. Relationships and behaviors inferred

- `name.ctg` / `name.s_ctg` join to the subcategory's `ctg` / `s_ctg` pair.
- A subcategory belongs to a category.
- `subcatg.sn` participates in serial numbering and missing-number detection.
- `mark` is actively manipulated by selection SQL. The recovered logic resets some subcategory marks and sets values to select records; treat it as a volatile selection/print flag unless complete source proves otherwise.
- A trigger named `REFACTION` appears to run after deleting from `subcatg` and delete associated rows from `name`. This indicates a destructive dependency/cascade in the original design. Recover the exact trigger from the DB catalog and preserve the relationship, but modernize the user experience to preview affected records and prefer a reversible archive/soft-delete policy.
- `SQLCA.AutoCommit=False` is set in the PowerBuilder connection code. Preserve explicit transaction boundaries and rollback behavior; do not assume each UI save commits independently.

## 4. Critical semantic cautions

1. **No event/year column has been proven.** The owner says the same database has been reused over many years. That could mean one persistent data set, one annual working set overwritten, append-only additions, or several copies. The static evidence does not resolve it. Keep each source DB snapshot as its own import source. Create an `Event`/`Edition` model only after scripts and the operator establish how yearly work is represented.
2. **Do not collapse five name components into one string.** Retain all source columns and a separately preserved `full_name`.
3. **Do not infer the meaning of `last_word`.** Preserve its raw value and legacy position in reports until verified.
4. **Do not normalize imported Arabic.** Some databases may have old single-byte code pages. Preserve raw bytes and decoded candidate values, document the chosen encoding per source snapshot and compare before accepting conversion.
5. **Do not use `mark` for active/inactive.** A separate `IsArchived` / status / print-selection model must be introduced only with a documented mapping.
6. **Do not auto-fill missing serials while importing.** Serial-number repair is a user-triggered maintenance task; import must preserve original gaps and order.
7. **Do not deduplicate.** Two similar invitee rows may intentionally represent two records; only an explicitly approved business operation can merge them.

## 5. Safe staging schema proposal

Create a raw import layer that preserves the original data before mapping it into the modern domain. Suggested fields for every imported source row:

- `ImportBatchId`
- `SourceArchiveSha256`
- `SourceDatabaseSha256`
- `SourceDatabaseLabel` (e.g., snapshot A/B/C; never presented as chronology)
- `SourceTableName`
- `SourceRowOrdinal` (or verified legacy key if one exists)
- `SourceRowHash`
- `RawPayload` (or a typed shadow table for every legacy column)
- `EncodingName` / `CodePageDecision`
- `ImportedAtUtc`
- `ImporterVersion`
- `ReconciliationStatus`

For the domain layer, model Category, Subcategory, Name/Invitee, Event/Edition (only after confirmed), PrintSelection, PrintTemplate, PrintJob/ExportSnapshot, and AuditEvent. Use generated new IDs, but retain legacy identity/provenance columns separately. Imported historical values should be immutable by default until a user explicitly edits them; record both old and new values in an audit trail.

## 6. Migration sequence

1. Make bit-for-bit forensic copies of every unique DB hash and verify the hashes.
2. In an isolated VM, install/use a compatible SQL Anywhere 5.0 runtime from the bundled installation media, if required. Keep a VM snapshot before engine installation or DB attachment.
3. Open each working copy read-only if supported; if the engine requires writable metadata, use a second disposable copy and document that the engine changed it. Query the internal DB version, page size, collation, code page, encryption, tables, columns, keys, indexes, triggers, views, procedures and row counts.
4. Run integrity validation on copies. Record warnings/errors; never use a repair option on the only copy.
5. Export every app table to delimited or another lossless intermediate form with an explicit encoding and schema script. Preserve exact text and padded spaces; choose quoting/escaping that can round-trip separators, newlines and Arabic.
6. If SQL Anywhere's unload/reload route is used, use the matching versioned utility and retain both `reload.sql` and exported table files. The archive's `dbunload.exe` is an old utility; do not substitute a modern `dbunload` binary by filename alone.
7. Load into isolated staging SQLite tables (or a temporary SQL Anywhere bridge database if a compatibility hop is required). Do not write directly into the production domain tables.
8. Generate reconciliation by source database and table: total row count; inserted/rejected count; duplicate count; null/blank/space-only count; min/max serial/date; per-column lengths; exact source/output row hash; Arabic and mixed-script spot checks.
9. Compare snapshot A/B/C separately; explain their differences to the owner before choosing the active baseline or importing additional history. Never merge rows from different snapshots without approved rules.
10. After sign-off, publish a new database copy, keep the source files sealed, and run backup/restore plus full user acceptance tests.

## 7. SQL Anywhere upgrade research — practical warning

SAP's SQL Anywhere documentation states that version 9.0.2 and earlier databases cannot be upgraded to SQL Anywhere 17 using `dbupgrad`; they must be rebuilt by unloading and reloading. SAP also warns that the correct version of `dbunload` matters. Since the archive includes SQL Anywhere 5.0 tools, determine the exact DB file version and a supported extraction path first. A direct `dbupgrad` command against the supplied DB is not an acceptable plan.

Official references:

- https://help.sap.com/docs/SAP_SQL_Anywhere/a3e900ad39b94d689987e838835f39fe/81591cfe6ce210149f0889139dc8d91f.html
- https://help.sap.com/docs/SAP_SQL_Anywhere/61ecb3d4d8be4baaa07cc4db0ddb5d0a/813e1ef46ce21014ba8c91a0c9e0ae82.html
- https://help.sap.com/docs/SAP_SQL_Anywhere/e38b2f6217f24bdb90a3ff8ae57b1dd5/8184a0196ce210148e44c2c2c08aa7b0.html

The desired end state is a modern Dawati data store; a SQL Anywhere 17 database is not required as the final production target. It may be used only as an intermediate extraction/compatibility bridge if the exact version path requires it.
