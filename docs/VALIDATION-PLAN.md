# Validation plan and release gates

## 1. Forensic integrity

- [ ] Outer ZIP SHA matches documented value.
- [ ] All 277 outer entries match size/hash manifest.
- [ ] Nested ZIP contents match manifest.
- [ ] Unique DB hashes remain distinct and unchanged.
- [ ] Root/backup/nested PBL/PBD/EXE variants are retained independently.
- [ ] No original file was written by any tool.
- [ ] Extractor version, commands and export hashes are recorded.

## 2. Source recovery

- [ ] PB6 object inventory matches 103 root entries and 91 backup entries, or differences are explained.
- [ ] Every window, menu, function, app event and DataWindow source is exported and searchable.
- [ ] Embedded SQL, DataWindow retrieval SQL, triggers and transaction behavior are catalogued.
- [ ] Each legacy control and report has a feature-traceability row.
- [ ] Every inferred field meaning has an evidence citation or remains marked Unknown.

## 3. Database validation

- [ ] Exact engine version, page size, collation, code page and encryption state recorded.
- [ ] Database validity checked on disposable copy.
- [ ] Tables, columns, keys, constraints, indexes, triggers, views and procedures exported.
- [ ] Row count, null/blank count, duplicate groups, serial range and date range recorded for each source snapshot.
- [ ] All imported rows carry source hash, source snapshot, table and row provenance.
- [ ] Duplicate rows preserved; no auto-deduplication.
- [ ] Arabic/English raw bytes and decoded values reconciled.
- [ ] No synthetic year, primary key or name component value was presented as original data.
- [ ] Serial gaps retained and reported; no auto-renumbering occurred during import.
- [ ] Trigger/delete behavior has tests and a reversible policy.
- [ ] Source and target row-by-row hashes reconcile or differences are explicitly approved.
- [ ] Backup restore validated on a different directory/device.

## 4. Business workflow parity

- [ ] Category add/edit/archive/restore.
- [ ] Subcategory create/edit and relationship validation.
- [ ] Name creation/editing of all legacy fields.
- [ ] Category/subcategory/name selection path.
- [ ] Mark/select/unselect behavior and range boundaries.
- [ ] Missing serial report.
- [ ] Serial gap preview, cancel, confirm, audit and undo.
- [ ] Main list, index, labels and envelope presets.
- [ ] Print preview zoom and page navigation.
- [ ] User confirms each previously used report/layout.

## 5. Bilingual UX and accessibility

Test on each supported OS:

- [ ] First-run language selection shows `العربية` and `English` visibly.
- [ ] OS culture suggestion can be overridden and saved.
- [ ] Every UI resource key has a reviewed translation in both languages.
- [ ] Switching language does not clear forms, selection or change database content.
- [ ] Arabic UI is RTL and English UI is LTR.
- [ ] Arabic-only, English-only and mixed Arabic/English values render in correct order.
- [ ] Latin and Arabic-Indic digits, punctuation, brackets, slash and hyphen are correct.
- [ ] Keyboard/IME, caret movement, selection, copy/paste and backspace work.
- [ ] Search normalization never changes stored source text.
- [ ] Keyboard-only navigation, visible focus, screen reader labels, scalable text and contrast pass.
- [ ] The everyday operator can complete core tasks without developer help.

## 6. Documents and printing

- [ ] Each used output maps to an approved Dawati template.
- [ ] A4 PDF and DOCX report 210×297 mm page geometry.
- [ ] Margins/orientation/columns/label dimensions measured.
- [ ] Labels/envelopes pass physical 100% calibration sheet on actual printers.
- [ ] Long names wrap or trigger visible warning; no silent clipping.
- [ ] Arabic shaping, mixed script, digits and punctuation pass on PDF and DOCX.
- [ ] PDF text is selectable/searchable and extraction returns logical text.
- [ ] DOCX is editable; Word opens it without repair; a round-trip render is reviewed.
- [ ] Fonts and embedding rights are verified.
- [ ] Output filenames, metadata and save location are clear in Arabic/English.

## 7. Security, resilience and packaging

- [ ] No hard-coded credentials, legacy default password, connection string or secret in the new source.
- [ ] Old embedded credential never appears in reports, commits or logs.
- [ ] No DB export or personal record in Git history, CI artifact, issue, MCP prompt or screenshot.
- [ ] No hard-delete from common UI; archive/restore or impact preview exists.
- [ ] Writes are transactional and failures rollback.
- [ ] Backup versioning, checksum, retention and tested restore.
- [ ] Offline/local mode works without external service.
- [ ] Install/update/upgrade/rollback tested.
- [ ] Windows build and each additional advertised OS build smoke-tested.
- [ ] Release notes, version, dependency/license inventory and support policy are published.

## 8. Evidence artifacts

Keep synthetic, non-sensitive test artifacts in the repo:

- `artifacts/forensics-summary.md` (hashes/metadata only)
- `artifacts/source-object-diff.md`
- `artifacts/database-reconciliation.json` (no names or raw records)
- `artifacts/rtl-ui-test-results/`
- `artifacts/doc-golden/`
- `artifacts/backup-restore-test.md`
- `artifacts/release-smoke-test.md`

Full raw data exports and real record comparisons remain in a restricted, untracked forensic location. Commit only anonymized counts, metrics and test fixtures.
