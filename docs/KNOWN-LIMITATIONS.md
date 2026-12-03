# Known limitations and open decisions (DawatiHub)

Status as of 2026-12-03. Nothing here is hidden in the code; each item states what was
measured, what is missing, and what would close it.

## 1. PDF text layer is not text-faithful — **FAIL**

- **Measured (2026-12-03, two independent readers plus Word):** in the main-list PDF, Edge 158
  maps **69 of 120** shaped glyphs to Arabic presentation forms (U+FB50..U+FEFE) and 29 to base
  letters. In the label PDF, **0 of 25** stored names were findable in either logical or reversed
  order.
- **Effect:** the page prints and displays correctly and the text is selectable, but copy and
  search return shaped characters, so searching a stored name inside the Edge PDF does not match.
- **Pinned by:** `DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation`.
- **Mitigation in place:** DOCX and HTML exports store the exact logical Unicode string
  (`DocumentTests.Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size`
  asserts the exact Arabic string). Use DOCX/HTML when the text must be searchable or editable.
- **Measured alternative:** Word 2021 `DOCX → PDF` maps 53/53 Arabic glyphs to base letters,
  0 presentation forms, and keeps A4 landscape; extraction order is visual. It requires desktop
  Word and has **not** been adopted.
- **Closes with:** an owner decision to adopt the Word backend (with a fallback) or a PDF writer
  that shapes with HarfBuzz and emits cluster-level `ToUnicode`.
- Details: `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`, `docs/PDF-ENGINE-DECISION.md`.

## 2. DOCX visual round-trip in Microsoft Word — **PARTIAL**

Word **is** installed (2021, 16.0.15601.20142) and was automated. `diag-index.docx` opened
without a repair prompt and exported to a 30-page A4 landscape PDF. The DOCX is also verified
structurally (OpenXML: `BiDi`, `BiDiVisual`, `RightToLeftText`, `w:pgSz` 11906 × 16838 twips,
exact text). The main-list fixture `fixture-mainlist.docx` opened and exported to **8 pages**,
matching the HTML/Edge page count; its PDF text maps 73 base Arabic code points and 0
presentation forms. The remaining step is the owner's visual review of the fixed-frame page
placement, table direction and run direction in Word.

## 3. Envelope paper size — **UNRESOLVED**

The legacy envelope object declares A4 portrait, the legacy menu says "23 × 16" (C5). The
conflict cannot be resolved from the archive alone. DawatiHub ships C5 (229 × 162 mm) as the
default and keeps the page size configurable, so both can be printed without a code change.

## 4. Label stocks and calibration — **PARTIAL**

All **97** stocks in `pblab60.ini` are now decoded into `LabelStockCatalog` and offered as
geometry presets (20 exact A4, 39 exact US Letter, 36 continuous pin-fed, 2 defective A4
definitions kept as evidence and never offered). The absolute `5267` block (139.7 × 25.4 mm
cells, 6 rows × 1 column) is reconstructed exactly. What is still missing:

- the **content layouts** of the other legacy label windows (`w_label2_new`, the 1×7, 1×8 and
  2×7 variants, `dw_labelx2`, `dwr_label2x8`);
- printer-specific offsets and a physical calibration sheet.

The geometry is exact; placement on a real printer is unverified. See
`docs/PRINT-PARITY-REPORT.md`.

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

The Phase 4 shell gives every navigation item a localized accessible name and keeps the selected
page in the UI Automation tree. Clipboard paste, backspace, select-all, replacement typing,
mixed-script paste, caret position and language-switch preservation pass an automated probe
(10/10, `tools/ui-automation-probe.ps1`). Arabic IME composition, a full keyboard-only traversal
of every page, a Narrator/NVDA narration pass and high-contrast mode have not been executed.

## 12. Font licensing — **NOT AUDITED**

The PDF uses whatever Arabic font Edge resolves. Whether that font may be embedded/distributed
with the product has not been reviewed. A bundled, licensed Arabic font is the safe end state.

## 13. Remote delivery of the source — **RESOLVED (branch on origin)**

`git ls-remote` shows `refs/heads/work/dawatihub-modernization` at the local branch tip on
`origin`, and the branch has upstream tracking. Earlier attempts failed because no authenticated
session existed; that is historical, not the current state.

A verified Git bundle and exact push commands remain in `D:\DawatiForensics\working\handover\`
as a fallback. Nothing was force-pushed and no remote ref was rewritten.

The repository is **public**, so only synthetic fixtures and documentation are committed. Real
records, database files, exports, binaries and credentials remain outside Git.

## 14. Blend cannot load the .NET 10 WPF projects — **TOOLING LIMITATION**

Blend 18.12 (VS 2026) opens `DawatiHub.sln` but reports all seven projects `(unloaded)`; a XAML
file opens in the source editor only. `dotnet build`/`dotnet run` and UI Automation work, so this
does not block development or verification. It does mean there is no visual XAML designer on this
machine. See `docs/BLEND-WPF-VERIFICATION.md`. Not a reason to change framework.

## 15. Windows 10 host vs Windows 11 target — **RECORDED GAP**

The declared development target is Windows 11; the verification host is Windows 10 Pro 22H2
(build 19045) with VS 2026. Everything reported here was measured on that host. A Windows 11 run
has not been performed, so Windows 11 behaviour is **NOT TESTED** rather than assumed.

## 16. UI scaling and high contrast — **NOT TESTED**

The host runs at 125 %. Phase 4 layouts were captured at 1440 × 900, 1280 × 720 and 1920 × 1080
physical sizes on that host, but 100 % and 150 % sessions require a Windows sign-out and were not
performed. High-contrast mode is also untested. The UI uses scalable tokens and native WPF
controls, but that is an implementation property, not a measured pass.

## 17. Original print environment — **BLOCKED**

The legacy application is on another laptop; this machine has no legacy VM, path or credentials.
No original print preview, print job, `.psr`, `.prn` or scan has been acquired, so visual/physical
print parity cannot be measured. The acquisition protocol is in
`docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`; the parity matrix marks every original column
BLOCKED.

## 18. Recovered label fonts — **BLOCKED-OWNER**

`Monotype Koufi` and `MCS Arafat S_U normal.` are not installed on this machine. The HTML and DOCX
now carry the recovered font names, but exact glyph appearance and embedding/licensing need the
original fonts or an owner-approved substitute.

## 19. Label 3 two-up arrangement — **BLOCKED-OWNER**

`dw_labelx2` / `w_label3` has two compute objects side by side and `rows_per_detail=2`; the stock
and row/column arrangement are not recorded in the PBL. It is left out of the offered label designs
rather than approximated. The exact owner question is in `docs/PRINT-PARITY-MATRIX.md`.

## 20. Main-list PowerBuilder-unit scale - **STRONG INFERENCE, NOT CONFIRMED**

dwr_mainlist declares units=0 (PowerBuilder units), not 1/1000 inch. The implemented scale is
289.13 mm / 2679 design units = 0.107925 mm/unit, derived from the recovered design width and the
A4 landscape printable width. It makes every recovered font fit its object and is the only scale
tested that does. It is not stored in the PBL and has not been confirmed against an original
printout. See `docs/MAIN-FAMILY-LIST-REPLICATION.md` section 1.

## 21. Main-list visual/physical parity - **BLOCKED**

The fixed layout, 9/12 pagination, 5,001-record completeness and A4 page box pass automated tests.
No original dwr_mainlist preview, print or scan exists here, so visual parity, baselines, column
edges and printer offsets are **BLOCKED**, not passed.
