# PDF text layer — Unicode diagnosis

**Date measured:** 2026-12-03.
**Applies to:** `DawatiHub.Documents.EdgePdfExporter` (Edge/Chromium print-to-PDF) and the
alternative `DOCX → PDF` path through Microsoft Word.
**Method:** three independent readers of the *produced PDF file*, not of the HTML that fed it.
No legacy binary was executed; the input documents came from the current build.

---

## 1. Why this measurement exists

A PDF can look perfect and still be text-broken. Shaping Arabic into glyphs is a *rendering*
step; a faithful document must also record, for every glyph, which logical Unicode character it
came from. That record is the `/ToUnicode` CMap. If it points at Arabic **presentation forms**
(U+FB50..U+FDFF, U+FE70..U+FEFF) instead of the **base letters** (U+0600..U+06FF) that are
stored in the database, then copying and searching the PDF returns characters that are not the
stored name.

"HarfBuzz shaped it correctly" is therefore not evidence. The only evidence is what a reader
gets back out of the file.

## 2. The three extractors

| # | Reader | What it reads | Independence |
|---|---|---|---|
| 1 | `tools/PdfDiagnostics` (own code, no dependencies) | Font dictionaries, `/ToUnicode` CMap streams, mapping counts per block | Direct structural read of the file format |
| 2 | `tools/PdfExtract` (PdfPig 0.1.16) | Page text as a general-purpose PDF library returns it | Third-party library, unrelated to the producer |
| 3 | Microsoft Word 2021 (16.0.15601.20142), COM automation | PDF import (reflow) and DOCX → PDF export | A different vendor's PDF implementation |

Inputs (regenerated on 2026-12-03 from the current build, real imported snapshot):

| Artifact | Command |
|---|---|
| `diag-mainlist.pdf` | `DawatiHub.Migration export --report mainlist --format pdf` |
| `diag-labels.pdf` | `DawatiHub.Migration export --report labels --format pdf` |
| `diag-index.docx` | `DawatiHub.Migration export --report index --format docx` |
| `diag-labels.docx` | `DawatiHub.Migration export --report labels --format docx` |
| `word-index.pdf` | Word: open `diag-index.docx`, `ExportAsFixedFormat(…, wdFormatPDF)` |
| `pdf-import.docx` | Word: open `diag-labels.pdf`, save as `.docx` |

