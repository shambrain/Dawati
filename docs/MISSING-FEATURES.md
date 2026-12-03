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

- **Measured (2026-12-03, three independent readers):** in the main-list PDF, Edge 158 maps
  **69 of 120** glyph→Unicode entries to Arabic **presentation forms** (U+FB50..U+FEFE) and only
  29 to base letters. The 54-name synthetic fixture reproduces this: **36 presentation forms**
  and 30 base letters. In the label PDF, 25 of 25 stored names were **not findable in either
  reading order**.
- **Effect:** the page prints correctly, but searching for a stored name inside the Edge PDF
  does not match and copy returns shaped characters.
- **Pinned by:** `DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation`.
- **Not affected:** DOCX and HTML store the exact logical Unicode string (asserted).
- **Measured alternative:** Microsoft Word 2021 `DOCX → PDF` maps **53/53** Arabic glyphs to base
  letters and keeps A4 landscape; extraction order is visual (19/19 names found reversed, 0/19
  logical). It requires desktop Word, so adoption is an owner decision, not a silent swap.
- **Closes with:** adopting the Word backend (with fallback), or a PDF writer that shapes with
  HarfBuzz and emits cluster-level `ToUnicode`.
- **Decision record:** `docs/PDF-ENGINE-DECISION.md`, measurements in
  `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.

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
  so "visually faithful to the original" is **unproven**. The main list now uses every recovered
  coordinate instead of a generic table, but the 0.107925 mm/unit scale is a strong inference and
  has not been checked against the original page.
- **Closes with:** one printed page from the old system (or a scan) for main list, index,
  one label sheet and one envelope, then a side-by-side measurement.

### 5. Label variant layouts are partly rebuilt

- Implemented: the absolute `5267` block (5.5 × 1.0 in, 6 × 1), all **97 stock geometries** as
  presets, and one-line design templates for `w_label1x7`, `w_label2` and `w_label2_new` with the
  recovered fonts (MCS Arafat 24 pt, Simplified Arabic 23 pt) and the legacy print line.
- Not implemented: `dw_labelx2` / `w_label3`. Its recovered definition has two compute objects and
  `rows_per_detail=2`; the physical stock and two-up arrangement are not recorded in the PBL. It is
  **BLOCKED-OWNER**, not silently approximated.
- Two variants (`w_label1x8`, `w_label2x7`) and their DataWindows are **dead code** in the shipped
  build; they must not be revived without owner confirmation.
- The physical stock for the live one-line designs was selected in the printer driver; the owner
  must confirm which stock each window used before a physical comparison.
- **Closes with:** owner confirmation of the stock/two-up arrangement, then a golden print test per
  live variant.

### 6. Physical print calibration is absent

- Geometry is exact in millimetres, but no printer-specific offsets, no calibration sheet and
  no real print have been produced.
- Applies to A4, every label stock and the envelope.
- **Closes with:** a calibration sheet per printer, stored offsets in settings, and a printed
  measurement. **BLOCKED on hardware.**

### 7. DOCX visual round-trip in Microsoft Word — **PARTIAL**

- Microsoft Word 2021 (16.0.15601.20142) **is** installed on this machine and was automated
  through COM. `diag-index.docx` opened without a repair prompt and exported to a 30-page A4
  landscape PDF.
- The generated DOCX is also verified structurally (OpenXML: `BiDi`, `BiDiVisual`,
  `RightToLeftText`, `w:pgSz` 11906 × 16838 twips, exact text).
- What is still missing is the **owner's visual review** in Word (page setup, table direction,
  run direction, no unexpected reflow).
- **Closes with:** one recorded owner pass over `index.docx` and `main-list.docx` in Word.
- Tooling: `tools/word-roundtrip.ps1`; measurements in `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.

### 8. Index page footer and golden output are unverified

- The legacy index prints `Page X of Y`; DawatiHub's index has no page-footer assertion and no
  golden comparison.
- **Closes with:** a footer in the index template and a golden-page test.

### 9. All 297 objects are now accounted for — **RESOLVED**

- `docs/PB-OBJECT-DISPOSITION.md` gives every one of the 297 recovered objects an explicit
  disposition (233 REIMPLEMENTED, 24 EXTENDED, 0 OPEN, 28 BLOCKED-OWNER, 12 NOT-APPLICABLE).
- The completeness invariant is enforced by `tools/ObjectDisposition` and
  `LegacyInventoryTests`.
