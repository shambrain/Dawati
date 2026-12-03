# DawatiHub architecture

Product name: **DawatiHub by Deveg** — دعوتي.
Target: Windows desktop, .NET 10 LTS, single-user local-first.

## Projects

| Project | Target | Responsibility |
|---|---|---|
| `src/DawatiHub.Domain` | `net10.0` | Entities, Arabic search normalisation, name composition, validation, serial/numbering rules |
| `src/DawatiHub.Application` | `net10.0` | Use cases and service interfaces (`IDataStore`, `IClock`) and result types |
| `src/DawatiHub.Infrastructure` | `net10.0` | SQLite store, backup/restore, legacy `dbunload` CSV importer |
| `src/DawatiHub.Documents` | `net10.0` | Document model, HTML renderer, DOCX renderer, Edge PDF exporter, report builders |
| `src/DawatiHub.Desktop` | `net10.0-windows` | WPF shell, RTL/LTR switching, localisation resources, WebView2 preview |
| `src/DawatiHub.Migration` | `net10.0` | Non-shipping CLI: `import`, `stats`, `verify`, `reconcile`, `export` |
| `tests/DawatiHub.Tests` | `net10.0` | xUnit suite over synthetic fixtures |

The shipped application never requires PowerBuilder, SQL Anywhere 5, ODBC or legacy DLLs.

## Data model

```
Category (code = legacy ctg)
  └── Family (code = legacy s_ctg, serial = legacy sn, introduced_by, recommended_by, introduced_on)
        └── Name (full_name, part1..part5, honorific_prefix = legacy mr, honorific_suffix = legacy last_word,
                  is_selected = legacy mark)
```

- Surrogate GUID `id` everywhere, `legacy_key` preserves the original identity.
- `ON DELETE RESTRICT` on both relationships; archiving replaces deletion.
- `is_selected` is the legacy `mark` semantic: *print selection*, not active/archived.
- `full_name` and `part1..part5` are stored independently. Recomputation is offered as a diff
  (`NameRules.CompareFullName`) and is never applied silently.
- `search_key` is a derived, normalised value used only for matching.

### Tables

`categories`, `families`, `names`, `legacy_rows` (verbatim source JSON + row hash + batch),
`import_batches`, `audit_entries`, plus the renumber batch/change tables used for undo.

## Legacy mapping

| Legacy | DawatiHub | Evidence |
|---|---|---|
| `catg.ctg` | `categories.code` | `reload-utf8.sql` |
| `subcatg.s_ctg` | `families.code` | `reload-utf8.sql`, `WORKFLOW-MAP.md` |
| `subcatg.sn` | `families.serial` | same |
| `subcatg.intro_by` / `recom_by` / `intro_dt` | `introduced_by` / `recommended_by` / `introduced_on` | same |
| `name.full_name` | `names.full_name` | verbatim, trailing spaces preserved |
| `name.name_1..name_5` | `part1..part5` | verbatim |
| `name.mr` | `honorific_prefix` | leading title in the print line |
| `name.last_word` | `honorific_suffix` | trailing title after five literal spaces |
| `name.mark` | `is_selected` | 1 = included in print selection |

## Key business rules implemented

- Full name composition: `trim(part1) + " " + … + trim(part5)`, all five parts, no final trim.
- Print line: `trim(prefix) + " " + trim(full_name) + "     " + trim(suffix)` (five literal spaces).
- Serial renumber: preview → explicit confirm → single transaction → audit → undo batch.
  Undo is refused if the data changed after the batch.
- Range selection is inclusive and scoped to the chosen category; it replaces the selection
  **inside that category only** (a documented deviation from the legacy global clear).
- Family archive is refused while live names exist (matches the legacy refusal), and never
  cascades.
- Arabic search folds alef/hamza forms, ta marbuta, alef maqsura, diacritics and tatweel;
  the stored text is untouched.

## UI

Nine tabs: الرئيسية / الفئات / العائلات / الأسماء / الاختيار / الترقيم / المستندات /
النسخ الاحتياطي / الإعدادات.

- First run asks for العربية or English; the choice is stored in
  `%LOCALAPPDATA%\DawatiHub\settings.json` and can be changed at any time.
- `RootGrid.FlowDirection` drives RTL/LTR; all strings come from
  `Resources/Strings.ar.xaml` / `Strings.en.xaml`.
- Accessibility names on the window and tabs follow the selected language.
- Preview uses WebView2 with the exact HTML that is printed to PDF.

## Storage and safety

- One SQLite file, `foreign_keys=ON`, explicit transactions, `integrity_check` and
  `foreign_key_check` exposed in the UI and the CLI.
- Backup: checksummed copy + SHA-256 sidecar, verified, restorable; a restore first saves a
  safety copy of the current file.
- Audit trail records the action, entity and a summary. It never records invitee names.
- The import writes the audit entry `import.complete` so the migration event is traceable.

## Known architectural limits

- Single writer, local disk only. A network share is not supported for concurrent editing.
- Printing depends on Microsoft Edge (Chromium) being installed.
- One document renderer for all report types; per-layout fine-tuning (label calibration,
  envelope orientation) is still owner-driven.
