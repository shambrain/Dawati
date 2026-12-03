# Dawati — Project instructions for every agent

## Mission

Recreate the legacy Marriage Invitation / Name Arrangement application as **Dawati (دعوتي)**: a reliable, easy-to-use, bilingual Arabic/English desktop application with accurate record management and high-quality A4, label, envelope, PDF and editable Word output. Preserve the behavior and data that the business still relies on. Improve usability, accessibility, safety, maintainability and portability without silently changing the meaning of existing records.

The only initial evidence is the supplied archive analysis in `docs/`. The actual legacy application source has not yet been completely exported and the database has not yet been opened with its matching engine. Therefore, do not claim that source analysis, row counts, schema constraints or migration are complete.

## Hard rules — never override these

1. **Original data is read-only.** Never modify, upgrade, repair, attach writable, unload, compact, convert, rename, delete, or replace the original ZIP, original `.DB` files, original `.PBL`/`.PBD` files, or the original executable. Work only on explicitly created disposable copies. Record the input SHA-256, output SHA-256, command, tool version, timestamps and operator for every forensic step.
2. **No destructive convenience commands.** Do not run `git reset --hard`, `git clean`, recursive deletion, broad overwrite, automatic format conversion, schema rewrite, or a migration that replaces its source. Do not run old executables/installers on the host. Any unavoidable legacy runtime test must occur in a disposable isolated VM with snapshots and no production network access.
3. **Never guess at historical records.** Preserve duplicate rows, original order where meaningful, exact field values, spaces, punctuation, Arabic bytes/text and original flags. Do not deduplicate, transliterate, normalize stored text, infer a year, rewrite serial numbers, or synthesize missing values during import. If a stable primary key is not present, retain source file/table/row ordinal and a content hash; never pretend that a generated key was an original key.
4. **No data exfiltration.** Never commit or upload real records, database files, exports, names, invitations, credentials, connection strings, PBL/PBD/EXE/DLL binaries, or backup archives to GitHub, MCPs, issue trackers, screenshots, public artifacts or LLM providers. Use synthetic fixtures for tests. Keep the repository private by default.
5. **No embedded secrets.** The legacy PBL contains a hard-coded database credential. Do not print or copy the actual value into logs, docs, code, commits, prompts or reports. Replace it with a modern configuration/secret mechanism and recommend rotation. Never use the old credential in the new system.
6. **Evidence before implementation.** Read `docs/LEGACY-ARCHIVE-ANALYSIS.md`, `docs/LEGACY-DATABASE-ANALYSIS.md`, and `docs/LEGACY-OBJECT-CATALOG.md` first. Extract and review all relevant PowerBuilder objects, DataWindow SQL, event scripts, menus and database metadata before rewriting behavior. Mark every statement Confirmed, Strong inference, or Unknown.
7. **No silent feature loss.** Every legacy workflow/layout in `docs/FEATURE-TRACEABILITY.md` must be mapped to an implemented feature or a written, business-approved decision to retire it. A visually modern UI is not a substitute for preserving business operations.
8. **No fake completion.** A build passing is not proof of data fidelity, RTL correctness, print alignment, backup restore, or cross-platform operation. Report actual commands, versions, test artifacts, failures and gaps. Do not say a task is complete while any release-blocking gate is unchecked.
9. **Do not replace source evidence with web guesses.** Web, Reddit, GitHub and documentation research may inform tooling, but archive contents and actual operator-confirmed behavior remain the authority for this system.
10. **Do not modify the user's global OpenCode/OMO configuration.** Use the project-local configuration in `.opencode/`. Do not overwrite user-level presets or agent files.

## First actions in a new session

