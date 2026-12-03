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
| **HTML + CSS rendered by headless Microsoft Edge** | **Not met** — measured: the text layer maps shaped glyphs to Arabic presentation forms (U+FB50..U+FEFE), so copy/search returns `ﺍﻟﺴﻴﺪ`-style characters instead of `السيد` (see below) | browser bidi + `unicode-bidi: plaintext` per run | separate OpenXML path | **chosen for print fidelity, with a documented text-layer defect** |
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
- `DocumentTests.Pdf_page_box_is_exactly_A4_in_points` reads the real `/MediaBox` of the produced PDF and asserts 595.28 × 841.89 pt (210 × 297 mm), i.e. not Letter and not a screen size.
- `DocumentTests.Html_renderer_emits_true_RTL_page_geometry_and_logical_Arabic` asserts `dir="rtl"`, `size: 210mm 297mm`, `unicode-bidi: plaintext`, the logical Arabic string, and the absence of bidi control characters.
- `DocumentTests.Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size` opens the produced DOCX and asserts `BiDi`/`RightToLeftText`/`BiDiVisual`, `w:pgSz` 11906 × 16838 twips (A4) **and the exact logical Arabic string** in the body text — the DOCX is the text-faithful artifact.
- Real-data export: `DawatiHub.Migration export --report mainlist --format pdf` produced `main-list.pdf` (6 pages, 297 × 210 mm) from the imported live snapshot; the Arabic names render RTL with honourifics (visual check screenshot `D:\DawatiForensics\working\ui-evidence\pdf-main-list.png`).

## Measured limitation — Arabic PDF text layer

The PDF looks correct but its text layer is **not text-faithful**. Inspecting the `/ToUnicode` CMap of a PDF produced by Edge 158 gives:

```
18 beginbfchar
<0003> <0020>
<0909> <0623>
<090D> <0627>
<0926> <0645>
<0E2D> <FEA4>     <- ARABIC LETTER HAH MEDIAL FORM
<0E32> <FEB4>     <- ARABIC LETTER SEEN MEDIAL FORM
<08EE> <FEDF>     <- ARABIC LETTER LAM MEDIAL FORM
...
```

Chromium shapes Arabic with HarfBuzz and then reverse-maps each shaped glyph through the font's
legacy Arabic presentation-form coverage. Consequences:

- the page renders correctly and the text can be selected;
- copying yields presentation forms (`\uFExx`), not the stored `\u06xx` letters;
- searching a stored name inside the PDF does not match;
- text extraction by a third-party tool is not byte-comparable to the source string.

This is pinned by `DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation`
so that any future renderer improvement is noticed rather than silently masked.

### Why it is still the print path

No alternative available on this machine produced both correct Arabic shaping **and** a logical
text layer: QuestPDF failed the extraction check outright, PDFsharp/iText require a commercial
shaping add-on, LaTeX needs a full TeX distribution, and Word/LibreOffice are not installed.
The PDF is therefore treated as the **print master**, and the **DOCX / HTML exports are the
text-faithful artifacts** (both store the exact logical Unicode string).

### Follow-up options (owner decision required)

1. Accept the limitation: PDF for printing, DOCX/HTML for searching and editing.
2. Add a text-faithful PDF writer (HarfBuzz shaping + cluster-level `ToUnicode`) — a real
   project, not a tweak.
3. Add LibreOffice (portable) as a second PDF backend and measure its text layer.

## Consequences and limits

- Printing requires Microsoft Edge (Chromium) on the machine. It is present on Windows 10/11 by default and its version is recorded at run time. If Edge is missing, PDF export fails with a clear message; DOCX export still works.
- DOCX fidelity is verified structurally (OpenXML assertions) and visually in Word **by the owner** — Word is not installed on the build machine, so visual Word round-trip is **not yet tested**.
- Fonts: the PDF uses the fonts available to Edge. Arabic-capable system fonts are assumed; embedding depends on the browser's font handling and has not been licence-audited.
