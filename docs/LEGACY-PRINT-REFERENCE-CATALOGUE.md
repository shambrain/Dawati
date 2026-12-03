# Legacy print reference catalogue

**Source:** `docs/PB-DATAWINDOW-SPEC.json` (recovered `.srd` source).
**Source SHA-256:** `8BF7C157FE0506606A90D43EBB45449F3F2A1AA3B83D50D87DE1A8A9B44BFA49`

Coordinates remain in the unit declared by each DataWindow. `units=2` is 1/1000 inch.
`units=0` is PowerBuilder units, **not** 1/1000 inch. For `dwr_mainlist` the 2679-unit
design width maps to the 289.13 mm printable width of the recovered A4 landscape page,
so 1 unit = 0.107925 mm and bands 212/380/124/88 become 22.88/41.011/13.383/9.497 mm.
They are **not** re-estimated from screenshots. Font faces, sizes, weights, charsets,
expressions and grouping are copied verbatim.

> **Status:** definition-level catalogue only. No original PowerBuilder printout is
> available on this machine, so visual/physical parity remains **BLOCKED**. The
> label stocks for most label DataWindows were selected in the printer driver, not in the
> PBL; that mapping needs the operator's original print samples.

## Recovered print DataWindows

| DataWindow | Units | Orientation | Paper | Margins L/R/T/B | Bands (h) | Group/new page |
|---|---:|---:|---:|---|---|---|
| `dwr_mainlist` | 0 | landscape | 9 | 200/110/96/96 | header=212; summary=0; footer=88; detail=124 | newpage=yes by=("subcatg_sn" , "name_ctg" , "name_s_ctg" ) |
| `dwr_index` | 0 | landscape | 9 | 400/110/96/96 | header=328; summary=0; footer=92; detail=120 | — |
| `dwr_envelope1` | 0 | portrait | 9 | 110/110/96/96 | summary=0; footer=0; detail=2260 | newpage=yes by=("full_name" ) |
| `dwr_label1` | 2 | 0 | 0 | 0/0/0/0 | detail=1000 | — |
| `dwr_label1x7` | 0 | landscape | 9 | 0/0/20/0 | summary=0; footer=0; detail=580 | — |
| `dwr_label2` | 0 | landscape | 9 | 0/0/100/0 | summary=0; footer=0; detail=608 | — |
| `dwr_label2_new` | 0 | landscape | 9 | 0/0/0/0 | summary=0; footer=0; detail=484 | — |
| `dwr_label2x8` | 0 | landscape | 9 | 0/0/0/0 | summary=0; footer=0; detail=520 | — |
| `dw_label2x7` | 0 | landscape | 9 | 0/0/0/0 | summary=0; footer=0; detail=584 | — |
| `dw_labelx2` | 0 | landscape | 9 | 0/0/25/25 | summary=0; footer=0; detail=712 | — |
| `dw_missing_sno` | 0 | landscape | 9 | 110/110/96/96 | header=280; summary=0; footer=0; detail=88 | — |

## Object geometry and typography

### `dwr_mainlist`

