# Test and evidence record (DawatiHub)

Recorded 2026-12-03 on the operator's Windows 10 Pro 19045 machine, 64-bit, no administrator
rights. Everything below was executed, not inferred. Where something was not executed it says
**NOT TESTED**.

## Environment

| Item | Value |
|---|---|
| .NET SDK | 10.0.404 (`C:\Users\User\AppData\Local\Microsoft\dotnet`) |
| Target frameworks | `net10.0` (libraries), `net10.0-windows` (desktop) |
| SQLite provider | `Microsoft.Data.Sqlite` 10.0.15 |
| WordprocessingML | `DocumentFormat.OpenXml` 3.5.1 |
| WebView2 | `Microsoft.Web.WebView2` 1.0.4370.26 |
| Test framework | xUnit 2.9.3 + `Microsoft.NET.Test.Sdk` 18.12.0 |
| PDF engine | Microsoft Edge 158.0.4370.45 (headless `--print-to-pdf`) |
| Legacy engine (read-only use) | SQL Anywhere 5.5.03 Build #1666, 32-bit ODBC `wod50t.dll` |

## Build

```
dotnet build DawatiHub.sln
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

The current tree was cloned from the local repository into a clean temporary directory at commit
`301919a` and built and tested there: `Build succeeded, 0 warnings, 0 errors`, and `73/73` tests
passed. This proves the committed tree is self-contained and that nothing required is untracked.
The handover bundle was regenerated at the same commit and cloned and tested separately
(`73/73`).

## Automated tests

```
dotnet test DawatiHub.sln
Passed!  - Failed: 0, Passed: 73, Skipped: 0, Total: 73
```

73 test cases, all passing, no skips, ~3 s. They run against synthetic fixtures and temporary
files only — no real record is used by the suite.

Test methods by class: `DomainTests` 15 (several are theories, e.g. 15 direction cases),
`StoreTests` 16, `ImporterTests` 5, `DocumentTests` 21.

### What the suite proves

**Domain (`DomainTests`, 15 methods)**
- Arabic search folding for alef/hamza, ta marbuta, alef maqsura, diacritics, tatweel; Latin and
  mixed text untouched; source string never mutated.
- `ComposeFullName` reproduces `trim(name_1) + " " + … + trim(name_5)` exactly, including
  interior double spaces when a middle part is empty.
- `ComposePrintLine` keeps the **five literal spaces** before the honourific suffix.
- `CompareFullName` reports a mismatch without choosing a winner.
- Serial validation: `0`, `-1`, `NaN` rejected; `1.5` rejected as non-integral; positive whole
  accepted.
- Numbering diagnostics report interior gaps, duplicates, a trailing gap caused by duplicates,
  and non-positive/non-integral values without looping.
- Renumber plan is deterministic `1..N` in current serial order.
- `FormatSerial` has no trailing `.0`.
- `DetectDirection` implements UAX#9 P2/P3 over 15 cases (Arabic, Latin, mixed, digits-only,
  date, parenthesised Arabic-Indic digits, tatweel, empty) and never mutates the input.

**Store (`StoreTests`, 15)**
- Category/family/name round trip with exact Arabic strings (including trailing spaces).
- Duplicate category code, duplicate family code in one category, duplicate `full_name` in one
  family rejected; the same `full_name` in another family allowed (matches the legacy PK).
- Family archive refused while names exist and never cascades; succeeds after names archived.
- Category archive keeps every family and name row.
- Family selection selects exactly that family; range selection inclusive and category-scoped.
- Renumber preview → apply → undo restores the exact previous serials; stale undo refused.
- Search matches through the normalised key but returns the original text.
- Audit records operations without storing record contents.
- `integrity_check` passes on a new database.
- Backup is checksummed, verified and restorable; backup list detects a mismatching checksum.

**Importer (`ImporterTests`, 5)**
- CSV parser handles `dbunload` double-quote quoting, escaped quotes, embedded commas and
  backslash escapes, and preserves spaces inside quotes.
- Import preserves exact strings, dates and the `mark` flag and stages every source row.
- Import is idempotent: second run inserts 0 rows, skips all, totals unchanged.
- Legacy date parser accepts the unload form and ISO dates.
- The `import.complete` audit entry records counts and no names.

**Documents (`DocumentTests`, 19)**
- HTML contains `dir="rtl"`, `unicode-bidi: plaintext`, physical mm page size, the logical
  Arabic string and no bidi control characters; content is HTML-escaped.
- A landscape page is emitted as `size: 297mm 210mm` with the recovered
  `padding:2.44mm 2.79mm 2.44mm 5.08mm` (top / right / bottom / left).
- `Legacy_report_margins_keep_the_recovered_left_right_top_bottom_order` pins all three legacy
  page setups against the recovered L/R/T/B values, so the earlier transposition cannot return.
- DOCX contains `BiDi`, `BiDiVisual`, `RightToLeftText`, `w:pgSz` 11906 × 16838 twips (A4), the
  exact logical Arabic string, and a landscape section for the main list.
- Main list has one page per selected family and is explicit when nothing is selected.
- Missing-number report lists interior gaps and a trailing gap caused by duplicates.
- Label report uses the exact 5267 geometry (139.7 × 25.4 mm, 6 rows × 1 column) and is anchored
  to the physical page edge so Arabic and English print at the same position.
- Label and envelope reports emit the legacy single print line
  `trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)`, including the five literal
  spaces, instead of splitting the trailing honorific onto a second line.
- The 5267 label sheet paginates six cells per page (7 selected names → 6 + 1).
- All **97** legacy label stocks decode from `pblab60.ini` (20 exact A4, 39 exact Letter,
  36 continuous, 2 defective A4); every preset fits its declared sheet; the two defective stocks
  are never offered; the 5267 stock's own 4 × 20 grid and the legacy 6 × 1 block are both kept.
- The real PDF is produced by Edge, starts with `%PDF`, and its `/MediaBox` is within 1.5 pt of
  595.28 × 841.89 pt (= 210 × 297 mm), i.e. a true A4 page and not Letter.
- The PDF text layer is measured and found to use Arabic presentation forms — a documented
  limitation pinned by a test so an improvement is noticed (`docs/PDF-ENGINE-DECISION.md`).

## Real-data migration

Source: sealed, read-only copy of `MARRIAGE.DB`
(`v10-5414912-ccc0602dcb4b.DB`, SHA-256 `ccc0602d…d123`), unloaded with `dbunload` to UTF-8 CSV.

```
DawatiHub.Migration import  --catg catg.csv --subcatg subcatg.csv --name name.csv …
  source rows        categories=4 families=797 names=14342
  inserted           categories=4 families=797 names=14342
  integrity          OK (integrity_check=ok; foreign_key_violations=0)

