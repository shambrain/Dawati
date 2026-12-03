# RTL and bidirectional UI audit

**Requirement.** Arabic mode must be a true right-to-left interface; English mode must be
left-to-right; user-entered names may be Arabic, English or mixed regardless of interface
language; stored strings stay in logical Unicode order; digits, dates and identifiers must not
flip a field.

**Verdict.** The Phase 4.1 shell is genuinely mirrored: the five-area horizontal top bar reverses
its visual order in Arabic, the brand moves to the right, the contextual selector sits at the
reading start under the page title, and the utility controls move to the opposite end. The
per-field content-aware direction is unchanged and unit-tested (25 direction cases). Clipboard
paste, backspace, select-all, replacement typing, mixed-script paste, caret position, navigation
persistence and language-switch preservation are automated and pass 11/11. Arabic IME composition
and screen-reader narration are **not automated** and remain manual.

---

## 1. What was implemented

### Shell level (Phase 4.1)

- The primary top bar is a five-item `RadioButton` group. In Arabic it is mirrored: Overview is
  rightmost, System is leftmost, and the brand/utilities swap ends.
- The contextual selector (Records, Preparation, System) mirrors as well: Categories is rightmost
  in Records, then Families, then Names.
- The selected state uses a symmetric underline and brand-soft surface, so it survives mirroring.
- Switching language keeps the destination, contextual page, search text, form values and caret
  offset; this is measured, not assumed.
- The top bar fits all five destinations and the utilities at the minimum supported width
  (1120 × 720 XAML DIPs) without an overflow menu.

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

`DomainTests.DetectDirection_uses_the_first_strong_character_only` — 25 cases (the original 14
plus 11 extended cases):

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
| `١٢٣ أحمد` | RTL | Arabic-Indic digits skipped, Arabic letter wins |
| `أحمد Ahmad` | RTL | Arabic first, even when Latin follows |
| `Ahmad ١٢٣` | LTR | Latin first, digits do not flip it |
| `\uFEA4` (presentation form) | RTL | a stray presentation form is still Arabic |
| `\u064E` (fatha alone) | Neutral | a combining mark is not a strong letter |
| `"\t\n  أحمد"` | RTL | leading whitespace skipped |
| `שלום` | RTL | Hebrew is RTL |
| `123-456` | Neutral | digits and punctuation |
| `م` | RTL | a single Arabic letter is enough |
| `A` | LTR | a single Latin letter is enough |
| `😀 أحمد` | RTL | emoji is neutral, Arabic letter decides |

`DomainTests.DetectDirection_never_alters_the_text_it_inspects` asserts the inspected string is
byte-for-byte unchanged.

Document-level direction is asserted by
`DocumentTests.Html_renderer_emits_true_RTL_page_geometry_and_logical_Arabic` (no U+202D/U+202E
override characters, exact Arabic string present) and
`DocumentTests.Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size`.

## 3. UI Automation evidence (automated, 2026-12-03)

`tools/ui-automation-probe.ps1` drives the running WPF application through Windows UI Automation
and the keyboard, against the **synthetic Phase 4 fixture**. It records only lengths, offsets and
booleans — never the names typed.

Command:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\ui-automation-probe.ps1 `
  -ResultPath D:\DawatiForensics\working\ui-phase4\ui-automation-probe-phase4.1.json `
  -ScreenshotPath D:\DawatiForensics\working\ui-phase4\ui-probe-phase4.png