Columns: `subcatg_sn` (number), `name_ctg` (char(15)), `name_s_ctg` (char(20)), `name_full_name` (char(130)), `compute_0005` (char(160)), `subcatg_intro_by` (char(35)), `subcatg_recom_by` (char(35)), `subcatg_intro_dt` (date).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="name" )  TABLE(NAME="subcatg" ) COLUMN(NAME="subcatg.sn") COLUMN(NAME="name.ctg") COLUMN(NAME="name.s_ctg") COLUMN(NAME="name.full_name") COMPUTE(NAME="trim(name.mr) + ' ' + trim(name.full_name) + '     '  + trim(name.last_word)") COLUMN(NAME="subcatg.intro_by") COLUMN(NAME="subcatg.recom_by") COLUMN(NAME="subcatg.intro_dt")    JOIN (LEFT="subcatg.ctg"    OP ="="RIGHT="name.ctg" )    JOIN (LEFT="subcatg.s_ctg"    OP ="="RIGHT="name.s_ctg" )WHERE(    EXP1 ="~"name~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) ORDER(NAME="subcatg.sn" ASC=yes )  ORDER(NAME="name.ctg" ASC=yes )  ORDER(NAME="name.s_ctg" ASC=yes )  ORDER(NAME="name.full_name" ASC=yes ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `st_coname` | header | 1317 | 8 | 37 | 80 | Arial (Arabic) | -12 | 700 | 178 | 2 |
| 2 | `—` | header | 9 | 112 | 393 | 72 | Arial (Arabic) | -10 | 700 | 178 | 0 |
| 3 | `—` | header | 1079 | 104 | 1408 | 96 | Arial (Arabic) | -16 | 700 | 178 | 2 |
| 4 | `—` | header | 421 | 116 | 507 | 64 | Arial (Arabic) | -10 | 700 | 178 | 0 |
| 5 | `—` | header.1 | — | — | — | — | — | — | — | — | — |
| 6 | `—` | header.1 | — | — | — | — | — | — | — | — | — |
| 7 | `name_s_ctg` | header.1 | 73 | 12 | 736 | 120 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 8 | `name_s_ctg_t` | header.1 | 823 | 12 | 293 | 108 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 9 | `name_ctg` | header.1 | 1179 | 12 | 649 | 108 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 10 | `name_ctg_t` | header.1 | 1842 | 12 | 174 | 108 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 11 | `subcatg_sn` | header.1 | 2075 | 12 | 302 | 108 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 12 | `subcatg_sn_t` | header.1 | 2391 | 12 | 265 | 108 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 13 | `subcatg_recom_by` | header.1 | 818 | 136 | 1573 | 108 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 14 | `—` | header.1 | 2405 | 248 | 261 | 124 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 15 | `—` | header.1 | 2405 | 124 | 256 | 124 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 16 | `subcatg_intro_by` | header.1 | 823 | 256 | 1563 | 108 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 17 | `—` | header.1 | 453 | 256 | 366 | 108 | Simplified Arabic | -12 | 700 | 178 | 0 |
| 18 | `subcatg_intro_dt` | header.1 | 14 | 256 | 425 | 108 | Simplified Arabic | -12 | 700 | 178 | 0 |
| 19 | `name_full_name` | detail | 2016 | 60 | 41 | 44 | Arial | -10 | 400 | 0 | 0 |
| 20 | `compute_0005` | detail | 9 | 4 | 2322 | 112 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 21 | `—` | detail | 2350 | 4 | 329 | 112 | Arial | -12 | 700 | 0 | 1 |
| 22 | `—` | footer | 14 | 4 | 567 | 80 | Arial (Arabic) | -10 | 700 | 178 | 0 |

### `dwr_index`

Columns: `sn` (number), `s_ctg` (char(20)), `ctg` (char(15)).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="subcatg" ) COLUMN(NAME="subcatg.sn") COLUMN(NAME="subcatg.s_ctg") COLUMN(NAME="subcatg.ctg")WHERE(    EXP1 ="~"subcatg~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) ORDER(NAME="subcatg.ctg" ASC=yes )  ORDER(NAME="subcatg.s_ctg" ASC=yes ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `sn_t` | header | 14 | 208 | 471 | 92 | Arial (Arabic) | -14 | 700 | 178 | 2 |
| 2 | `—` | header | — | — | — | — | — | — | — | — | — |
| 3 | `—` | header | — | — | — | — | — | — | — | — | — |
| 4 | `ctg_t` | header | 1650 | 220 | 891 | 92 | Arial (Arabic) | -14 | 700 | 178 | 1 |
| 5 | `s_ctg_t` | header | 507 | 220 | 1125 | 92 | Arial (Arabic) | -14 | 700 | 178 | 1 |
| 6 | `st_coname` | header | 9 | 8 | 2551 | 80 | Arial (Arabic) | -12 | 700 | 178 | 2 |
| 7 | `—` | header | 9 | 112 | 421 | 72 | Arial (Arabic) | -10 | 700 | 178 | 0 |
| 8 | `—` | header | 960 | 100 | 677 | 100 | Arial (Arabic) | -16 | 700 | 178 | 2 |
| 9 | `—` | footer | 9 | 4 | 645 | 80 | Arial (Arabic) | -10 | 700 | 178 | 0 |
| 10 | `ctg` | detail | 1650 | 8 | 891 | 104 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 11 | `s_ctg` | detail | 507 | 8 | 1125 | 104 | Simplified Arabic | -14 | 700 | 178 | 1 |
| 12 | `sn` | detail | 18 | 8 | 471 | 104 | Simplified Arabic | -14 | 700 | 178 | 1 |

### `dwr_envelope1`

Columns: `full_name` (char(130)).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="name" ) COLUMN(NAME="name.full_name")WHERE(    EXP1 ="~"name~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `full_name` | detail | 23 | 1916 | 3575 | 228 | Arial (Arabic) | -36 | 400 | 178 | 2 |

### `dwr_label1`

Columns: `compute_0001` (char(160)).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="name" ) COMPUTE(NAME="trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)")WHERE(    EXP1 ="~"name~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001` | detail | 135 | 291 | 5270 | 604 | Monotype Koufi | -20 | 700 | 178 | 2 |

### `dwr_label1x7`

Columns: `compute_0001` (char(160)), `subcatg_sn` (number), `subcatg_ctg` (char(15)), `name_full_name` (char(130)).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="name" )  TABLE(NAME="subcatg" ) COMPUTE(NAME="trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)") COLUMN(NAME="subcatg.sn") COLUMN(NAME="subcatg.ctg") COLUMN(NAME="name.full_name")    JOIN (LEFT="subcatg.ctg"    OP ="="RIGHT="name.ctg" )    JOIN (LEFT="subcatg.s_ctg"    OP ="="RIGHT="name.s_ctg" )WHERE(    EXP1 ="~"name~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) ORDER(NAME="subcatg.ctg" ASC=yes )  ORDER(NAME="subcatg.sn" ASC=yes )  ORDER(NAME="name.full_name" ASC=yes ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001` | detail | 384 | 328 | 2523 | 216 | MCS Arafat S_U normal. | -24 | 700 | 178 | 2 |
| 2 | `name_full_name` | detail | 2949 | 204 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |
| 3 | `subcatg_ctg` | detail | 2944 | 100 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |
| 4 | `subcatg_sn` | detail | 2944 | 12 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |

### `dwr_label2`

Columns: `compute_0001` (char(160)), `subcatg_sn` (number), `subcatg_ctg` (char(15)), `name_full_name` (char(130)).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="name" )  TABLE(NAME="subcatg" ) COMPUTE(NAME="trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)") COLUMN(NAME="subcatg.sn") COLUMN(NAME="subcatg.ctg") COLUMN(NAME="name.full_name")    JOIN (LEFT="subcatg.ctg"    OP ="="RIGHT="name.ctg" )    JOIN (LEFT="subcatg.s_ctg"    OP ="="RIGHT="name.s_ctg" )WHERE(    EXP1 ="~"name~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) ORDER(NAME="subcatg.ctg" ASC=yes )  ORDER(NAME="subcatg.sn" ASC=yes )  ORDER(NAME="name.full_name" ASC=yes ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001` | detail | 338 | 244 | 2921 | 288 | MCS Arafat S_U normal. | -24 | 700 | 178 | 2 |
| 2 | `subcatg_sn` | detail | 2135 | 24 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |
| 3 | `subcatg_ctg` | detail | 2135 | 112 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |
| 4 | `name_full_name` | detail | 2139 | 216 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |

### `dwr_label2_new`

Columns: `compute_0001` (char(160)), `subcatg_sn` (number), `subcatg_ctg` (char(15)), `name_full_name` (char(130)).

Retrieve expression (verbatim, truncated if very long):

```sql
  SELECT trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word),   
         "subcatg"."sn",   
         "subcatg"."ctg",   
         "name"."full_name"  
    FROM "name",   
         "subcatg"  
   WHERE ( "subcatg"."ctg" = "name"."ctg" ) and  
         ( "subcatg"."s_ctg" = "name"."s_ctg" ) and  
         ( ( "name"."mark" = '1' ) )   
