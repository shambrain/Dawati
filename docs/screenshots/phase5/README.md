# Phase 5 main-list print screenshots

These are **synthetic** pages only. They were produced by `tools/MainListFixture` (5 invented
families / 54 invented names), exported through `DawatiHub.Migration export --report mainlist
--format html`, and rendered with headless Microsoft Edge at 1123 × 794 px (A4 landscape at
96 dpi). No legacy record, real name or database file is shown.

| File | Page | What it shows |
|---|---|---|
| `mainlist-small-family-page1.png` | 1 | 3-name family: page header, group header, three numbered rows, footer |
| `mainlist-first-page-limit.png` | 2 | 9-name family: exactly the first-page capacity, footer clear |
| `mainlist-large-family-page1.png` | 3 | 30-name family, first page: group header and rows 1–9 |
| `mainlist-large-family-continuation.png` | 4 | 30-name family, continuation: page header repeats, no group header, rows 10–21, numbering continues |

The 30-name family continues to page 5 with rows 22–30. The whole fixture exports as **8 pages**
in both the Edge PDF and Microsoft Word 2021's DOCX→PDF export. The group header shows the two
recovered black rules and the six `border="2"` cells; the continuation page has neither.

**Status:** these images verify the implemented geometry against the recovered DataWindow. They
are **not** a comparison with an original PowerBuilder printout, which remains **BLOCKED**. See
`docs/MAIN-FAMILY-LIST-REPLICATION.md`.
