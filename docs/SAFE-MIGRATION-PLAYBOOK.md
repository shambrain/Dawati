# Safe forensic extraction and data migration playbook

## Non-negotiable principle

The original database is an irreplaceable historical record. Dawati migration is **copy → inspect → export → reconcile → approve → import**, never “open the only copy and upgrade it”. Every tool operation must be repeatable and logged.

## Phase 0 — preserve the evidence

- Keep the supplied ZIP outside the app repository and backup locations.
- Verify the original archive hash from `LEGACY-ARCHIVE-ANALYSIS.md`.
- Create one read-only forensic copy per unique DB/PBL/PBD/EXE hash.
- Make at least two independent backups before any runtime test: one offline and one separately stored.
- Record source file path, size, timestamp (as supplied), hash and snapshot label.
- Do not make the DB available to any network share, cloud file sync or external MCP.

## Phase 1 — PowerBuilder source recovery

- Work from separate copies of `MARRIAGE.PBL` and `marriage.pbd` for each build variant.
- Evaluate `pb-devkit` (claims PB5–PB12.6) and legacy `PblDump` (reports PB6+ support) using read-only parse/list/export commands only. Confirm output by comparing object counts, names and object source content with the 103-entry inventory.
- Test the exact PB6 libraries, not a random later PB sample. Use a second extractor or PowerBuilder 6 Library Painter export as a cross-check for critical scripts.
- If a tool reports an unsupported version, corrupted object, unexpected encoding or incomplete export, stop and use the PB6-native route in a disposable VM. Do not use a PBL writer, packer or “repair” feature.
- Preserve two directories per build: `raw-export/` (never edited) and `normalized-analysis/` (for agent parsing/search only). Store extractor name/version and per-file hashes.
- Review the application open/close events, every window event, menu scripts, functions, DataWindow SQL, embedded SQL, transactions, validation and error paths. Extracted file count alone is not completion.

## Phase 2 — establish the real database identity

- Use a disposable VM with network disabled except for required, trusted setup; snapshot it before old engine installation.
- Install the matching SQL Anywhere engine from the bundled 5.0 media only if it is verified as the correct version and legally usable. Do not use the setup on the normal Windows workstation.
- Determine the DB file's actual version with the matching engine and query internal properties/catalogs. Capture engine/build, page size, collation, code page, encryption, recovery state and validation result.
- Determine whether the database requires a writable attach for normal startup. If so, clone the already-hashed forensic copy again and document all engine writes.
- Run validation against a disposable copy. Never invoke repair automatically.

## Phase 3 — extract schema and records

Extract the full set of user/application tables and objects:

- Tables, columns, exact SQL data types, widths, nullability, defaults and identity behavior.
- Primary keys, foreign keys, unique/check constraints, indexes and triggers.
- Views, stored procedures, events, aliases, user-defined functions and PowerBuilder metadata tables.
- Row counts, sequence/serial ranges, dates, distinct values, duplicate groups and orphan references.
- Code-page/encoding behavior using raw bytes plus known Arabic and English samples.

Use the SQL Anywhere version-matched `dbunload` / export tools, or a documented ODBC/ISQL extraction if unload fails. Retain `reload.sql`, DDL, CSV/other table extracts and command logs. Verify `dbunload -?` and binary version before use; several SQL Anywhere versions ship utilities with the same executable name.

## Phase 4 — handle SQL Anywhere 5/legacy upgrade limits

SAP says SQL Anywhere 9.0.2 and earlier cannot be upgraded directly to SQL Anywhere 17 with `dbupgrad`; the database must be rebuilt by unloading and reloading. The ZIP includes SQL Anywhere 5.0 tools, so a direct modern-engine attachment is not the safe assumption. The exact 5.0-to-modern extraction path must be proven with copies and matching utilities. Consider exporting records/schema using the original engine to a lossless, explicit intermediate format; use an intermediate supported SQL Anywhere generation only if necessary and documented. Do not assume the current SQL Anywhere 17 `dbunload` can read a version 5 database.

Never run a `dbupgrad` command against the only copy or use `-ar`/replace behavior on any original file. The desired production target is Dawati's modern store; upgrading SQL Anywhere merely to keep the legacy client alive is not the goal.

## Phase 5 — reconcile before designing the domain mapping

- Load every source DB version separately into staging.
- Do not concatenate all source snapshots. Determine whether they are chronological backups, independent variants or partial data sets.
- Create field-level mapping with: source column/type, destination field, encoding, whitespace handling, allowed transformations, and proof.
- Preserve rows exactly; keep duplicates; assign new Dawati keys without claiming they were legacy keys.
- Verify all original raw values remain recoverable from staging.
- Produce a signed-off comparison report by source file/table and by field.
- Document unknown semantics such as `last_word` and `full_name` instead of guessing.

## Phase 6 — import into Dawati

- Write a one-way, idempotent importer that can be rerun into a clean staging database.
- Use transactions and a migration ledger. A failed import must roll back and leave the source untouched.
- Validate foreign keys and application-level invariants only after raw import; report violations rather than auto-repairing them.
- Map legacy `mark` into a separate current selection state only if the source meaning is verified; store the original value as historical source metadata.
- Preserve serial number gaps. Do not call the old “fill missing serials” operation during migration.
- Store per-batch provenance and source-row hash. Keep the raw table export under restricted local storage, not the Git repository.

## Phase 7 — sign-off and cutover

- Have the business owner choose the canonical active dataset/snapshot.
- Have the operator compare category/subcategory counts, a sample of names in Arabic/English, missing number reports and each still-used print format.
- Run a full restore test on a different location/device before cutover.
- Make the first Dawati database a new copy; keep all legacy snapshots sealed and retained.
- Keep a rollback path to the original application/DB in its isolated legacy environment, not as the primary production flow.
