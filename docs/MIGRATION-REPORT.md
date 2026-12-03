# Migration report — live snapshot to DawatiHub

Date: 2026-12-03. Operator: automated session (no manual record edits).
Source: disposable, read-only copies of the original media. The originals were never opened
for writing, attached, upgraded or repaired.

## 1. Source identification

- Engine: SQL Anywhere **5.5.03 Build #1666**, 32-bit, installed at `C:\sqlany50`.
- Driver: `c:\sqlany50\win32\wod50t.dll` (32-bit ODBC; queries run under
  `%SystemRoot%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe`).
- Live DSN target (`HKCU\SOFTWARE\ODBC\ODBC.INI\marriage`): `D:\marriage-apr24\MARRIAGE.DB`.
- That file was copied and sealed read-only as
  `D:\DawatiForensics\sealed\database-variants\v10-5414912-ccc0602dcb4b.DB`,
  SHA-256 `ccc0602dcb4bfe8d69c4ae449a97ec2a7d15a849ab612f110e3586c163ccd123`,
  5,414,912 bytes.
- Ten distinct `MARRIAGE.DB` byte-versions (v01..v10) were found across the machine and are
  reconciled in `D:\DawatiForensics\reports\variant-reconciliation.csv` and
  `variant-logical-comparison.csv`. v08 (844 families / 16,841 names) is the largest logical
  dataset; v10 is the one the live DSN points at. **The choice of v10 as the migration source
  is an operator assumption and is still subject to owner confirmation.**

## 2. Extraction

- Full DDL and data were recovered with `dbunload` against the disposable copy only:
  `D:\DawatiForensics\exports\live-db\reload-utf8.sql`.
- The unload was decoded to UTF-8 CSV (header row + double-quoted fields):
  `catg.csv`, `subcatg.csv`, `name.csv`, with statistics in `statistics.txt`.
- Confirmed constraints: `name` PK `(ctg, s_ctg, full_name)`, `subcatg` PK `(ctg, s_ctg)`,
  `catg` PK `(ctg)`, and `name` → `subcatg` **`ON DELETE CASCADE`**.

## 3. Source facts

| Measure | Value |
|---|---|
| Categories | 4 (المستشفى, عائلة, مؤقت, متفرقات) |
| Families | 797 (عائلة 1..725, متفرقات 1..72, two empty categories) |
| Names | 14,342 |
| Selected names (`mark = 1`) | 74 |
| Selected families | 6 |
| `dberror` rows | 4 |
| Serial range | 1..725 and 1..72, no gaps, no duplicates |
| `intro_dt` range | 1988-10-08 … 2025-03-27 |
| `full_name` differing from the composed five parts | 2,994 |
| Blank `full_name` | 11 |

The 2,994 mismatches and 11 blanks are preserved as-is. No name, date, serial or flag was
"corrected" during import.

## 4. Import

Command (run from the repository root):

```
dotnet run --project src\DawatiHub.Migration -- import `
  --catg     D:\DawatiForensics\exports\live-db\csv\catg.csv `
  --subcatg  D:\DawatiForensics\exports\live-db\csv\subcatg.csv `
  --name     D:\DawatiForensics\exports\live-db\csv\name.csv `
  --database D:\DawatiForensics\working\evidence-db\dawati.db `
  --source   "live-v10-dbunload-utf8"
```

Result:

```
batch              358958deb2b4443f9a382d589be026fd
source rows        categories=4 families=797 names=14342
inserted           categories=4 families=797 names=14342
skipped (already)  families=0 names=0
orphans            families=0 names=0
store totals       categories=4 families=797 names=14342 selected=74
integrity          OK (integrity_check=ok; foreign_key_violations=0)
```

Every source row is first written verbatim to `legacy_rows` (JSON + row ordinal + per-row
SHA-256 + batch id) before promotion, so duplicates and exact spacing survive.

## 5. Reconciliation

```
DawatiHub.Migration reconcile --catg … --subcatg … --name … --database …
```

```
RECONCILIATION
  source rows        categories=4 families=797 names=14342
  store rows         categories=4 families=797 names=14342
  field checks       15143
  missing category   0
  family mismatches  0
  name mismatches    0
  count mismatches   0
  result             PASS
```

Re-running the import is idempotent: the second run reports
`inserted categories=0 families=0 names=0`, `skipped families=797 names=14342`, and the store
totals are unchanged. This is asserted by `ImporterTests.Import_is_idempotent_and_never_duplicates_rows`.

Field-level comparison includes `full_name`, `name_1..name_5`, `mr`, `last_word` and `mark`
(→ `is_selected`), using ordinal string comparison so trailing spaces matter.
`subcatg.mark` is staged in `legacy_rows` only; it has no DawatiHub field because the recovered
UI evidence does not show a family-level print flag.

## 6. Deliberate deviations

| Legacy behaviour | DawatiHub behaviour | Why |
|---|---|---|
| `name` rows deleted by cascade when a subcategory is deleted | archive + impact preview; family archive refused while names exist | AGENTS.md hard rule: no silent data loss |
| serial "fill missing numbers" renumbers implicitly | preview of every changed row, single transaction, audit, undo | the operation is a full 1..N renumber, not a gap fill |
| range selection cleared the global selection | range selection replaces the selection inside the chosen category only | avoids silently unselecting other categories |
| `mark` interpreted as active/archived in some notes | `is_selected` = print selection | evidence in `docs/intake/WORKFLOW-MAP.md` |

## 7. Not migrated (no evidence, no guessing)

- No event/year/edition column exists; none was invented.
- `dberror` rows (4) are copied in the source but have no DawatiHub table.
- `pblab60.ini` custom label stocks are not imported as data; only the 5267 stock preset was
  reconstructed from the legacy object geometry.
- The envelope page size conflict (object says A4 portrait, menu says 23×16 cm) is unresolved;
  DawatiHub ships C5 (229 × 162 mm) and keeps it configurable.

## 8. Verification artefacts

| Artefact | Path |
|---|---|
| Imported store | `D:\DawatiForensics\working\evidence-db\dawati.db` |
| Main list PDF (real data, 6 pages) | `D:\DawatiForensics\working\exports\main-list.pdf` |
| Index DOCX | `D:\DawatiForensics\working\exports\index.docx` |
| Labels 5267 PDF (13 pages) | `D:\DawatiForensics\working\exports\labels-5267.pdf` |
| Envelope PDF (74 pages) | `D:\DawatiForensics\working\exports\envelope.pdf` |
| Missing numbers PDF | `D:\DawatiForensics\working\exports\missing-numbers.pdf` |
| UI screenshots (ar/en, dashboard, names) | `D:\DawatiForensics\working\ui-evidence\` |
| Sealed variants + manifests | `D:\DawatiForensics\sealed`, `D:\DawatiForensics\reports` |

These artefacts are outside the repository on purpose: they contain real records.