1. Read this file and all legacy-analysis documents.
2. Inspect the current repository and working tree without changing it. Record branch, commit and existing modifications.
3. Confirm whether this is a fresh Dawati repository or an existing project; never initialize over an existing repository.
4. Create a protected `forensics/` workspace outside the Git repository. Copy the archive or relevant files there, mark them read-only, and verify hashes against `docs/ARCHIVE-MANIFEST.csv`.
5. Export PowerBuilder source and DataWindow objects from **copies**. Evaluate a tested PB6-compatible read-only extractor (candidate list in `docs/RESEARCH-AND-TOOLING.md`) and use PowerBuilder 6 Library Painter/export as the authoritative fallback. Keep raw exports immutable. Do not use PBL writers or repackers.
6. Determine the database engine/version, code page/collation, schema, constraints, triggers, indexes, stored procedures, row counts and record ranges using a compatible read-only connection to a disposable copy. The archive's SQL Anywhere 5.0 installer is evidence of a likely runtime era, not conclusive proof of the database's internal version.
7. Produce a workflow map and evidence ledger before designing the new domain model.
8. Only after the forensic baseline is documented, create the C# solution and implement vertical slices with automated tests.

## Product experience

- The product name is **Dawati (دعوتي)**. Put product strings in localization resources, not hard-coded UI code.
- Arabic and English are first-class, complete application languages. Offer a clear first-run language choice with large, unmistakable `العربية` and `English` options. Detect the operating-system UI culture as a suggestion, not as an irreversible choice. Persist the user's explicit selection and provide a permanent language switch in the main window.
- Arabic mode must use a true RTL layout. English mode must use LTR. Changing language must not alter user data, print content or date values.
- All menus, controls, dialogs, validation messages, tooltips, empty states, keyboard help, accessibility names, print/export dialogs, backup/restore messages and onboarding instructions need reviewed translations. No missing-key English fallback in Arabic mode.
- User-entered names may be Arabic, English or mixed regardless of the UI language. Use Unicode end-to-end, content-aware text direction per field/run, correct Arabic shaping and the Unicode Bidirectional Algorithm. Keep stored strings in logical Unicode order. Never manually reverse text or store pre-shaped Arabic glyphs.
- Do not translate, transliterate, or “correct” names. Search normalization may be applied to a search key only; keep original display and export values unchanged.
- Avoid icon-only actions, ambiguous symbols, crowded screens and hidden destructive actions. Use clear text labels in the selected language, plain-language confirmations, undo where possible, keyboard navigation, predictable focus, scalable text and high-contrast states.

## Legacy business behavior to preserve

The evidence indicates category maintenance, subcategory maintenance, five-part name data, honorific/title text, a separate full-name field, a legacy `last_word` field, subcategory introduction/recommendation metadata, serial numbering, a marked/selected list, missing serial-number reporting, serial-number gap filling, and multiple report/label/envelope layouts. These details are described in the analysis files. Verify exact business semantics before refactoring.

- Treat `mark` as a legacy selection/print flag unless further source evidence proves otherwise. Do not reinterpret it as archived/active status.
- Treat `full_name` and the five component columns as independently preserved legacy values until the original scripts establish whether one is derived from the other.
- Keep `last_word` as an opaque preserved field until its meaning and intended print use are confirmed; a legacy UI label resembles “Cast:” but this is not sufficient evidence to rename it.
- Preserve serial-number fill as an explicit, previewable user action. Do not silently renumber historical data. Show the exact affected rows and require confirmation; provide an audit record and undo/rollback.
- Verify the subcategory-delete trigger. The recovered SQL strongly suggests deleting related name rows. Replace implicit cascade deletion with an explicit, reviewable policy (prefer soft-delete/archive or an impact preview) and never silently discard related records.
- The old database was reused over many years according to the owner, but the archive does not prove whether it stores each event/year as separate rows, was overwritten/reset, or is a mixture of snapshots. Do not invent a year. Model an event/edition only after the existing data and user workflow establish the rule.

## Target architecture — subject to proof-of-concept gates

Preferred starting architecture:

