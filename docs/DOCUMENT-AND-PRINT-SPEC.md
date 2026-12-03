# Document, A4, labels, envelopes, PDF and Word specification

## 1. Output goals

Dawati must preserve the legacy outputs still used by the business and make them reliable on modern printers and operating systems. It must support:

- A4 main lists and indexes where the original template uses A4.
- Existing label variants and custom label stock.
- Envelope output.
- Print preview and zoom.
- **Editable `.docx` Word documents** and **final `.pdf` files** as separate, clearly labelled export actions.

The exact report names and object evidence are in `LEGACY-OBJECT-CATALOG.md`; the exact old paper/margin/font settings must be extracted from each DataWindow before finalizing templates.

## 2. One layout model; two exporters

Create a canonical document model describing data, page geometry, text runs, direction, style, columns, rows, label sizes, margins, headers/footers and page breaks. Then use separate exporters:

1. **DOCX exporter:** generates real WordprocessingML with editable paragraphs, text runs, tables, headers/footers, page size/orientation and styles. Set paragraph-level bidi direction for RTL paragraphs and run-level RTL/complex-script properties where needed. Do not output a full-page screenshot.
2. **PDF exporter:** renders text/vector output with embedded/subset fonts when licensing permits. The selected engine must pass Arabic BiDi, shaping and mixed-script tests. A browser-backed HTML/CSS renderer is a candidate; any PDF library must be tested before selection. Do not use a library merely because its API is convenient.

The two outputs should be visually consistent but should not be assumed pixel-identical. Create separate golden tests and measured layout tolerances for each renderer.

## 3. A4 geometry and physical units

- A4 page: **210 mm × 297 mm**.
- Use millimetres or points in the document model, never ambiguous UI pixels.
- Explicit page orientation, top/right/bottom/left margins, header/footer distance, gutter, columns and printable boundary.
- Keep exact label-stock measurements separate from the underlying A4 paper sheet size.
- Respect printer hardware non-printable margins and per-printer calibration offsets; show them in preview where possible.
- Provide a 100% calibration mode and warn users not to use “Fit to page” for physical label stock unless they intentionally choose scaling.
- Each template must store a version and a stable ID. Template edits should create a new version or be restorable.

## 4. Legacy presets to recover

Inspect each `.srd` / `.dwo` report, `pblab60.ini`, window code and menu code. Reconstruct and document:

- Main list (`dwr_mainlist`, `w_mainlist`).
- Index (`dwr_index`, `w_index`).
- Label 1 / 2 / 3 (`dwr_label1`, `dwr_label2`, `w_label1`, `w_label2`, `w_label3`).
- New/alternate label (`dwr_label2_new`, `w_label2_new`).
- Multi-column / grid label layouts (`w_label2x7`, `w_label1x8`, `w_label1x7`; related DataWindow resources include `dwr_label2x8`, `dwr_label1x7`, `dw_label2x7`, `dw_labelx2`).
- Envelope (`dwr_envelope1`, `w_envelope1`).
- Missing serial number list (`dw_missing_sno`, `w_missing_no_list`).
- Any ancestor/alternate print flow (`w_print_anc`, `m_prn_anc`).

Names above are source-object names, not final customer-facing labels. Preserve old template variants until the operator confirms which are still used.

## 5. Arabic, BiDi and font correctness

Test strings as entered (logical order) and after reading the PDF/DOCX back:

- Arabic-only names with and without diacritics.
- English-only names.
- Mixed names: `محمد Abdullah 12345`.
- Labels containing a title, name and a number.
- Date and serial values adjacent to Arabic text.
- Brackets, slashes, colons, commas, hyphens and parentheses at run boundaries.
- Long names, multi-line wrapping, punctuation at line ends and font fallback.
- Arabic-Indic and Latin digits.

The underlying stored text must remain logical Unicode. A PDF text extraction check should return the intended logical content, not merely the visible glyph order. Verify that copied text from PDF is sensible. Verify DOCX run/paragraph direction properties and inspect output in Microsoft Word; do a second interoperability check in LibreOffice if supported.

Do not assume `FlowDirection.RightToLeft` on a parent control solves per-run BiDi. Do not manually reverse Arabic characters or strings. Avoid unsupported legacy MCS fonts in the shipping app. Candidate font families must pass glyph-coverage, screen and print tests and license checks.

## 6. DOCX-specific requirements

- Keep text editable. Each name and field should remain selectable/searchable text.
- Set A4 dimensions, orientation, margins, section settings and repeatable header/footer content.
- Use proper paragraph direction and RTL run properties, plus complex-script font settings for Arabic.
- Ensure table visual column order matches Arabic/English mode; don't merely right-align LTR tables.
- Apply styles rather than one-off formatting to every run.
- Preserve rows together when useful; avoid splitting a label or recipient across pages.
- Add a document title and optional date/collection label only if confirmed by the existing business process.
- Provide an option to save an editable copy and a separate “final PDF” output.

## 7. PDF-specific requirements

- Text remains selectable/searchable; lines, borders and tables are vector where possible.
- Embed fonts or subsets where license permits; record font metadata in the release.
- Verify document metadata does not expose private paths, credentials or unnecessary personal data.
- Use a stable file name generated from user-confirmed content, not internal record IDs alone.
- Detect empty output, clipped text, overflow, missing glyphs and unexpected page count before saving.

## 8. Print UX

A novice operator should not have to understand DPI, PostScript or printer drivers. Present:

- A clear template name and thumbnail/preview.
- Paper size, orientation and label stock in plain language.
- A safe “print one calibration sheet” path for labels/envelopes.
- 100% size indicator and a warning when printer scaling is enabled.
- Page count and visible clipped/overflow warning.
- A distinct button to save PDF, another to save editable Word, and another to print.
- A clear confirmation of where the exported file was saved.

## 9. Required golden tests

For each report preset, keep deterministic synthetic data fixtures and baseline images/PDFs/DOCXs. Tests must compare:

- Page size, orientation, margins and count.
- Label cell width/height, row/column spacing and coordinates.
- Text content extraction and order.
- RTL shaping, digits, punctuation, glyph coverage and font fallback.
- Overflow/wrapping, clipping, line breaks and page breaks.
- Editable DOCX structure and a Word/LibreOffice round-trip render where feasible.

A passing PDF file-size assertion is not a document-quality test. Visual and text checks are both required.
