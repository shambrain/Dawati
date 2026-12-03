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

> **Update 2026-12-03.** The defect is real but **mixed, not total**, and a working alternative
> was found on this machine. Full measurements: `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.
>
> - Edge main-list PDF: **69 / 120** glyph mappings to presentation forms, **29 / 120** to base
>   letters.
> - Edge label PDF: 25 / 25 stored names were **not findable in either reading order**.
> - Microsoft Word 2021 `DOCX → PDF`: **53 / 53** mappings to base letters, **0** presentation
>   forms, A4 landscape preserved; extraction order is visual (19/19 names found reversed,
>   0/19 logical). It requires desktop Word and has **not** been adopted.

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

At the time of the original decision no available engine produced both correct Arabic shaping
**and** a logical text layer: QuestPDF failed the extraction check outright, PDFsharp/iText
require a commercial shaping add-on, and LaTeX needs a full TeX distribution.

**That premise has since changed.** Microsoft Word 2021 is installed on this machine, and its
`DOCX → PDF` export was measured on 2026-12-03 to map 53/53 Arabic glyphs to base letters with
0 presentation forms, while keeping A4 landscape. It was **not adopted** in this phase because it
requires a licensed desktop Word installation and out-of-process COM automation on every machine,
and because the phase is evidence closure rather than redesign. The current PDF therefore remains
the Edge **print master**, and the **DOCX / HTML exports remain the text-faithful artifacts**
(both store the exact logical Unicode string).

### Follow-up options (owner decision required)

1. Accept the limitation: Edge PDF for printing, DOCX/HTML for searching and editing.
2. Adopt Word `DOCX → PDF` as an optional text-faithful backend when Word is installed, with the
   Edge path as fallback. Measured to pass the character test; not yet adopted.
3. Add a text-faithful PDF writer (HarfBuzz shaping + cluster-level `ToUnicode`) — a real
   project, not a tweak.
4. Add LibreOffice (portable) as a second PDF backend and measure its text layer. Not installed
   on this machine, so **NOT TESTED**.

## Consequences and limits

- Printing requires Microsoft Edge (Chromium) on the machine. It is present on Windows 10/11 by default and its version is recorded at run time. If Edge is missing, PDF export fails with a clear message; DOCX export still works.
- DOCX fidelity is verified structurally (OpenXML assertions) and by opening/exporting it with Word 2021 without repair. The **owner's visual review in Word is still pending**.
- The Edge PDF text layer is defective (see above). The Word path is measured but not adopted.
- Fonts: the PDF uses the fonts available to Edge. Arabic-capable system fonts are assumed; embedding depends on the browser's font handling and has not been licence-audited.

## Phase 5 status — 2026-12-03

**Still FAIL. No new PDF backend was adopted.**

- The failing regression test remains; the Edge `/ToUnicode` defect is unchanged.
- The recovered label fonts are now carried into the HTML and DOCX label cells (Monotype Koufi,
  MCS Arafat, Simplified Arabic), but that improves visual font selection only. It does not make the
  PDF text layer logical.
- Candidate evaluation for a replacement:
  - **HarfBuzzSharp 15.0.0** is available on NuGet and can shape glyph clusters. It is not a PDF
    writer; a cluster-level `/ToUnicode` writer would still have to be built.
  - An **`/ActualText` layer** over shaped glyphs is a possible direction, but it has not been
    implemented or measured, and it must be tested with more than one extractor and a real
    copy/search operation.
  - **Word DOCX → PDF** still produces base letters but extraction order is visual; it is not
    accepted as the final text-faithful backend.
  - **LibreOffice** is not installed, so that comparison remains NOT TESTED.
- Acceptance criterion 7 in `docs/PHASE-5-PRINT-REPLICATION-REPORT.md` is therefore **FAIL**, not
  partial or passed. Do not mark it complete because the page looks correct.
