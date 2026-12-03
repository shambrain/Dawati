# Forensic tools (non-shipping)

These console projects and scripts read legacy evidence or measure produced output. They are
**not** part of `DawatiHub.sln` and must never be referenced by the shipped application.

Every tool is read-only towards its inputs: `PblInventory` opens the library with
`FileAccess.Read`, and the others only read files that `PblInventory` or the application produced.
`ObjectDisposition` only writes its own output CSV.

| Tool | Purpose |
|---|---|
| `PblInventory` | read-only PowerBuilder 6 `.pbl` reader (297 objects) |
| `DwSpec` | `.srd` DataWindow print specification → JSON |
| `ObjectDisposition` | inventory + rules → 297-row disposition; fails on a gap |
| `PdfDiagnostics` | structural `/ToUnicode`, font and page inspection |
| `PdfExtract` | independent PdfPig text extraction |
| `ui-automation-probe.ps1` | drive the WPF text fields through Windows UI Automation |
| `word-roundtrip.ps1` | PDF import and DOCX → PDF through Word COM |
| `word-pdf-extract.ps1` | PDF → text through Word |
| `word-docx-to-pdf.ps1` | DOCX → PDF through Word |

## PblInventory

Extracts the entries of a PowerBuilder 6 `.pbl` library and its data-page chains.

```powershell
dotnet run --project tools\PblInventory -- <library.pbl> <output-directory> --name <label>
```

Output:

| File | Contents |
|---|---|
| `inventory.csv` | one row per object: index, name, extension, type code, declared size, page chain, page count, payload bytes, SHA-256, text SHA-256, source/binary, ambiguity flag |
| `inventory.json` | library-level summary (size, SHA-256, counts, payload total) |
| `objects/` | one file per object; source objects are CP1256 decoded to UTF-8, compiled objects are copied verbatim |

The layout was derived from the sealed `MARRIAGE.PBL` and verified against the documented
totals: root 103 entries / 560,684 bytes, backup 91 / 529,593, newmariiage 103 / 560,682 —
297 objects, 147 source-form, matching the earlier extraction exactly.

**Never commit `objects/`**: `marriage.sra` contains the legacy database credential.

## DwSpec

Reads exported `.srd` DataWindow source and writes a normalised JSON print specification.

```powershell
dotnet run --project tools\DwSpec -- <objects-directory> <output.json>
```

Recorded per DataWindow: units, orientation, paper code, the four print margins, band heights,
group/newpage rule, table columns and every object's band, geometry, font and expression.

Set `DAWATI_DWSPEC_DEBUG=1` to dump the top-level block structure while diagnosing a parse.

## ObjectDisposition

Joins `docs/PB-OBJECT-INVENTORY.csv` with `disposition-rules.csv` and writes the per-object
disposition. It exits non-zero if an inventory row has no rule or a rule matches no row, which is
the completeness proof for the 297-object accounting.

```powershell
dotnet run --project tools\ObjectDisposition -- `
  docs\PB-OBJECT-INVENTORY.csv tools\ObjectDisposition\disposition-rules.csv `
  docs\PB-OBJECT-DISPOSITION.csv
```

## PdfDiagnostics

Reads a PDF's font dictionaries and `/ToUnicode` CMaps and counts mappings to base Arabic versus
presentation forms. No third-party dependency, so its result does not depend on the producer.

```powershell
dotnet run --project tools\PdfDiagnostics -- <file.pdf> [output.json]
```

## PdfExtract

Extracts page text with PdfPig 0.1.16 — the independent second reader. It prints code points, not
text, so it can be run on documents containing real names.

```powershell
dotnet run --project tools\PdfExtract -- <file.pdf> [--expect <text>] [--json out.json] [--text-out out.txt]
```

## UI Automation probe

Drives an already-running `DawatiHub.exe` through Windows UI Automation: tab selection, clipboard
paste, backspace, select-all, replacement typing, mixed-script paste and caret offsets. It writes
lengths/booleans only.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\ui-automation-probe.ps1 `
  -ResultPath D:\DawatiForensics\working\ui-evidence\ui-automation-probe.json
```

## Word scripts

`word-roundtrip.ps1` imports a PDF into Word (saved as `.docx`) and exports a `.docx` to PDF.
`word-pdf-extract.ps1` and `word-docx-to-pdf.ps1` are the single-purpose versions. They use COM
automation with `Visible=$false` and `DisplayAlerts=0`, and always close the document and quit
Word in `finally`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\word-roundtrip.ps1 `
  -PdfIn diag-labels.pdf -DocxOut pdf-import.docx `
  -DocxIn diag-index.docx -PdfOut word-index.pdf
```
