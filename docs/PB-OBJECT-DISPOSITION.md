# PowerBuilder object disposition — all 297 objects

**Status:** complete. Every object recovered from the three sealed libraries has an explicit
disposition. This replaces the earlier "297-object accounting is BLOCKED" note in
`docs/FEATURE-PARITY-MATRIX.md` §6 and `docs/MISSING-FEATURES.md` #9.

**Date:** 2026-12-03.

## How the accounting was produced

The export CSVs referenced by `docs/intake/POWERBUILDER-RECOVERY.md`
(`pbl-object-inventory.csv`, `object-catalogue.csv`, `dw-schema-evidence.csv`) are **not present
on this machine**, so the earlier extraction could not be re-read. The libraries themselves are
sealed and readable, so they were re-extracted instead:

1. `tools/PblInventory` — a read-only C# reader for the PowerBuilder 6 library format
   (`HDR*`/`NOD*` directory, `ENT*` entries, `DAT*` 512-byte data pages). It reproduces the
   documented totals exactly:

   | Library | Entries | Payload bytes | Source objects |
   |---|---:|---:|---:|
   | `root` (`MARRIAGE.PBL`, 608,768 B) | 103 | 560,684 | 51 |
   | `backup` (`backup\MARRIAGE.PBL`, 573,440 B) | 91 | 529,593 | 45 |
   | `newmariiage` (from `newmariiage.zip`, 609,280 B) | 103 | 560,682 | 51 |
   | **Total** | **297** | — | **147** |

   Payload kinds across the 297 rows: **147 source**, **147 compiled**, **3 binary**
   (`w_main.bin` in each library, an OLE blob, expected).

2. `tools/ObjectDisposition/disposition-rules.csv` — one explicit rule per object **stem**
   (51 rules). A stem covers its source and compiled forms together (`.srd`+`.dwo`,
   `.srw`+`.win`, `.srm`+`.men`).

3. `tools/ObjectDisposition` joins the inventory with the rules and **fails** unless every one of
   the 297 rows has exactly one rule and every rule is used. This is the completeness proof: a
   hand-written table can silently drop a row, the tool cannot.

4. `tests/DawatiHub.Tests/LegacyInventoryTests.cs` embeds both CSVs and asserts the same
   invariants on every test run, so a later edit cannot quietly un-account an object.

Artifacts: `docs/PB-OBJECT-INVENTORY.csv` (297 rows, sizes and SHA-256 per object),
`docs/PB-OBJECT-DISPOSITION.csv` (297 rows with disposition), `docs/PB-DATAWINDOW-SPEC.json`
(print geometry of the 24 root DataWindows).

## Disposition totals

| Disposition | Objects | Meaning |
|---|---:|---|
| REIMPLEMENTED | 201 | Behaviour exists in DawatiHub |
| REIMPLEMENTED-EXTENDED | 24 | Behaviour exists, deliberately made safer (archive instead of delete, diagnostics instead of a hang, localised errors) |
| OPEN | 44 | Live legacy feature not rebuilt; all are label variants |
| BLOCKED-OWNER | 16 | Dead code in the shipped build; must not be revived without owner confirmation |
| NOT-APPLICABLE | 12 | Application object, project file and OLE blob — no user-facing behaviour |
| **Total** | **297** | |

Per library: root 67 + 8 + 16 + 8 + 4, backup 67 + 8 + 12 + 0 + 4, newmariiage 67 + 8 + 16 + 8 + 4.
The backup library predates the label variants, which is why it has fewer OPEN objects and no
BLOCKED-OWNER ones.

## The 51 object stems

