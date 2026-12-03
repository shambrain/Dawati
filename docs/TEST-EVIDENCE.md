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

The published branch was additionally cloned from the handover bundle into a clean directory and
built there: `Build succeeded, 0 warnings, 0 errors`, and `51/51` tests passed again. This proves
the bundle is a complete, self-contained deliverable and that nothing required was left untracked.

## Automated tests

```
dotnet test DawatiHub.sln
Passed!  - Failed: 0, Passed: 51, Skipped: 0, Total: 51
```

51 tests, all passing, no skips, ~3 s. They run against synthetic fixtures and temporary files
only — no real record is used by the suite.

### What the suite proves

**Domain (`DomainTests`, 17)**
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

**Documents (`DocumentTests`, 14)**
- HTML contains `dir="rtl"`, `unicode-bidi: plaintext`, physical mm page size, the logical
  Arabic string and no bidi control characters; content is HTML-escaped.
- A landscape page is emitted as `size: 297mm 210mm`.
- DOCX contains `BiDi`, `BiDiVisual`, `RightToLeftText`, `w:pgSz` 11906 × 16838 twips (A4), the
  exact logical Arabic string, and a landscape section for the main list.
- Main list has one page per selected family and is explicit when nothing is selected.
- Missing-number report lists interior gaps and a trailing gap caused by duplicates.
- Label report uses the exact 5267 geometry (139.7 × 25.4 mm, 6 rows × 1 column) and is anchored
  to the physical page edge so Arabic and English print at the same position.
- The real PDF is produced by Edge, starts with `%PDF`, and its `/MediaBox` is 595.28 × 841.89 pt
  (= 210 × 297 mm), i.e. a true A4 page and not Letter.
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
| `main-list.pdf` | 109,751 B | 6 sections, 297 × 210 mm | opened in Edge, screenshot; geometry asserted in tests |
| `index.docx` | 23,454 B | — | opens with OpenXML SDK; structure asserted in tests |
| `labels-5267.pdf` | 240,629 B | 13 sheets, 215.9 × 279.4 mm | screenshot shows 6 correct RTL labels per sheet |
| `envelope.pdf` | 140,538 B | 74 sections, 229 × 162 mm | opened in Edge |
| `missing-numbers.pdf` | 49,055 B | 1 section, A4 | opened in Edge |

Paths: `D:\DawatiForensics\working\exports\`. Kept outside the repository because they contain
real names.

## UI evidence

Screenshots in `D:\DawatiForensics\working\ui-evidence\`:
`main-ar-home.png`, `main-en-settings.png`, `names-ar.png`, `documents-ar.png`,
`pdf-main-list.png`, `pdf-labels.png`.

Verified from them and from UI Automation:
- Arabic mode is a true RTL layout: title right-aligned, tabs ordered right-to-left, Arabic
  labels, Arabic tab names reported to UIA.
- English mode is LTR with the same data; Arabic values stay correct.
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
