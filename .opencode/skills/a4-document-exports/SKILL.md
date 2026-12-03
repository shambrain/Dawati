---
name: a4-document-exports
description: Recover legacy DataWindow reports and create exact A4, label and envelope layouts with searchable PDF and editable DOCX output.
---

# Document and print workflow

1. Inventory every legacy DataWindow/report/window and extract its SQL, sort, layout, paper, orientation, margin, font and label settings.
2. Preserve each still-used preset. Do not assume that all reports use A4; verify one by one.
3. Build a canonical document layout model using physical units. A4 is exactly 210 × 297 mm.
4. Separate PDF and DOCX exporters. DOCX must contain editable text/tables/styles and RTL paragraph/run properties. PDF must contain selectable/searchable text and pass BiDi/shaping tests.
5. Do not rasterize invitee names as normal output. Embed fonts only when licensing permits and document the license.
6. Test Arabic-only, English-only, mixed Arabic/Latin, Latin and Arabic-Indic digits, punctuation, parentheses, long names, diacritics and missing glyphs.
7. Test extracted logical text and visible rendered glyphs independently. Setting a global RTL flag is not sufficient proof.
8. Add golden fixtures for page geometry, page count, margins, label-cell dimensions, wrapping, clipping and sort order.
9. Provide a 100% print calibration sheet and printer-specific offset support. Warn against automatic “fit to page” scaling for label stock.
10. Provide distinct “Save as PDF”, “Save editable Word” and “Print” actions with localized confirmation and file location.

## Selection gate for renderer

Do not adopt a PDF library until a prototype passes all bidi and layout fixtures. Community reports have documented reversed digits in mixed Arabic/English PDF output in at least one popular library. Choose by evidence, not API familiarity.
