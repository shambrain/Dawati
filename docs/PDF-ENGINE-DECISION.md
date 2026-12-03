# PDF and document rendering decision (DawatiHub)

Status: **Accepted**, 2026-12-03.
Applies to: `DawatiHub.Documents`, `DawatiHub.Desktop` (preview), `DawatiHub.Migration export`.

## Problem

The application must produce A4, index, label, envelope and missing-number output that:

- stores a true physical page size in millimetres (A4 = 210 × 297 mm, landscape = 297 × 210 mm);
- keeps Arabic and mixed Arabic/English names as **logical Unicode text**, not pre-shaped glyphs;
- allows the name text to be selected, searched and copied from the PDF;
- produces an **editable** Word file with correct page setup, paragraph direction and run-level RTL;
- does not require the legacy runtime (PowerBuilder, SQL Anywhere 5, old ODBC drivers).

## Candidates evaluated

| Engine | Arabic logical text in PDF | Mixed-script control | Editable DOCX | Fit |
|---|---|---|---|---|
| QuestPDF (previous phase) | **Failed** the Arabic extraction check — extracted text did not match the stored logical string | limited | separate library needed | rejected |
| iText / PDFsharp | possible with manual shaping and bidi | manual work | none | rejected (licence and effort) |
| LaTeX | good shaping | needs XeLaTeX + bidi packages | none | rejected (runtime weight) |
| **HTML + CSS rendered by headless Microsoft Edge** | **Passed** — the PDF contains the logical Arabic string | browser bidi + `unicode-bidi: plaintext` per run | separate OpenXML path | **chosen** |
| Word/OpenXML only, print from Word | n/a | n/a | yes | print pipeline depends on Word install |

## Decision

1. One canonical document model (`DocumentModel`, `DocumentSection`, `DocumentBlock`).
2. **PDF:** `HtmlDocumentRenderer` produces XHTML with:
   - `@page { size: <w>mm <h>mm; margin: 0 }` and one `<section class="page">` per page with real mm padding;
   - `dir="rtl"` plus `unicode-bidi: plaintext` on every text run so mixed names keep their own direction;
   - no `U+202A..U+202E` embedding/override characters anywhere;
   - HTML escaping of all content.
   The HTML is printed by `EdgePdfExporter` with
   `msedge --headless=new --disable-gpu --no-pdf-header-footer --print-to-pdf=<out> <file>`.
3. **Preview:** the same HTML is shown in a WebView2 (`Microsoft.Web.WebView2` 1.0.4370.26) window, so preview and PDF cannot drift apart.
4. **DOCX:** `DocxDocumentRenderer` builds WordprocessingML from the same model with `BiDi`, `BiDiVisual`, `RightToLeftText`, `w:sz` page size and explicit orientation.
5. **No rasterisation:** names are never drawn to bitmaps in the normal path.

## Verified evidence

- Edge 158.0.4370.45 + WebView2 runtime 158.0.4370.45 installed; headless print produced a valid PDF (`%PDF` header, > 1 kB).
- `DocumentTests.Pdf_export_produces_a_real_pdf_when_Edge_is_available` renders and parses the produced file.
- `DocumentTests.Html_renderer_emits_true_RTL_page_geometry_and_logical_Arabic` asserts `dir="rtl"`, `size: 210mm 297mm`, `unicode-bidi: plaintext`, the logical Arabic string, and the absence of bidi control characters.
- `DocumentTests.Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size` opens the produced DOCX and asserts `BiDi`/`RightToLeftText`/`BiDiVisual` and `w:pgSz` 11906 × 16838 twips (A4).
- Real-data export: `DawatiHub.Migration export --report mainlist --format pdf` produced `main-list.pdf` (6 pages, 297 × 210 mm) from the imported live snapshot; the Arabic names render RTL with honourifics and are selectable in Edge.

## Consequences and limits

- Printing requires Microsoft Edge (Chromium) on the machine. It is present on Windows 10/11 by default and its version is recorded at run time. If Edge is missing, PDF export fails with a clear message; DOCX export still works.
- DOCX fidelity is verified structurally (OpenXML assertions) and visually in Word **by the owner** — Word is not installed on the build machine, so visual Word round-trip is **not yet tested**.
- Fonts: the PDF uses the fonts available to Edge. Arabic-capable system fonts are assumed; embedding depends on the browser's font handling and has not been licence-audited.