| Object | Kind | Disposition | DawatiHub equivalent |
|---|---|---|---|
| `dw_autosno_change` | DataWindow | REIMPLEMENTED | SerialService + MainWindow numbering tab |
| `dw_ctg_select` | DataWindow | REIMPLEMENTED | Selection tab category filter |
| `dw_delete_name` | DataWindow | REIMPLEMENTED-EXTENDED | NameService.SetArchivedAsync |
| `dw_label2x7` | DataWindow | BLOCKED-OWNER | None |
| `dw_labelx2` | DataWindow | OPEN | None |
| `dw_missing_sno` | DataWindow | REIMPLEMENTED-EXTENDED | SerialService.DiagnoseAsync + BuildMissingNumbersAsync |
| `dw_name` | DataWindow | REIMPLEMENTED | NameRecord + NameService |
| `dw_name_help` | DataWindow | REIMPLEMENTED | NameService.SearchAsync + names grid |
| `dw_select_category` | DataWindow | REIMPLEMENTED | Selection tab category filter |
| `dw_selection_category` | DataWindow | REIMPLEMENTED | SelectionService.SelectCategoryAsync |
| `dw_selection_name` | DataWindow | REIMPLEMENTED | SelectionService range and per-name select |
| `dw_selection_subcategory` | DataWindow | REIMPLEMENTED | SelectionService.SelectFamilyAsync |
| `dw_subcat_only` | DataWindow | REIMPLEMENTED | Selection tab family filter |
| `dwr_envelope1` | DataWindow | REIMPLEMENTED | ReportService.BuildEnvelopeAsync |
| `dwr_index` | DataWindow | REIMPLEMENTED | ReportService.BuildIndexAsync + PageSetup.LegacyIndex |
| `dwr_label1` | DataWindow | REIMPLEMENTED | LabelPresets.Laser5267 |
| `dwr_label1x7` | DataWindow | OPEN | None |
| `dwr_label2` | DataWindow | OPEN | None |
| `dwr_label2_new` | DataWindow | OPEN | None |
| `dwr_label2x8` | DataWindow | BLOCKED-OWNER | None |
| `dwr_mainlist` | DataWindow | REIMPLEMENTED | ReportService.BuildMainListAsync + PageSetup.LegacyMainList |
| `f_dberror` | Function | REIMPLEMENTED-EXTENDED | ValidationCodes + localized messages |
| `m_main` | Menu | REIMPLEMENTED | MainWindow nine tabs + language switch |
| `m_prn` | Menu | REIMPLEMENTED | PreviewWindow toolbar |
| `m_prn_anc` | Menu | REIMPLEMENTED | PreviewWindow zoom and navigation |
| `maincategory` | DataWindow | REIMPLEMENTED | CategoryService |
| `marriage` | Application | NOT-APPLICABLE | App.xaml and App.xaml.cs |
| `marriage_pr` | Project | NOT-APPLICABLE | DawatiHub.sln |
| `subcat_help` | DataWindow | REIMPLEMENTED | FamilyService search and family grid |
| `subcategory` | DataWindow | REIMPLEMENTED | FamilyService |
| `w_autosno_change` | Window | REIMPLEMENTED | MainWindow numbering tab |
| `w_envelope1` | Window | REIMPLEMENTED | Documents tab envelope action |
| `w_index` | Window | REIMPLEMENTED | Documents tab index action |
| `w_label1` | Window | REIMPLEMENTED | Documents tab 5267 label action |
| `w_label1x7` | Window | OPEN | None |
| `w_label1x8` | Window | BLOCKED-OWNER | None |
| `w_label2` | Window | OPEN | None |
| `w_label2_new` | Window | OPEN | None |
| `w_label2x7` | Window | BLOCKED-OWNER | None |
| `w_label3` | Window | OPEN | None |
| `w_main` | Window | REIMPLEMENTED | MainWindow |
| `w_maincat` | Window | REIMPLEMENTED | Categories tab |
| `w_mainlist` | Window | REIMPLEMENTED | Documents tab main list action |
| `w_missing_no_list` | Window | REIMPLEMENTED-EXTENDED | Numbering tab |
| `w_namedetail` | Window | REIMPLEMENTED | Names tab |
| `w_print` | Window | REIMPLEMENTED | PreviewWindow |
| `w_print_anc` | Window | REIMPLEMENTED | PreviewWindow |
| `w_selection_category` | Window | REIMPLEMENTED | Selection tab |
| `w_selection_name` | Window | REIMPLEMENTED | Selection tab |
| `w_selection_subcategory` | Window | REIMPLEMENTED | Selection tab |
| `w_subcat` | Window | REIMPLEMENTED | Families tab |

## What is still not done

**OPEN — eight live label variants (44 objects across the three libraries).**
`w_label1x7`, `w_label2`, `w_label2_new`, `w_label3` and their DataWindows
(`dwr_label1x7`, `dwr_label2`, `dwr_label2_new`, `dw_labelx2`). All are reachable from the
recovered `m_main` menu and the `w_print` dispatcher, so they were usable features. DawatiHub
ships the 97 decoded stock geometries and the absolute 5267 block, but **not** these variants'
content layouts. Each one needs its own template and a golden test once the owner confirms which
were actually used.

**BLOCKED-OWNER — two dead windows and their DataWindows (16 objects).**
`w_label1x8` has no dispatch case anywhere; `w_label2x7` has a dispatch case (`"LABEL2x7"`) but no
menu item sends it. Both ship in the PBD. They must not be rebuilt as working features without
asking the owner whether they were ever used.

**NOT-APPLICABLE — 12 objects.** `marriage` (application object: bootstrap and the retired
embedded credential), `marriage_pr` (PowerBuilder project file) and `w_main.bin` (OLE blob), in
each of the three libraries. Their replacements are `App.xaml`/`App.xaml.cs` and `DawatiHub.sln`.

## What this report does not claim

- That REIMPLEMENTED means *visually identical to PowerBuilder output*. Print parity against an
  original printout remains **BLOCKED** — see `docs/PRINT-PARITY-REPORT.md`.
- That the Arabic PDF text layer is correct. It is not; see
  `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.
- That any object was recompiled or executed. Extraction was read-only and no legacy binary ran.

## Data safety

Extracted object source stays outside Git in `D:\DawatiForensics\working\pb-extract-phase3\`;
`marriage.sra` contains the retired database credential and is never committed. Only derived
metadata (names, sizes, hashes, geometry) is tracked in `docs/`.
