# Phase 2A — Arabic acceptance results

**Full report:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\arabic-ux-phase2a\PHASE-2A-ARABIC-ACCEPTANCE-RESULTS.md`
**Harness (re-runnable):** `…\Dawati-Forensics\spikes\arabic-phase2a\run.ps1` → exit 0
**Totals:** 35 PASS · 1 FAIL · 1 BLOCKED (37 machine checks). Phase 1's 26/26 BiDi evidence preserved, not re-run.

---

## 1. The blocking question: arrow-key caret movement — RESOLVED

Phase 1 recorded a disagreement between two specialists: one measured caret behaviour that "contradicted the key", the other argued RTL keys legitimately move visually. **Both were describing different runs of the same string.** The dispute is closed by measurement.

**Avalonia moves by logical adjacency with a paragraph-direction sign.** All **152** measured transitions changed the index by exactly ±1 (or stopped at a paragraph edge), never more. So in an RTL paragraph `→` is index −1: visually *right* inside an Arabic run, visually *left* inside an embedded Latin run.

**Against a real Windows reference:** a WPF `TextBox` driven by genuine `KeyDown`/`KeyUp` events produced **identical results — 152/152 logical outcomes, 118/118 interior visual directions, Δx matching to 0.1 px.**

| Question | Answer |
|---|---|
| Is this an Avalonia defect? | **No.** It is platform-wide Windows behaviour. |
| Does it match WPF exactly? | **Yes** — measured, not assumed. |
| Does it meet an "arrow always moves visually" ideal? | **No** — 14 of 19 steps in an RTL field holding a mixed name, and 7 of 7 in an LTR field holding pure Arabic. |
| What is needed? | A **written product decision** on caret behaviour in mixed text. Not a library change. |

Measurement was validated three ways: caret x anchored to glyph edges, painted caret bar located in captured frames, and cross-implementation agreement. A control case proves the sign comes from the *field's* direction rather than window mirroring.

## 2. DataGrid — the version skew works

`Avalonia.Controls.DataGrid` **12.1.2** against Avalonia core **12.2.0** (no 12.2.0 DataGrid exists). All five checks **PASS**:

- boots and renders under the skew;
- RTL column mirroring correct (first column 680–900 px, filler 0–310, nothing clipped);
- cell text order matches **both** independent UBA references (19/19 characters);
- `F2` opens the editor with the exact logical text, typing Arabic does not reorder, `Enter` commits SHA-equal **without** an extra API call, `Escape` discards;
- truncation never alters the stored value.

**One real display defect found:** a 70 px column with `TextTrimming = None` shows only code points 53–61 of a 76-character name — **both ends cut, no ellipsis**. Stored data is unaffected, but the operator would see a fragment of a name with no indication. **Needs an ellipsis cell template.**

## 3. Backspace over a diacritic — the trigger is NOT typing

**Phase 2A's characterisation is corrected here, including an error in the orchestrator's own summary.**

Phase 2A reported that the caret could be parked between a base letter and its mark "reachable with `←`". **That was wrong**, and Phase 2A's own JSON said so (`caretReachableByArrowKey: false`) while its prose claimed otherwise. A contradiction between the data and the narrative was found and is now resolved in favour of the data.

What is actually true, from 62 measured gate verdicts:

| Finding | Measurement |
|---|---|
| The defect is real | 24 interior-caret cells tested; **7 strand a combining mark** — **all Backspace, never Delete** |
| **Keyboard cannot reach the trigger** | arrows, Ctrl+arrows, Home/End, and Shift+arrow-then-collapse were enumerated — **0 sequences** leave a collapsed caret inside a cluster |
| Windows behaves better | a real WPF `TextBox` **coerces the caret out of the cluster** (24 of 74 cells), which is why Windows never strands a mark |
| So the real hazard is **programmatic** | search-jump, replace, caret restoration — and possibly mouse click |

**Therefore the practical risk is much lower than Phase 2A implied**: an operator typing normally will not hit it. The exposure is code paths that place a caret programmatically.

### Mitigations — measured, not recommended
| Option | Orphans | Cost |
|---|---|---|
| M1 cluster-aware handler | 0 | **loses Undo**, forbids deleting a single harakat |
| M1b | 0 | keeps Undo |
| **M2** | **0** | **no cost found** |
| M3 mark filter | 7 orphans remain, 4/4 marks refused while typing | fails both gates |

**M2 is the cheapest measured option**, but no choice is made for the user.

## 3a. A new data-integrity finding: line endings differ by editor

`Enter` in a multi-line field stores **CR LF**, while pasted text containing LF **stays LF**. The same record therefore stores different bytes depending on how it was typed or pasted — which matters because **`full_name` is a key**. This is a data-normalisation decision, and it was measured rather than assumed.

## 4. Realistic record line — PASS

The actual recovered field shape was rendered: `mr` + `full_name` + `last_word`, including the **five literal spaces** the legacy printed between the name and the trailing honorific.

- 38 code units; five `U+0020` at indices 26–30 — the legacy spacing is preserved exactly.
- Typed round-trip is SHA-equal.
- No bidi control characters, no pre-shaped presentation forms, digits remain Latin.
- Visual order matches **both** python-bidi and bidi-js (5/5), and a reversed-order negative control correctly flags every entry.

## 5. IME — upgraded from BLOCKED to partial PASS

The first probe searched the wrong assembly and wrongly reported the API as absent. Corrected: it lives in `Avalonia.Base`. Driving `TextBoxTextInputMethodClient` exactly as a platform IME would: preedit reaches the presenter with exact code points, never mutates the stored value, supplies a real caret rectangle (`x=11 y=7 h=29.3`), commits exactly once, cancels cleanly mid-string — **5/5 PASS**.

**The OS side remains BLOCKED:** `WM_IME_*` messages, the candidate window and a real `ar-SA` keyboard layout require a human at a real window. A six-step procedure is provided. A headless harness cannot substitute for it.

## 6. Verdict for the UI decision gate

**Extension round: 56 PASS / 3 FAIL / 3 BLOCKED / 16 MEASURED over 62 gate verdicts — summarised as 18 acceptance checks: 13 PASS, 2 FAIL, 2 BLOCKED, 1 MEASURED.**

Also newly executed rather than carried forward:
- **Search and filtering:** 25/25 gates pass; stored values **SHA-identical before and after** each query; diacritic-insensitive matching is a separate key; `ة`/`ه` are not conflated.
- **Multiline RTL 7/7** and **ComboBox RTL 4/4** — previously untested, now measured.
- **Shift+arrow selection:** **80/80 logical extents identical to WPF**; visual comparison reported inconclusive (38/76) rather than forced.
- **Clipboard:** grid cell → TextBox → grid → model round-trip preserved.

> **ACCEPTED for the Arabic text path and the DataGrid, on Windows 10 — not rejected, and not fully proven.**

Conditional on five items:

1. A human performs the OS-IME test at a real window before the first Arabic data-entry release.
2. A **written product decision** on arrow-key behaviour in mixed text (evidence is complete; the choice is not technical).
3. A **written product decision** on diacritic deletion handling (four options, two proven mitigations).
4. An **ellipsis cell template** for the name grid.
5. A **CI golden test** for caret behaviour and grid-cell round-trip, so these cannot regress silently.

## 7. Still not tested

OS-level IME and keyboard layout · OS clipboard interop · screen readers (Narrator/UIA) · DPI and text scaling · ComboBox and multi-line RTL · DataGrid sorting, virtualisation and frozen columns · macOS and Linux · Win32 `EDIT`/RichEdit caret as a second Windows reference.

## 8. What this changes in the project record

| Phase 1 statement | Phase 2A position |
|---|---|
| "Backspace deletes one code unit and can leave an orphaned mark" | **Corrected** — requires the caret to sit between letter and mark; the simple description did not reproduce |
| "Arrow-key behaviour is DISPUTED" | **Resolved** — logical ±1 with paragraph-direction sign; identical to WPF |
| "DataGrid untested / version skew is a risk" | **Tested — passes**, with one display defect to fix |
| "IME BLOCKED" | **Partially proven** (framework client); OS IME still requires a human |
| "Avalonia Arabic fitness UNPROVEN" | **Accepted with conditions**, on Windows only |