Raw tool output (JSON) is kept outside Git in `D:\DawatiForensics\working\pdf-diagnosis\`.
Only counts and code points are quoted here; no name is reproduced.

## 3. Result A — the Edge PDF is defective, and how badly

`tools/PdfDiagnostics` on `diag-mainlist.pdf`:

```
producer        Skia/PDF m158
pages           6
font                             type         tounicode   maps  base present ascii
AAAAAA+SegoeUI-Bold              Type0        yes           28     6      15     6
BAAAAA+SegoeUI                   Type0        yes           86    19      52    15
CAAAAA+SegoeUI-Semibold          Type0        yes            6     4       2     0
mappings        120
base Arabic     29
presentation    69
verdict         DEFECTIVE: glyphs map to Arabic presentation forms
```

**The defect is mixed, not total.** Of 120 glyph→Unicode mappings, 69 point at presentation
forms and 29 at base letters. Earlier notes described this as "presentation forms"; the measured
truth is that *most* shaped glyphs map to presentation forms while some map to base letters.

`tools/PdfExtract` (PdfPig) on `diag-labels.pdf`:

```
pages           13
characters      2691
base Arabic     530
presentation    1741
ASCII           420
replacement     0
first 40        U+0645 U+FEAE U+FE98 U+FEA4 U+FEE4 U+FEDF U+0627 U+0020 U+FEAA U+FEB7 ...
verdict         MIXED: extraction returns both base letters and presentation forms
```

### The user-visible consequence, measured

25 distinct names of ≥ 10 characters were taken from `diag-labels.docx` (which stores the exact
logical strings) and searched in the PdfPig text of `diag-labels.pdf`:

| Search form | Matches |
|---|---|
| Logical string as stored | **0 / 25** |
| Reversed string (visual order) | **0 / 25** |
| Not found at all | **25 / 25** |

So a stored name **cannot be found in the Edge PDF's text layer**, in either reading order.
This is the precise, reproducible statement behind "Arabic PDF text is not searchable".

## 4. Result B — Word's PDF import recovers base letters

Word opened `diag-labels.pdf` and was saved as `.docx`. Inspecting `word/document.xml`:

```
characters      2523
base Arabic     2140
presentation    11
ASCII           372
replacement     0
first run       U+0628 U+0627 U+0633 U+0645 ...   (base letters, logical order)
```

Word **normalises presentation forms back to base letters** on import. Two consequences:

- the same file that fails in a plain extractor becomes largely usable when opened in Word;
- this is *consumer-side repair*, not a property of the PDF. It does not make the Edge PDF
  correct, and it cannot be relied on for search inside a PDF viewer.
- Word's reflow also changed pagination (13 PDF pages → 21 Word pages), so PDF import is not a
  layout-preserving round trip.

## 5. Result C — Word's DOCX → PDF export has a correct character layer

`tools/PdfDiagnostics` on `word-index.pdf` (produced by Word from `diag-index.docx`):

```
producer        Microsoft Word 2021
pages           30
/MediaBox       [ 0 0 841.92 595.32 ]   = 297.01 x 210.00 mm (A4 landscape)
font                             type         tounicode   maps  base present ascii
ArialMT                          Type0        yes           69    53       0    16
mappings        69
base Arabic     53
presentation    0
verdict         CORRECT: glyphs map to base Arabic letters
```

`tools/PdfExtract` (PdfPig) on the same file:

```
pages           30
characters      20063
base Arabic     9854
presentation    0
replacement     0
verdict         CORRECT: extraction returns base Arabic letters
```

**Zero presentation forms.** The page box stays A4 landscape (841.92 × 595.32 pt), i.e. Word
preserved the document's physical page setup.

### The remaining caveat: reading order is visual

19 sample names from `diag-index.docx` were searched in the PdfPig text of `word-index.pdf`:

| Search form | Matches |
|---|---|
| Logical string as stored | **0 / 19** |
| Reversed string (visual order) | **19 / 19** |
| Not found at all | **0 / 19** |

Word writes glyphs in visual order with **correct base characters**. A naive extractor returns
them reversed; a bidi-aware reader reconstructs the logical string. This is the normal situation
for RTL PDFs and is very different from the Edge defect, where the *characters themselves* are
wrong and nothing is found in either order.

## 6. Side-by-side verdict

| Property | Edge print-to-PDF (current) | Word DOCX → PDF (measured alternative) |
|---|---|---|
| Page geometry | A4 within 0.11 mm | A4 within 0.01 mm |
| Glyphs map to base Arabic | partly (29/120 mappings) | **yes (53/53, 0 presentation forms)** |
| Glyphs map to presentation forms | **yes (69/120)** | **no** |
| Stored name findable by extractor | **no (0/25, either order)** | yes in visual order (19/19) |
| Extra runtime requirement | Edge (present on Windows 10/11) | desktop Microsoft Word + COM automation |
| Searchable in a bidi-aware reader | **no** | expected yes, **not verified in a viewer** |

## 7. What this changes — and what it does not

- The earlier statement "no available engine produced both correct shaping and a logical text
  layer" is **now falsified**: Word's DOCX → PDF export does both, on this machine.
- The current Edge exporter is **not** replaced in this phase. The failing implementation and
  its regression test
  (`DocumentTests.Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation`)
  stay in place as the evidence of the defect.
- Adopting Word as a PDF backend is a product decision with real costs: it requires a desktop
  Word installation, out-of-process COM automation, a licence on every machine, and a fallback
  when Word is absent. It is recorded as an **owner decision**, not made silently.
- **Not tested:** copy/search behaviour inside an actual PDF viewer (Acrobat, Edge's own viewer,
  a browser), and any HarfBuzz-based writer of our own. No such writer exists in this project;
  HarfBuzzSharp 15.0.0 is available on NuGet, but a cluster-level `/ToUnicode` writer is new
  development, not evidence closure.

## 8. Reproduce

```powershell
$env:PATH = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:PATH"
$out = 'D:\DawatiForensics\working\pdf-diagnosis'
$db  = 'D:\DawatiForensics\working\evidence-db\dawati.db'

dotnet run --project src\DawatiHub.Migration -- export --database $db --report labels   --format pdf  --out "$out\diag-labels.pdf"
dotnet run --project src\DawatiHub.Migration -- export --database $db --report index    --format docx --out "$out\diag-index.docx"
dotnet run --project src\DawatiHub.Migration -- export --database $db --report mainlist --format pdf  --out "$out\diag-mainlist.pdf"

dotnet run --project tools\PdfDiagnostics -- "$out\diag-mainlist.pdf" "$out\diag-mainlist.json"
dotnet run --project tools\PdfExtract     -- "$out\diag-labels.pdf"   --json "$out\diag-labels-pdfpig.json"

powershell -NoProfile -ExecutionPolicy Bypass -File tools\word-roundtrip.ps1 `
    -PdfIn "$out\diag-labels.pdf" -DocxOut "$out\pdf-import.docx" `
    -DocxIn "$out\diag-index.docx" -PdfOut "$out\word-index.pdf"

dotnet run --project tools\PdfDiagnostics -- "$out\word-index.pdf" "$out\word-index.json"
dotnet run --project tools\PdfExtract     -- "$out\word-index.pdf" --json "$out\word-index-pdfpig.json"
```