- The remaining work is the **28 BLOCKED-OWNER objects**: the two dead-code windows and their
  DataWindows, plus `dw_labelx2`/`w_label3`, whose two-up geometry and physical stock require the
  owner's confirmation.

---

## Medium

### 10. Keyboard-only and screen-reader coverage is partial

- The Phase 4 shell gives every navigation item a localized accessible name, keeps the selected
  page in the UI Automation tree, and draws visible focus in every control template.
- Clipboard paste, backspace, select-all, replacement typing, mixed-script paste, caret position
  and Arabic/English switch preservation pass an automated probe (10/10,
  `tools/ui-automation-probe.ps1`).
- Still manual: Arabic IME composition, a full keyboard-only traversal of every page, and a
  Narrator/NVDA narration pass.
- **Closes with:** a recorded Arabic IME pass, a per-page keyboard walkthrough and a Narrator/NVDA
  review.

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

### 21. Blend cannot load the .NET 10 WPF projects — **TOOLING LIMITATION**

- Blend 18.12 (Visual Studio 2026) opens `DawatiHub.sln` but leaves all seven projects
  `(unloaded)`; `MainWindow.xaml` opens in the source editor, not the design surface.
- The application builds and runs normally with `dotnet build`; XAML remains editable as text.
- **Not a product defect and not a reason to change framework.** Recorded in
  `docs/BLEND-WPF-VERIFICATION.md`.
- **Closes with:** a Blend/Visual Studio version that loads SDK-style .NET 10 WPF projects.

### 22. Document preview is a dedicated window — **OPEN (deliberate)**

- The Documents page presents the report sequence and a clear preview action, but the actual
  preview opens in `PreviewWindow` rather than inside the page.
- Keeping the dedicated window means the canonical document and WebView2 preview path are
  unchanged; embedding a second renderer was judged a print-fidelity risk for this phase.
- **Closes with:** a reused preview surface that loads the same canonical HTML without changing
  document geometry, plus golden and print checks.

### 23. 100 % / 150 % scaling and high contrast — **NOT TESTED**

- The host runs at 125 %. The Phase 4 layouts were measured at 1440 × 900, 1280 × 720 and
  1920 × 1080 physical sizes on that host, but a 100 % or 150 % session requires a Windows
  sign-out and was not performed.
- High-contrast mode and Windows text scaling above 125 % are also untested.
- **Closes with:** a short session at each scaling level and a high-contrast visual check.

---

## Phase 5 print blockers

### 24. Original print environment is inaccessible — **BLOCKED**

- The legacy application is installed on another laptop, not on this machine; there is no legacy VM,
  no path and no credentials to it here.
- No original print preview, print job, `.psr`, `.prn` or scanned page was acquired. No visual or
  physical parity row can be promoted to PASS.
- The safe acquisition procedure and required record fields are in
  `docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`; the evidence table is
  `docs/PRINT-PARITY-MATRIX.md`.

### 25. Recovered label fonts are not installed — **BLOCKED-OWNER**

- `Monotype Koufi` and `MCS Arafat S_U normal.` are not installed on this machine; Simplified
  Arabic and Arial are.
- HTML/DOCX now carry the recovered font names, but exact glyph appearance and embedding/licensing
  require the original fonts or an owner-approved substitute.
- **Closes with:** the owner supplying the licensed fonts, a font licence review, and a print
  comparison.

### 26. Label 3 two-up arrangement is unconfirmed — **BLOCKED-OWNER**

- `dw_labelx2` / `w_label3` contains two compute objects side by side and `rows_per_detail=2`; the
  physical stock and row/column arrangement are not recorded in the PBL.
- The exact question is in `docs/PRINT-PARITY-MATRIX.md`. It is not implemented as a guessed
  one-line label.

## Deliberately retired (not missing)

| Legacy behaviour | Why retired | Replacement |
|---|---|---|
| `BACKUP.BAT` deletes the previous archive and copies to `A:` | Destroys the only backup; no verification | Versioned, checksummed, restore-tested `BackupService` |
| Hard delete of a family that still has names | Silent data loss risk | Archive + impact preview + `ON DELETE RESTRICT` |
| Missing-number algorithm that hangs on duplicates/NULLs | Defect | `NumberingDiagnosticsAnalyzer` reports duplicates and trailing gaps |
| Hard-coded database credential | Security | Local configuration; owner rotation |
| `dwr_index` column caption `رقم الصفحة` for the serial | Mislabel | Correct serial caption |
| `ادخلت بوسطة` typo | Typo | `ادخلت بواسطة` |
