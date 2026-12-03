# Missing features and open gaps

Everything the legacy application did, or that the brief requires, which DawatiHub does **not**
yet deliver — or delivers without adequate proof. Ordered by consequence, not by effort.

**Severity**

| Level | Meaning |
|---|---|
| **Release blocker** | A stated requirement is measured to fail, or an owner decision blocks correct output. |
| **High** | A legacy workflow is not reproducible, or output fidelity is unproven. |
| **Medium** | Usability, accessibility or maintainability gap that does not corrupt data. |
| **Low** | Polish, documentation or future-proofing. |

---

## Release blockers

### 1. Arabic PDF text is not searchable or copy-correct — **FAIL**

- **Measured:** Edge 158 writes Arabic **presentation forms** (U+FB50..U+FEFE) into the PDF
  `/ToUnicode` map instead of the stored base letters. Example mappings observed:
  `<0E32> <FEB4>`, `<08EE> <FEDF>`, `<0E2D> <FEA4>`.
- **Effect:** the page prints correctly, but searching for a stored name inside the PDF does
  not match, and copy returns presentation forms.
- **Pinned by:** `DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation`.
- **Not affected:** DOCX and HTML store the exact logical Unicode string (asserted).
- **Closes with:** a PDF writer that shapes with HarfBuzz and emits cluster-level `ToUnicode`
  (for example a measured LibreOffice/portable backend), or accepting DOCX/HTML as the
  text-faithful artifact and stating that in the product.
- **Decision record:** `docs/PDF-ENGINE-DECISION.md`.

### 2. Envelope paper size is unresolved — **OWNER DECISION**

- The legacy envelope DataWindow declares **A4 portrait**; the legacy menu says
  **"Envelope 23X16"** (C5). The archive cannot settle which was used.
- DawatiHub currently prints C5 landscape (229 × 162 mm).
- **Closes with:** owner confirmation of the physical envelope actually used, then either
  keep C5 or switch to A4 portrait. Both are a one-line `PageSetup` change plus a test.

### 3. Source snapshot choice is unconfirmed — **OWNER DECISION**

- Ten byte-distinct `MARRIAGE.DB` versions exist; v10 is the import source
  (4 categories / 797 families / 14,342 names). v08 holds more rows
  (844 families / 16,841 names).
- No variant was discarded; all are sealed and reconciled.
- **Closes with:** the owner confirming that v10 is the dataset to migrate.
- **Reference:** `docs/KNOWN-LIMITATIONS.md` §7, `docs/intake/DATABASE-VARIANTS.md`.

---

## High

### 4. No visual comparison against a real legacy printout

- No original PowerBuilder print sample (`.psr`, `.prn`, scanned page) exists on this machine,
  so "visually faithful to the original" is **unproven**, even though geometry matches the
  recovered properties.
- **Closes with:** one printed page from the old system (or a scan) for main list, index,
  one label sheet and one envelope, then a side-by-side measurement.

### 5. Label variant layouts are not rebuilt

- Implemented: the absolute `5267` block (5.5 × 1.0 in, 6 × 1) and all **97 stock geometries**
  as presets.
- Not implemented as content layouts: `w_label2_new`, `w_label1x7`, `w_label1x8`,
  `w_label2x7`, `dw_labelx2`, `dwr_label2x8`.
- Two of these (`w_label1x8`, `w_label2x7`) are **dead code** in the shipped build; they must
  not be revived without owner confirmation.
- **Closes with:** owner confirmation of which variants were actually used, then a template per
  live variant plus a golden test.

### 6. Physical print calibration is absent

- Geometry is exact in millimetres, but no printer-specific offsets, no calibration sheet and
  no real print have been produced.
- Applies to A4, every label stock and the envelope.
- **Closes with:** a calibration sheet per printer, stored offsets in settings, and a printed
  measurement. **BLOCKED on hardware.**

### 7. DOCX visual round-trip in Microsoft Word — **NOT TESTED**

- Word is not installed on the build machine. The DOCX is verified structurally (OpenXML:
  `BiDi`, `BiDiVisual`, `RightToLeftText`, `w:pgSz` 11906 × 16838 twips, exact text) and opens
  without repair in the OpenXML SDK, but nobody has looked at it in Word.
- **Closes with:** opening `index.docx` in Word 2019/365, checking page setup, table direction
  and run direction, and recording the result.