- C# on **.NET 10 LTS**.
- **Avalonia UI 12.x** for Windows-first desktop delivery with a path to macOS/Linux. Verify the exact package/runtime versions at implementation time.
- SQLite for a single-user/local-first deployment, with migrations, foreign keys, transactions, integrity checks and a portable backup format. Do not put a SQLite file on a network share for concurrent multi-user writes.
- Repository and application-service interfaces so the data store can later be replaced by a central PostgreSQL-backed API if several workstations must edit the same live records at once.
- Clear layers: `Dawati.Desktop`, `Dawati.Application`, `Dawati.Domain`, `Dawati.Infrastructure`, `Dawati.Documents`, and corresponding test projects. Create a Visual Studio-compatible `Dawati.sln` at the repository root. Avoid putting business logic in window code.
- Keep legacy extraction/migration tooling in a separate, non-shipping tool project or scripts directory. The shipped Dawati application must not require PowerBuilder, SQL Anywhere 5, old ODBC drivers or legacy runtime DLLs.

Before committing to Avalonia, implement and test a small RTL spike: Arabic entry, mixed Arabic/English names, digits, punctuation, selection/copy/paste, keyboard input/IME and data-grid cells. If the controls fail on any target OS, investigate a maintained fix or switch to a browser-backed UI layer; do not ship a broken Arabic experience. Do not use AvaloniaEdit as a general text control without testing its RTL behavior.

## Database and migration rules

- Keep a raw legacy staging representation separate from the new normalized domain model.
- Preserve all source columns and raw values. Record source archive hash, source DB hash, source table, row ordinal, raw row hash, import batch, import tool/version, encoding decision and migration timestamp.
- Retain duplicates. Build a row-by-row reconciliation report and a reusable idempotent importer.
- Do not assume an identity column, primary key, foreign key, nullability, collation, date format, charset or event-year relation until verified from a live catalog query and source code.
- Validate every table count, duplicate group, null count, character length, min/max serial/date, and representative Arabic/English/empty/space-padded values before/after import. Compare exact values where possible; any transformation must be explicit and reversible.
- Use transactions and a migration ledger. Import first to staging, validate, then publish a new data store. The old database is never a live writable data source for Dawati.
- Keep a per-version immutable backup and restore test. A backup is not accepted until a restore has been demonstrated.

## Documents and printing

- Preserve the legacy reports and stock layouts where still used: main list, index, label variants, envelope and related/alternate print windows. Add modern preview and configurable templates without deleting familiar presets.
- A4 must be a true **210 × 297 mm** page, not a pixel approximation. Store paper size, orientation, margins, column/row counts, label dimensions, gutters, printable area and offsets in physical units.
- Maintain a single canonical document/print data model, then create independently testable PDF and DOCX exporters. Keep text as text/vector; never rasterize names to images as the normal output path.
- DOCX must be editable in Word and retain correct page setup, tables, headers/footers, fonts, paragraph direction and run-level RTL properties. PDF must embed fonts when licensing permits and preserve selectable/searchable text.
- Test Arabic-only, English-only, mixed script, Latin digits, Arabic-Indic digits, parentheses, punctuation, honorifics, long names, diacritics and fallback glyphs. Never assume an RTL container automatically solves the bidi order of every mixed-script run.
- For label and envelope output, support print calibration, printer-specific offsets, preview, clipping/overflow warnings, row/column presets and exact physical size. A small calibration sheet is required before production use.

## Engineering quality

- Add unit tests for domain rules and migration mappings; integration tests for SQLite transactions, triggers/policies, backup/restore and migrations; UI tests for key workflows and both locales; document golden-file/render tests; and packaging smoke tests on each supported OS.
- Add structured local logs with privacy filtering. Never log invitee names or full record contents by default.
- Include keyboard-only use, scalable DPI, minimum supported window size, readable line-height, clear focus indicators, screen reader names and non-color-only error states.
- Use pinned dependency versions, a dependency update policy, license review, SBOM, signed releases where practical, crash-free backup/restore and a documented rollback path.
- Use Context7 to retrieve current official library documentation, GitHub MCP to inspect candidate repositories/issues, and FigCraft for design exploration/prototypes if available. Never assume an MCP name or capability without checking the connected server's actual tools.