```

Result: **11 / 11 steps PASS**, `"pass": true` in the JSON.

| Step | Measured | Verdict |
|---|---|---|
| Select Records → Names | primary area then contextual page | PASS |
| Clear `NamePart1Box` | length 0 | PASS |
| Paste Arabic via the clipboard | exact match, length 9, **caret offset 9** | PASS |
| Backspace | length 8, exact prefix, **caret offset 8** | PASS |
| `Ctrl+A` | selected length 8, equals the field value | PASS |
| Type Latin over the selection | exact `Ahmad`, **caret offset 5** | PASS |
| Paste mixed `Ahmad …` + Arabic | exact match, length 15 | PASS |
| Paste the same mixed text into the bidi search box | exact match | PASS |
| Navigate to Preparation and back | form and search values preserved | PASS |
| Switch to Arabic | destination, text and **caret offset preserved** | PASS |
| Switch back to English | text preserved | PASS |

The navigation probe (`tools/navigation-probe.ps1`) adds a destination-level check:

| Run | Result |
|---|---|
| English | **10 / 10** — nine destinations + primary visual order |
| Arabic | **10 / 10** — nine destinations + mirrored visual order |

Keyboard focus was measured on the running app: primary order is
`Overview → Records → Preparation → Documents → System`, then the language buttons, in both
languages; arrow keys follow the visual direction (Right in English, Left in Arabic). The
contextual order is `Categories → Families → Names` (and the Preparation/System equivalents) in
both languages.

This closes the earlier "caret/selection not automated" gap for **clipboard paste, backspace,
select-all, replacement typing, mixed-script paste, caret position, navigation persistence and
language-switch state**. The caret offset is read from the WPF TextPattern selection range, not
from a screenshot.

Not automated, and therefore still manual/unverified:

- real Arabic **IME composition** (the probe pastes; it does not compose with an Arabic keyboard);
- `Home`/`End`/arrow-key behaviour at a script boundary;
- Narrator/NVDA announcement order;
- high-contrast mode and Windows scaling other than the 125 % host.

## 3a. Visual evidence (manual)

Committed Phase 4.1 screenshots (synthetic data) in `docs/screenshots/phase4.1/`; the Phase 4 sidebar images remain in `docs/screenshots/phase4/` as history.

| File | Mode | What it shows |
|---|---|---|
| `home-en.png` | English (LTR) | grouped rail on the left, page header, metrics, health, quick actions |
| `home-ar.png` | Arabic (RTL) | rail on the right, mirrored header and cards, Arabic reading order |
| `names-en.png` | English (LTR) | master grid + right-hand editor, Arabic names aligned to their own script |
| `names-ar.png` | Arabic (RTL) | editor on the left, grid columns right-to-left, mixed names unchanged |
| `home-dark-en.png` / `names-dark-en.png` | English, dark | dark theme with readable surfaces and checkboxes |
| `home-ar-dark.png` | Arabic, dark | dark theme in RTL |
| `responsive-home-1440x900-ar.png` | Arabic | 1440 × 900 layout |
| `responsive-names-1280x720-en.png` | English | 1280 × 720; grid headers legible, long names tooltip |
| `responsive-documents-1920x1080-en.png` | English | 1920 × 1080 layout |

Older Phase 3 captures remain in `D:\DawatiForensics\working\ui-evidence\`.

Observed: names read in logical order in both modes; no reversed words; the five name parts
keep their order; the honorific columns keep their position; the status bar count is not
mirrored incorrectly. The Arabic rail, active indicator and icons all move to the right edge.

## 4. Known gaps and risks

| Gap | Consequence | Closes with |
|---|---|---|
| No automated IME/composition test | Arabic keyboard input and composition are untested on this machine; clipboard paste is verified, composition is not | A recorded manual pass with an Arabic IME, or a UIA composition test |
| Caret at a script boundary while typing | Paste/backspace/select/replacement caret offsets are now asserted, but rapid editing at the Arabic/Latin boundary is not | A focused boundary test with arrow keys, or switch to a fixed-direction editor per field if instability is observed |
| Screen-reader narrative not recorded | Narrator/NVDA reading order in RTL is unverified | A recorded Narrator pass in both languages |
| No full keyboard-only walkthrough | Tab selection works via UI Automation, but every tab has not been traversed by keyboard alone | One UIA walkthrough per tab |
| 100 % / 150 % scaling and high contrast | Not tested; the host is 125 % and changing it needs a sign-out | A separate scaling/high-contrast pass |
| PDF text layer uses presentation forms | Copy/search of Arabic in the Edge PDF is not faithful; 0/25 stored names were findable in either order. Visual output is correct. A Word DOCX → PDF path was measured to have base letters | See `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`; owner decision on a second backend |
| Arabic-Indic vs Latin digits | Both are treated as neutral and inherit the container; no preference is stored | Owner decision if a digit style is required in print |
| Mixed-script run splitting | Relies on the platform bidi algorithm per field; no per-run isolation for an identifier embedded in a name | Add explicit isolates (`U+2066..U+2069`) only if a concrete misordering is observed |

## 5. What this audit does not claim

- That every control has been exercised with a physical Arabic keyboard.
- That Narrator/NVDA announces every field in the correct order.
- That the PDF text layer is searchable (it is not).
- That a screen reader user can complete every workflow unaided.

Those are listed as gaps above, not as completed work.