ORDER BY "subcatg"."ctg" ASC,   
         "subcatg"."sn" ASC,   
         "name"."full_name" ASC   

```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001` | detail | 210 | 216 | 2770 | 248 | Simplified Arabic | -23 | 700 | 178 | 2 |

### `dwr_label2x8`

Columns: `compute_0001` (char(160)), `subcatg_sn` (number), `subcatg_ctg` (char(15)), `name_full_name` (char(130)).

Retrieve expression (verbatim, truncated if very long):

```sql
PBSELECT( VERSION(400) TABLE(NAME="name" )  TABLE(NAME="subcatg" ) COMPUTE(NAME="trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)") COLUMN(NAME="subcatg.sn") COLUMN(NAME="subcatg.ctg") COLUMN(NAME="name.full_name")    JOIN (LEFT="subcatg.ctg"    OP ="="RIGHT="name.ctg" )    JOIN (LEFT="subcatg.s_ctg"    OP ="="RIGHT="name.s_ctg" )WHERE(    EXP1 ="~"name~".~"mark~""   OP ="="    EXP2 ="'1'" ) ) ORDER(NAME="subcatg.ctg" ASC=yes )  ORDER(NAME="subcatg.sn" ASC=yes )  ORDER(NAME="name.full_name" ASC=yes ) 
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001` | detail | 384 | 224 | 2523 | 284 | MCS Arafat S_U normal. | -20 | 700 | 178 | 2 |
| 2 | `name_full_name` | detail | 2949 | 204 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |
| 3 | `subcatg_ctg` | detail | 2944 | 100 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |
| 4 | `subcatg_sn` | detail | 2944 | 12 | 55 | 44 | Arial | -8 | 400 | 0 | 0 |

