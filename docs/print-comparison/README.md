# Original-vs-new print comparison package

**Status: BLOCKED on the original side.** No original PowerBuilder print sample exists on this
machine. This package defines exactly what must be compared, supplies the *new* side's measured
values, and records why no cell may be marked as matching yet.

It is deliberately a package rather than a claim: the comparison matrix has a real column for
the original output, and that column is empty until an original artifact is produced.

## 1. What would count as an original reference

Any one of these, per report, produced by the legacy application itself:

| Form | Why it is acceptable |
|---|---|
| A printed and scanned page (300 dpi+) | Direct evidence of physical output |
| PowerBuilder "Save As → PDF" or `FileSaveAs` of a DataWindow | Vector original, measurable |
| A `.psr` print spool file | PowerBuilder's own print representation |
| A `.prn` / PostScript capture from the legacy printer driver | Device-level original |
| A screenshot of the legacy **print preview** at 100 % | Weaker: proves layout, not paper |

A photograph of a screen, or a description from memory, is **not** sufficient for a geometry
comparison and would only support a qualitative note.

## 2. How to obtain it without risking the originals

1. Work only in the disposable VM lab with snapshots and no production network.
2. Use a **copy** of the legacy database; never open an original `.DB` writable.
3. In the legacy application, select a small known set of families, then print or save each of:
   main list, index, one label sheet, one envelope, and the missing-number report.
4. Record the exact legacy build (root PBL SHA-256
   `CBAAC3581032A03E5FDD3CAFE146D5A5BF15037101CFD686FA7D234DFDCD9E32`), the printer driver,
   the paper selected in the driver, and the date.
5. Export the artifacts to the forensics area, hash them, and register them in the manifest
   below. Keep them out of Git if they contain real names.

The VM lab path used by earlier phases (`C:\Users\shambrain\...`) is absent on this machine and
the guest credentials are unknown, so step 1 is currently the blocker, not the comparison method.

## 3. Comparison procedure (once the original exists)

For each report:

1. **Page box** — read `/MediaBox` from both PDFs (or measure the scan at its DPI) and convert to
   millimetres. Tolerance: 0.5 mm.
2. **Margins** — measure the distance from the paper edge to the first and last ink on a text
   line, and to the header/footer rules. Compare against the recovered `L / R / T / B` values in
   1/1000 inch. Tolerance: 0.5 mm.
3. **Pagination** — main list must be one page per family; the 5267 label sheet must be six cells
   per page, one column.
4. **Column positions** — measure the x-origin of each column on the main list and index and
   compare with the recovered `x`/`width` values in `docs/PB-DATAWINDOW-SPEC.json`.
5. **Fonts** — record the legacy font face, height, weight and charset per object (recovered:
   `Arial (Arabic)` charset 178 on the envelope; `Monotype Koufi` on `dwr_label1`). Compare
   visually; do not substitute a modern font and call it a match.
6. **Content** — the printed line for labels and envelopes must be
   `trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)`, with five literal spaces.
7. **Text layer** — extract text from both PDFs with at least two independent readers and check
   that the stored logical Arabic string is recoverable. See
   `docs/PDF-TEXT-LAYER-DIAGNOSIS.md` for the method and for the current defect.

Record the result per cell as **PASS / FAIL / BLOCKED / NOT TESTED**, never as a single overall
"looks the same".

## 4. Files in this package

| File | Contents |
|---|---|
| `README.md` | This procedure and the blocker |
| `comparison-matrix.md` | The side-by-side matrix: new side measured, original side empty |
| `artifact-manifest.csv` | The new artifacts with size and SHA-256, plus empty slots for originals |

The new artifacts themselves live outside Git in
`D:\DawatiForensics\working\pdf-diagnosis\` and `D:\DawatiForensics\working\exports\`.
