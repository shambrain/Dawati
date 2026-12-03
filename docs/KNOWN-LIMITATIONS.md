# Known limitations and open decisions (DawatiHub)

Status as of 2026-12-03. Nothing here is hidden in the code; each item states what was
measured, what is missing, and what would close it.

## 1. PDF text layer is not text-faithful — **FAIL**

- **Measured:** a PDF produced by Edge 158 maps every shaped Arabic glyph in `/ToUnicode` to an
  Arabic presentation form (U+FB50..U+FEFE), e.g. `<0E32> <FEB4>`, instead of the stored base
  letter U+0633.
- **Effect:** the page prints and displays correctly and the text is selectable, but copy and
  search return presentation forms, so searching a stored name inside the PDF does not match.
- **Pinned by:** `DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation`.
- **Mitigation in place:** DOCX and HTML exports store the exact logical Unicode string
  (`DocumentTests.Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size`
  asserts the exact Arabic string). Use DOCX/HTML when the text must be searchable or editable.
- **Closes with:** a PDF writer that shapes with HarfBuzz and emits cluster-level `ToUnicode`,
  or a LibreOffice/LibreOffice-portable PDF backend that is measured to be correct.
- Details: `docs/PDF-ENGINE-DECISION.md`.

## 2. DOCX visual round-trip in Microsoft Word — **NOT TESTED**

Word is not installed on the build machine. The DOCX is verified structurally (OpenXML:
`BiDi`, `BiDiVisual`, `RightToLeftText`, `w:pgSz` 11906 × 16838 twips, exact text) and opened
without repair by the OpenXML SDK, but nobody has looked at it in Word. Owner review required.

## 3. Envelope paper size — **UNRESOLVED**

The legacy envelope object declares A4 portrait, the legacy menu says "23 × 16" (C5). The
conflict cannot be resolved from the archive alone. DawatiHub ships C5 (229 × 162 mm) as the
default and keeps the page size configurable, so both can be printed without a code change.

## 4. Label stocks and calibration — **PARTIAL**

Only the "Laser Address 0.50 × 1.75 5267" stock (139.7 × 25.4 mm cells, 6 rows × 1 column) is
reconstructed from the legacy object geometry. The other legacy label windows
(`w_label2_new`, the 1×7, 1×8 and 2×7 variants) are **not** implemented. Printer-specific
offsets and a calibration sheet are not implemented; the geometry is exact, the placement on a
real printer is unverified.

## 5. Audit detail is stored in English — **KNOWN GAP**

`audit_entries.summary` is written in canonical English so the trail is stable and
machine-readable. The UI localises the action label from resources and hides the summary
column in Arabic mode. There is no Arabic audit summary and no separate `target` column.

## 6. `subcatg.mark` — staged, not modelled

The recovered `subcatg` table has a `mark` column, and 6 families have `mark = 1`. No recovered
UI or script shows a family-level print flag, so the value is preserved verbatim in
`legacy_rows` but has no DawatiHub field. It is not lost; it is not interpreted.

## 7. Source snapshot choice — **OWNER DECISION REQUIRED**

Ten distinct `MARRIAGE.DB` byte-versions exist in the machine inventory
(`D:\DawatiForensics\sealed\database-variants\v01..v10`). v10 is the file the live ODBC DSN
points at and is the import source. v08 (844 families / 16,841 names) holds more rows than v10
(797 / 14,342). **No variant was discarded**, all are sealed and reconciled
(`D:\DawatiForensics\reports\variant-reconciliation.csv`), but the owner must confirm that v10
is the dataset the business wants migrated.

## 8. `dberror` table — not modelled

The live database contains 4 `dberror` rows (PowerBuilder error log). They are inside the sealed
source and the unload, but DawatiHub has no table for them; they are not business data.

## 9. Platform and packaging — **WINDOWS ONLY, NO INSTALLER**

- The desktop shell is WPF (`net10.0-windows`) by ADR 0001. macOS/Linux are not supported and
  not tested. The Domain/Application/Infrastructure/Documents layers are platform-neutral.
- There is no MSI/MSIX, no code signing and no upgrade/rollback packaging test. The application
  runs from `dotnet run --project src\DawatiHub.Desktop` or the build output folder.

## 10. Concurrency and scale — **SINGLE WRITER**

One SQLite file on local disk, one writer. A network share is explicitly unsupported for
concurrent editing; a PostgreSQL-backed `IDataStore` is the documented path if several
workstations must edit live records.

## 11. Keyboard-only and screen-reader coverage — **PARTIAL**

Tab order, `AutomationProperties.Name` on the window and all nine tabs, and full-window RTL/LTR
switching are implemented and were verified through UI Automation. A full keyboard-only
walkthrough of every tab and a screen-reader narrative have not been executed as an automated
test.

## 12. Font licensing — **NOT AUDITED**

The PDF uses whatever Arabic font Edge resolves. Whether that font may be embedded/distributed
with the product has not been reviewed. A bundled, licensed Arabic font is the safe end state.

## 13. Remote delivery of the source — **BLOCKED**

The feature branch exists locally with three clean commits. Pushing to
`https://github.com/shambrain/Dawati` requires an authenticated GitHub session:

- Git Credential Manager is configured (`credential.helper = manager`) and starts a **device-code
  browser sign-in**, which a human must complete;
- two attempts ended with `User canceled device code authentication` / `could not read Username`,
  because no session exists and nobody completed the flow;
- no PAT is present in the environment or the Windows credential store.

Nothing was force-pushed and no remote ref was changed. A verified Git bundle and the exact
push commands are in `D:\DawatiForensics\working\handover\`.