### `dw_label2x7`

Columns: `compute_0001` (char(160)).

Retrieve expression (verbatim, truncated if very long):

```sql
  SELECT  TRIM(MR) + ' ' + TRIM(FULL_NAME) + '     ' + TRIM(LAST_word)
        FROM "name"      
        WHERE ( mark = '1' )   
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001_1` | detail | 18 | 328 | 1710 | 128 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 2 | `compute_0001_2` | detail | 1746 | 328 | 1577 | 128 | Simplified Arabic | -14 | 700 | 178 | 2 |

### `dw_labelx2`

Columns: `compute_0001` (char(160)).

Retrieve expression (verbatim, truncated if very long):

```sql
  SELECT  TRIM(MR) + ' ' + TRIM(FULL_NAME) + '     ' + TRIM(LAST_word)
        FROM "name"      
        WHERE ( mark = '1' )   
```

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `compute_0001_1` | detail | 14 | 328 | 1710 | 128 | Simplified Arabic | -14 | 700 | 178 | 2 |
| 2 | `compute_0001_2` | detail | 1742 | 328 | 1710 | 128 | Simplified Arabic | -14 | 700 | 178 | 2 |

### `dw_missing_sno`

Columns: `ctg` (char(15)), `sn` (number).

| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |
|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 1 | `—` | header | 96 | 24 | 882 | 64 | Arial | -10 | 700 | 0 | 2 |
| 2 | `—` | header | 87 | 112 | 891 | 72 | Arial | -10 | 400 | 0 | 2 |
| 3 | `sn_t` | header | 9 | 212 | 347 | 64 | Arial | -10 | 400 | 0 | 2 |
| 4 | `ctg_t` | header | 361 | 212 | 699 | 64 | Arial | -10 | 400 | 0 | 2 |
| 5 | `sn` | detail | 9 | 4 | 347 | 76 | Arial | -10 | 400 | 0 | 1 |
| 6 | `ctg` | detail | 361 | 4 | 699 | 76 | Arial (Arabic) | -10 | 400 | 178 | 1 |

## Live label designs

| Design | Legacy object | Font | Size | Alignment | Status |
|---|---|---|---:|---|---|
| 5267 6-up | `dwr_label1` | Monotype Koufi | 20 pt | right | design implemented; stock absolute |
| Label 1x7 | `dwr_label1x7` | MCS Arafat S_U normal. | 24 pt | right | design implemented; stock owner-dependent |
| Label 2 | `dwr_label2` | MCS Arafat S_U normal. | 24 pt | right | design implemented; stock owner-dependent |
| Label 2 new | `dwr_label2_new` | Simplified Arabic | 23 pt | right | design implemented; stock owner-dependent |
| Label 3 (2-up) | `dw_labelx2` | Simplified Arabic | 14 pt | right | **BLOCKED-OWNER** — two compute objects and `rows_per_detail=2`; stock not recorded |
| 1x8 / 2x7 | `dwr_label2x8`, `dw_label2x7` | — | — | — | **dead code**; do not revive without owner confirmation |

## Font availability on the build host

| Font | Installed here |
|---|---|
| Monotype Koufi | **no** |
| MCS Arafat S_U normal. | **no** |
| Simplified Arabic | yes |
| Arial | yes |
| Segoe UI | yes |

The first two can therefore only be substituted on this machine. Exact glyph appearance
requires the original licensed fonts or an owner-approved substitute; this is an open
print-parity item, not a reason to change the stored font names.

## Still blocked

- No original PowerBuilder print preview, print job, `.psr`, `.prn` or scanned page is
  available on this machine.
- The physical label stock for `dwr_label1x7`, `dwr_label2`, `dwr_label2_new` and
  `dw_labelx2` was chosen in the printer driver at print time and is not recorded in the
  PBL. The operator must confirm which stock each live window used.
- Physical printer calibration and driver-specific offsets are untested.
- PDF copy/search still maps shaped Arabic glyphs to presentation forms; see
  `docs/PDF-ENGINE-DECISION.md` and `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.