### 8. Index page footer and golden output are unverified

- The legacy index prints `Page X of Y`; DawatiHub's index has no page-footer assertion and no
  golden comparison.
- **Closes with:** a footer in the index template and a golden-page test.

### 9. All 297 legacy objects lack an individual disposition

- The per-object export CSVs are not on this machine, so a row-by-row 297-object accounting
  cannot be produced.
- **Closes with:** supplying `pbl-object-inventory.csv`, `object-catalogue.csv` and
  `dw-schema-evidence.csv`, or re-extracting the PBL/PBD with a proven PB6 extractor.
- **Reference:** `docs/FEATURE-PARITY-MATRIX.md` §6.

---

## Medium

### 10. Keyboard-only and screen-reader coverage is partial

- Tab order, `AutomationProperties.Name` on the window and all nine tabs, and full RTL/LTR
  switching exist and were checked through UI Automation.
- No automated keyboard-only walkthrough of every tab, no screen-reader narrative, no
  IME composition test for Arabic input.
- **Closes with:** UI-automation tests for each tab plus a recorded Narrator/NVDA pass.

### 11. Audit trail is English-only

- `audit_entries.summary` is canonical English; the UI localises the action label and hides the
  summary column in Arabic.
- No Arabic audit summary and no separate `target` column.
- **Closes with:** a structured audit payload (action code + target) rendered per language.

### 12. No structured, privacy-filtered log file

- Errors surface as localised messages; there is no rolling log with record-content filtering.
- **Closes with:** a file logger that never writes names or full record contents by default.

### 13. Print preview has no automated zoom/page-navigation test

- `PreviewWindow` renders the exact print HTML in WebView2.
- No test covers zoom levels, page count or overflow warnings.
- **Closes with:** WebView2 automation or a headless check of the preview HTML.

### 14. `subcatg.mark` is preserved but not interpreted

- The recovered `subcatg` table has `mark`; 6 families have `mark = 1`. No recovered UI or
  script shows a family-level print flag.
- The value is kept in `legacy_rows`; there is no DawatiHub field.
- **Closes with:** owner explanation of what a family-level mark meant, if anything.

### 15. `dberror` is not migrated

- The live database has 4 `dberror` rows (PowerBuilder error log). They are not business data
  and are not modelled.
- **Closes with:** a decision to import them for historical error text, or to record their
  retirement.

---

## Low

### 16. Packaging, installer and signing are absent

- No MSI/MSIX, no code signing, no upgrade/rollback packaging test. The app runs from
  `dotnet run` or the build output folder.
- **Closes with:** a packaged, signed build plus install/upgrade/uninstall tests.

### 17. macOS and Linux are unsupported

- The WPF shell is Windows-only by ADR 0001. Domain/Application/Infrastructure/Documents are
  platform-neutral, but no non-Windows run has been attempted.
- **Closes with:** a deliberate platform decision; not a defect while Windows-first is the
  agreed scope.

### 18. Arabic font licensing is not audited

- The PDF uses whatever Arabic font Edge resolves. Redistribution rights are unverified.
- **Closes with:** a bundled, licensed Arabic font and a licence record.

### 19. Multi-user concurrency is single-writer

- One SQLite file, one writer. A network share is explicitly unsupported for concurrent edits.
- **Closes with:** the documented PostgreSQL-backed `IDataStore` path if several workstations
  must edit live records.

### 20. Legacy credential rotation is owner-dependent

- The new code contains no embedded secret, but the old credential is still valid until the
  owner rotates it.
- **Closes with:** owner rotation of the legacy database password.

---

## Deliberately retired (not missing)

| Legacy behaviour | Why retired | Replacement |
|---|---|---|
| `BACKUP.BAT` deletes the previous archive and copies to `A:` | Destroys the only backup; no verification | Versioned, checksummed, restore-tested `BackupService` |
| Hard delete of a family that still has names | Silent data loss risk | Archive + impact preview + `ON DELETE RESTRICT` |
| Missing-number algorithm that hangs on duplicates/NULLs | Defect | `NumberingDiagnosticsAnalyzer` reports duplicates and trailing gaps |
| Hard-coded database credential | Security | Local configuration; owner rotation |
| `dwr_index` column caption `رقم الصفحة` for the serial | Mislabel | Correct serial caption |
| `ادخلت بوسطة` typo | Typo | `ادخلت بواسطة` |