## Definition of done for a release

A release is not ready until all are true:

- Every legacy workflow has a traceable disposition and all kept features pass parity tests.
- Every source DB snapshot is inventoried; the chosen source snapshot is owner-confirmed; no distinct historical snapshot is silently ignored.
- Row counts and per-row reconciliation pass, duplicates and original strings are preserved, and source checksums remain unchanged.
- Arabic and English are complete, independently usable UI modes; mixed Arabic/English names render and edit correctly on each supported OS.
- All legacy print formats have a reviewed replacement or explicit retirement decision; A4/labels/envelopes pass measurement and regression tests.
- PDF and editable DOCX outputs pass visual, text-extraction and round-trip editing checks.
- Backup restore, database migration, packaging, upgrade and rollback tests pass.
- Security review confirms no hard-coded legacy credentials, no external data leakage, no unsafe auto-delete behavior and no private customer records in Git history.

## Reporting format

At the end of each work unit, report: **Changed files**, **Evidence**, **Tests run and results**, **Data-safety status**, **Known gaps**, and **Next safe step**. Include exact paths/commands/versions. Distinguish “implemented”, “tested”, “not tested” and “blocked”.


## Local legacy source folders — mandatory first-pass inventory

The developer's existing Windows workspace is `C:\Users\shambrain\Documents\GitHub\Dawati`. It already contains these three source directories; do not rename, flatten, merge, delete, or overwrite them:

- `marriage-apr24/` — inspect as one legacy application/database snapshot.
- `marriage-oct23/` — inspect independently as another snapshot.
- `PB6-SQLANY/` — inspect as the legacy PowerBuilder 6 / SQL Anywhere toolchain and supporting material.

These are user-reported directory names, not proof of their contents. At the beginning of work, recursively inventory every file and nested archive in all three directories, recording relative path, size, extension, SHA-256, timestamps where available, and archive membership. Identify executables, PBL/PBD, DB/DBA/LOG, SQL, DataWindow exports, source, installers, DLLs, fonts, templates, reports and documentation. Do not execute legacy binaries or installers. Do not open any original DB in write mode.

Compare duplicate-looking files by hash, not filename. Maintain separate source-snapshot identities for `marriage-apr24` and `marriage-oct23`; do not assume month labels establish chronology or canonical authority. `PB6-SQLANY` is a toolchain/reference source, not a database snapshot unless evidence proves otherwise. If the supplied earlier archive and these folders disagree, preserve all variants and document the conflict.

The first deliverable is a source inventory and evidence-backed reconciliation report. Do not start implementation or migrate rows until the inventory, PowerBuilder object recovery, live schema inspection on disposable DB copies, and owner decisions are complete.

## Public GitHub repository safety

The remote `https://github.com/shambrain/Dawati` was checked on 2026-11-30 and is currently public. Treat every commit as publicly readable. Do not commit real legacy DB files, row exports, family/customer names, invitations, personal information, embedded credentials, private logs, PBL/PBD/EXE/DLL binaries, installers, or original ZIP archives. Keep source evidence in a separately protected local workspace. Recommend changing the repository to private before any non-public business information is introduced; do not change repository visibility automatically. Add explicit deny patterns and run secret/PII/file-type scans before every commit.

## Research-before-build rule

Before selecting libraries or implementing high-risk features, research current official documentation and release support for OpenCode, OMO Slim, .NET, Avalonia, SQLite, Arabic shaping/BiDi, PDF and DOCX generation, PowerBuilder extraction, and SQL Anywhere migration. Prefer vendor docs and maintained upstream repositories; use forums/Reddit only as corroborating operational reports. Record date checked, versions, license, maintenance state, compatibility evidence, known limitations and a runnable proof-of-concept. Never select a package solely from an agent's memory or an old blog post.