DawatiHub.Migration import  (second run)
  inserted           categories=0 families=0 names=0
  skipped            families=797 names=14342

DawatiHub.Migration reconcile  …
  field checks       15143
  missing category   0
  family mismatches  0
  name mismatches    0
  count mismatches   0
  result             PASS
```

Field checks compare `full_name`, `name_1..name_5`, `mr`, `last_word` and `mark` with ordinal
string comparison, so trailing spaces and exact bytes matter.

## Produced documents from the real dataset

| Artifact | Size | Pages / shape | Verified how |
|---|---|---|---|
| `main-list-v2.pdf` | 109,761 B | 6 pages, 297.01 × 209.89 mm | `/MediaBox` measured; margin test |
| `index-v2.pdf` | 81,113 B | 1 page, 297.01 × 209.89 mm | `/MediaBox` measured; margin test |
| `index.docx` | 23,454 B | — | opens with OpenXML SDK; structure asserted in tests |
| `labels-v2.pdf` | 223,391 B | 13 pages, 215.9 × 279.4 mm | `/MediaBox` exact; 5267 geometry test |
| `envelope-v2.pdf` | 99,834 B | 74 pages, 228.94 × 161.88 mm | `/MediaBox` measured |
| `missing-numbers-v2.pdf` | 49,047 B | 1 page, 297.01 × 209.89 mm | `/MediaBox` measured; margin test |

The `-v2` files were regenerated after the margin transposition fix. Page sizes are analysed in
`docs/PRINT-PARITY-REPORT.md`.

Paths: `D:\DawatiForensics\working\exports\`. Kept outside the repository because they contain
real names.

## UI evidence

Screenshots in `D:\DawatiForensics\working\ui-evidence\`:
`main-ar-home.png`, `main-en-settings.png`, `names-ar.png`, `documents-ar.png`,
`pdf-main-list.png`, `pdf-labels.png`, `names-en-bidi2.png`, `names-ar-bidi2.png`.

Verified from them and from UI Automation:
- Arabic mode is a true RTL layout: title right-aligned, tabs ordered right-to-left, Arabic
  labels, Arabic tab names reported to UIA.
- English mode is LTR with the same data; Arabic values stay correct.
- Content-aware direction: Arabic names are right-aligned in the English grid and Latin names are
  left-aligned in the Arabic grid, with no word reversed (see `docs/RTL-UI-AUDIT.md`).
- Real counts appear: 4 categories, 797 families, 14,342 names, 74 selected.
- The Documents tab offers preview, PDF export and editable Word export with an Arabic report
  picker and a category filter.

## Explicitly NOT tested

- Microsoft Word visual round-trip of the DOCX (Word is not installed).
- Printer output on physical label stock, envelope stock or A4 paper; no calibration sheet.
- Keyboard-only walkthrough of every tab and a screen-reader narrative.
- macOS/Linux (the desktop shell is Windows-only by ADR 0001).
- Installer, code signing, upgrade and rollback packaging.
- Concurrent multi-user access.
- Font embedding/licensing audit for the PDF.
- Multiple parallel writers on one SQLite file (unsupported by design).
