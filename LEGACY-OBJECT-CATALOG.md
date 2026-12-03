# PowerBuilder library object catalogue

**Library:** `marriage-oct23/MARRIAGE.PBL`  
**Recovered object entries:** 103 in the root library; 91 in the older backup library.  
**Important:** the library binaries were not opened in the original PowerBuilder IDE during this review. The list is the recovered PBL directory/object inventory; source export and per-object review are still required.

## Object counts by suffix

| Suffix | Count | Likely role |
|---|---:|---|
| `.apl` | 1 | Application object |
| `.sra` | 1 | Application source |
| `.pra` | 1 | Project object |
| `.win` | 21 | Window objects |
| `.srw` | 21 | Window source scripts |
| `.men` | 3 | Menu objects |
| `.srm` | 3 | Menu source scripts |
| `.srd` | 24 | DataWindow source descriptors |
| `.dwo` | 24 | DataWindow objects/compiled forms |
| `.fun` | 1 | Function object |
| `.srf` | 1 | Function source |
| `.srj` | 1 | Pipeline/related project object (confirm type in IDE/export) |
| `.bin` | 1 | Binary resource |
| **Total** | **103** | — |

## Application, project, menus and support

- `marriage.apl`
- `marriage.sra`
- `marriage.pra`
- `marriage_pr.srj`
- `m_main.men`
- `m_main.srm`
- `m_prn.men`
- `m_prn.srm`
- `m_prn_anc.men`
- `m_prn_anc.srm`
- `f_dberror.fun`
- `f_dberror.srf`
- `w_main.bin`

## Main navigation and data maintenance windows

- `w_main.win`
- `w_main.srw`
- `w_maincat.win`
- `w_maincat.srw`
- `w_subcat.win`
- `w_subcat.srw`
- `w_namedetail.win`
- `w_namedetail.srw`

## Selection workflow windows

- `w_selection_category.win`
- `w_selection_category.srw`
- `w_selection_subcategory.win`
- `w_selection_subcategory.srw`
- `w_selection_name.win`
- `w_selection_name.srw`

## Serial-number maintenance windows

- `w_autosno_change.win`
- `w_autosno_change.srw`
- `w_missing_no_list.win`
- `w_missing_no_list.srw`

## Print, preview and output windows

- `w_print.win`
- `w_print.srw`
- `w_print_anc.win`
- `w_print_anc.srw`
- `w_mainlist.win`
- `w_mainlist.srw`
- `w_index.win`
- `w_index.srw`
- `w_label1.win`
- `w_label1.srw`
- `w_label2.win`
- `w_label2.srw`
- `w_label3.win`
- `w_label3.srw`
- `w_label2_new.win`
- `w_label2_new.srw`
- `w_label2x7.win`
- `w_label2x7.srw`
- `w_label1x8.win`
- `w_label1x8.srw`
- `w_label1x7.win`
- `w_label1x7.srw`
- `w_envelope1.win`
- `w_envelope1.srw`

## DataWindow source/object pairs and standalone DataWindows

- `maincategory.srd`
- `maincategory.dwo`
- `subcategory.srd`
- `subcategory.dwo`
- `subcat_help.srd`
- `subcat_help.dwo`
- `dwr_label1.srd`
- `dwr_label1.dwo`
- `dwr_index.srd`
- `dwr_index.dwo`
- `dwr_mainlist.srd`
- `dwr_mainlist.dwo`
- `dwr_label2.srd`
- `dwr_label2.dwo`
- `dwr_label2_new.srd`
- `dwr_label2_new.dwo`
- `dwr_label2x8.srd`
- `dwr_label2x8.dwo`
- `dwr_label1x7.srd`
- `dwr_label1x7.dwo`
- `dwr_envelope1.srd`
- `dwr_envelope1.dwo`
- `dw_ctg_select.srd`
- `dw_ctg_select.dwo`
- `dw_autosno_change.srd`
- `dw_autosno_change.dwo`
- `dw_delete_name.srd`
- `dw_delete_name.dwo`
- `dw_name.srd`
- `dw_name.dwo`
- `dw_missing_sno.srd`
- `dw_missing_sno.dwo`
- `dw_name_help.srd`
- `dw_name_help.dwo`
- `dw_labelx2.srd`
- `dw_labelx2.dwo`
- `dw_select_category.srd`
- `dw_select_category.dwo`
- `dw_selection_category.srd`
- `dw_selection_category.dwo`
- `dw_label2x7.srd`
- `dw_label2x7.dwo`
- `dw_selection_name.srd`
- `dw_selection_name.dwo`
- `dw_selection_subcategory.srd`
- `dw_selection_subcategory.dwo`
- `dw_subcat_only.srd`
- `dw_subcat_only.dwo`

## How to use this catalogue

1. Export every matching source object from the root PBL and the older backup PBL into separate immutable directories.
2. Diff same-named objects between builds; do not overwrite one export with another.
3. For each window, record controls, menu items, events, DataWindow references, SQL, validation, transaction calls, navigation and print behavior.
4. For each DataWindow, record SQL, table/column dependencies, computed fields, sort/filter, retrieval arguments, print paper/orientation/margins/fonts and any printer-specific settings.
5. Link every discovered behavior to a feature and a regression test in `FEATURE-TRACEABILITY.md`.
