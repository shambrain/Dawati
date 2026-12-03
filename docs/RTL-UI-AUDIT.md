# RTL and bidirectional UI audit

**Requirement.** Arabic mode must be a true right-to-left interface; English mode must be
left-to-right; user-entered names may be Arabic, English or mixed regardless of interface
language; stored strings stay in logical Unicode order; digits, dates and identifiers must not
flip a field.

**Verdict.** The window-level direction switch is correct and the per-field content-aware
direction is implemented and unit-tested. Mixed Arabic/English names render in logical order
and align to their own script. Arabic input-method, caret and screen-reader behaviour are
**not automated** and remain partial.

---

## 1. What was implemented

### Window level

`LocalizationService.FlowDirection` drives the whole window. Arabic sets
`FlowDirection.RightToLeft`; English sets `FlowDirection.LeftToRight`. Switching language does
not touch stored data, print content or date values (print content is language-independent by
design — see `ReportText`).

### Field and cell level (new)

A whole-window `FlowDirection` is not enough: an Arabic name inside the English grid, or a
Latin name inside the Arabic grid, would inherit the container direction and sit against the
wrong edge.

- `ArabicText.DetectDirection(string?)` implements the Unicode Bidirectional Algorithm rules
  **P2/P3**: the first **strong letter** decides direction. Digits, punctuation, marks and
  whitespace are weak/neutral and are skipped. If no strong letter exists, the result is
  `Neutral` and the field inherits the container direction.
- `BidiDirectionConverter` maps that result to WPF `FlowDirection`.
- `BidiAlignmentConverter` maps it to `TextAlignment` so the text is also aligned to the side it
  starts from.
- `MainWindow.xaml` defines `BidiText` (for `DataGridTextColumn.ElementStyle`) and `BidiBox`
  (for `TextBox`), and applies them to the name and family fields and grid columns.

Applied to: category name, family code, introduced-by, recommended-by, full name, honorific
before, honorific after, the selected-names grid, the family-change grid, and the name-entry
boxes (honorifics, five parts, full name, search).

### Document level

- HTML: `<html dir="rtl">`, `dir="auto"` on paragraphs and cells, `unicode-bidi: plaintext` on
  names and labels.
- DOCX: `BiDi`, `BiDiVisual`, `RightToLeftText` on paragraphs and runs.
- The label grid is anchored to the **physical** page edge (`margin-left: 0; margin-right: auto`)
  so switching language cannot move labels on the sheet.

Nothing reverses strings, stores presentation-order text, or writes Arabic presentation forms
into the data. The stored value is the logical Unicode string.

## 2. Automated evidence

`DomainTests.DetectDirection_uses_the_first_strong_character_only` — 15 cases:

| Input | Expected | Why |
|---|---|---|
| `السيد/ أحمد محمد` | RTL | first strong letter is Arabic |
| `عائلة الراشد` | RTL | Arabic |
| `Ankit Mukesh Kumar` | LTR | Latin |
| `Mr.Pradeep` | LTR | Latin |
| `122` | Neutral | digits only |
| `2025-03-27` | Neutral | digits and punctuation |
| `""`, `null`, `"   "` | Neutral | no strong character |
| `(١٢٣)` | Neutral | Arabic-Indic digits are weak, not RTL letters |
| `123 أحمد` | RTL | first strong letter is Arabic |
| `Ahmad أحمد` | LTR | first strong letter is Latin |
| `«أحمد»` | RTL | punctuation skipped, Arabic letter wins |
| `ـــ` (tatweel) | RTL | tatweel is an Arabic mark |

`DomainTests.DetectDirection_never_alters_the_text_it_inspects` asserts the inspected string is
byte-for-byte unchanged.

Document-level direction is asserted by
`DocumentTests.Html_renderer_emits_true_RTL_page_geometry_and_logical_Arabic` (no U+202D/U+202E
override characters, exact Arabic string present) and
`DocumentTests.Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size`.

## 3. Visual evidence (manual)

Screenshots captured from the running application with the real (sealed) evidence database:

| File | Mode | What it shows |
|---|---|---|
| `D:\DawatiForensics\working\ui-evidence\names-en-bidi2.png` | English (LTR) | Arabic names right-aligned in the grid, Latin names left-aligned; window chrome LTR |
| `D:\DawatiForensics\working\ui-evidence\names-ar-bidi2.png` | Arabic (RTL) | whole window RTL, tabs and buttons mirrored; Latin names left-aligned inside their cells; Arabic names right-aligned |
| `D:\DawatiForensics\working\ui-evidence\main-ar-home.png` | Arabic | home screen, language switch |
| `D:\DawatiForensics\working\ui-evidence\main-en-settings.png` | English | settings |

Observed: names read in logical order in both modes; no reversed words; the five name parts
keep their order; the honorific columns keep their position; the status bar count is not
mirrored incorrectly.

## 4. Known gaps and risks

| Gap | Consequence | Closes with |
|---|---|---|
| No automated IME/composition test | Arabic keyboard input and composition are untested on this machine | UI-automation or a recorded manual pass with an Arabic IME |
| `TextBox.FlowDirection` changes while typing | Caret position at the boundary between scripts is not asserted; a rapid edit could move the caret | A focused caret/selection test, or switch to a fixed-direction editor per field if it proves unstable |
| Screen-reader narrative not recorded | Narrator/NVDA reading order in RTL is unverified | A recorded Narrator pass in both languages |
| No keyboard-only walkthrough test | Tab order exists but is not asserted end-to-end | UI-automation test per tab |
| PDF text layer uses presentation forms | Copy/search of Arabic in PDF is not faithful (visual output is correct) | See `docs/PDF-ENGINE-DECISION.md`; use DOCX/HTML for text-faithful output |
| Arabic-Indic vs Latin digits | Both are treated as neutral and inherit the container; no preference is stored | Owner decision if a digit style is required in print |
| Mixed-script run splitting | Relies on the platform bidi algorithm per field; no per-run isolation for an identifier embedded in a name | Add explicit isolates (`U+2066..U+2069`) only if a concrete misordering is observed |

## 5. What this audit does not claim

- That every control has been exercised with a physical Arabic keyboard.
- That Narrator/NVDA announces every field in the correct order.
- That the PDF text layer is searchable (it is not).
- That a screen reader user can complete every workflow unaided.

Those are listed as gaps above, not as completed work.
