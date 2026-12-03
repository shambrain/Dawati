# Technical decisions — verified 2026-11-30

**Status: PROPOSED. Nothing is final.** Every decision below is gated on a proof-of-concept that has not yet passed.

**Sources:**
- `C:\Users\shambrain\Documents\Dawati-Forensics\reports\product-architect\STACK-VERIFICATION.md`
- `…\product-architect\ADR-001-ARCHITECTURE.md`
- `…\product-architect\version-matrix.csv`
- `…\document-engineer\PDF-DOCX-TECHNICAL-DECISION.md`
- Orchestrator's independent NuGet/nuspec re-verification (below)

---

## 1. Version matrix — independently re-verified by the Orchestrator

Queried directly against `api.nuget.org` rather than taken from an agent's summary:

| Package | Latest stable | Licence (from `.nuspec`) | `net10.0` asset | Decision |
|---|---|---|---|---|
| `Avalonia` | **12.2.0** | **MIT** | yes | pin 12.2.0 |
| `Avalonia.Controls.DataGrid` | **12.1.2** | MIT | built vs 12.1.0 | **risk** — no 12.2.0 exists |
| `Microsoft.EntityFrameworkCore.Sqlite` | 11.0.0 (latest) / **10.0.15** (.NET 10 line) | MIT | yes | pin **10.0.15**, not 11.x |
| `QuestPDF` | **2026.9.2** | `LICENSE.md` (source-available, *not* OSI) | yes | conditional |
| `DocumentFormat.OpenXml` | **3.5.1** | **MIT** | yes | pin 3.5.1 |
| `PDFsharp` | **6.5.0** | **`AGPL-3.0-only`** | yes | **ban** |
| `AvaloniaUI.DiagnosticsSupport` | 2.2.3 | **none declared** | yes | **BLOCKED** — no licence field *and* no licenceUrl |
| `Avalonia.Controls.TreeDataGrid` | 12.3.3 | **none declared** | yes | **BLOCKED** — same |

**Two packages declare no licence at all.** Verified directly from the `.nuspec`: `<license>` and `<licenseUrl>` are both absent for `AvaloniaUI.DiagnosticsSupport 2.2.3` and `Avalonia.Controls.TreeDataGrid 12.3.3`. That is not "MIT by association with Avalonia" — it is an absence of any stated grant. `DiagnosticsSupport` is a default part of the Avalonia project template, so it will land in the build unless deliberately removed. Both need either written clarification from the vendor or exclusion.

### Local runtime is behind the security baseline

| Item | Installed | Current | Gap |
|---|---|---|---|
| SDK | 10.0.402 | 10.0.404 | 2 patches |
| Runtime (`Microsoft.NETCore.App`) | **10.0.13** | 10.0.15 | 2 security patches |

Under Microsoft's support policy, running an out-of-date patch level forfeits "supported" status for a security fix already shipped. Cheap to fix; should be done before any further building.

### The one that would have caused real damage
`PDFsharp 6.5.0` ships `<license type="expression">AGPL-3.0-only</license>`. The widely repeated belief that "PDFsharp is MIT/free" is **false for 6.x**. Shipping it in a closed-source desktop product would oblige us to release our source. Same for `PDFsharp.MigraDoc`, `PdfSharpCore` (stale, stops at `net8.0`), and `itext` core.

**Consequence: no AGPL dependency may enter the product, directly or transitively. This needs a CI licence allow-list gate, not a policy paragraph.**

### "Avalonia 12.x" was actually correct
`docs/ARCHITECTURE-AND-STACK.md` proposed Avalonia 12.x. That claim **holds**: 12.2.0 is stable (published 2026-11-23), MIT, and ships a `net10.0` asset. This is one of the few proposals in that document that survived verification unchanged.

**But** `Avalonia.Controls.DataGrid` has **no 12.2.0** — newest is 12.1.2, compiled against 12.1.0. The name-grid is a core screen. This is a real binary-compatibility risk, not a formality.

## 2. .NET 10

| Fact | Value | Confidence |
|---|---|---|
| Support type | **LTS** | CONFIRMED (`release-type:"lts"`) |
| Support window | 2025-11-11 → **2028-11-14** | CONFIRMED |
| Installed SDK | 10.0.402 | CONFIRMED |
| Current patch | **10.0.404** | CONFIRMED — pin in `global.json` |
| .NET 11 | **STS**, not LTS | CONFIRMED — do not target for a business desktop app |

## 3. 🚨 Deployment blocker: the workstation OS is unsupported

Verified directly by the Orchestrator, not inferred:

```
Caption        : Microsoft Windows 10 Pro
Version        : 10.0.19042
Build          : 19042.985
DisplayVersion : 20H2
```

Windows 10 **20H2** left servicing in **May 2022** — roughly 4.5 years unpatched. Consequences:

1. **.NET 10 does not support this OS.** Microsoft's install page (checked 2026-11-30, `learn.microsoft.com/dotnet/core/install/windows`) states verbatim:

   > "Windows 10 support is limited to Long-Term Servicing Channel (LTSC) and Enterprise editions only."

   and its supported-OS table lists only **Windows 10 (21H2, 1809, 1607 LTSC/Enterprise)**. The machine is **Windows 10 Pro 20H2** — neither an LTSC/Enterprise edition nor a serviced build. So this is not a marginal "old patch level" issue: the whole Windows 10 Pro product line is outside the .NET 10 support matrix.
2. **Avalonia 12 places it in Tier 3 "commercial support only".**
3. **Security:** an unpatched OS holding personal invitation records is a risk independent of Dawati.
4. `docs/ARCHITECTURE-AND-STACK.md` never mentions the target OS at all — a material omission.

**This is an owner decision, not an engineering one.** It gates deployment planning and possibly the whole UI platform choice.

Note carefully what the support matrix implies: **upgrading to Windows 10 22H2 Pro would not fix it**, because .NET 10 supports only the LTSC/Enterprise Windows 10 editions. The realistic supported paths are:

- **Windows 11** (23H2 Enterprise/Education, 24H2, 25H2, 26H1), or
- a **Windows 10 LTSC/Enterprise** image, or
- formally accepting an unsupported runtime and recording that acceptance as a risk.

Dawati will *build and run* on the current machine — the spike proved that — but "it works on this PC" is not "it is supported on this PC", and neither is it "the business can rely on it for the next five years".

## 4. Stack decisions

| Layer | Decision | Status |
|---|---|---|
| Runtime | C# / .NET 10 LTS, SDK pinned 10.0.404 | **verified** |
| UI | Avalonia 12.2.0 (MIT) | **verified to restore/build/run headless**; RTL only partly proven |
| Local storage | SQLite via EF Core 10.0.15 + `Microsoft.Data.Sqlite` | **verified working** |
| Documents — PDF | QuestPDF 2026.9.2 (conditional on licence + fixtures) | **provisional** |
| Documents — DOCX | DocumentFormat.OpenXml 3.5.1 (MIT) | **provisional** |
| Fonts | Noto Naskh Arabic + Noto Sans, OFL 1.1, pinned by SHA-256 | proposed |
| Tests | xUnit + headless Avalonia + document golden tests | proposed |

### SQLite findings that change the design
- WAL **will not work on a network filesystem** — this closes the door on the "put the DB on the shared drive" idea permanently, and justifies the local-first decision.
- **Only one writer at a time.** Concurrent multi-user editing needs the future API/PostgreSQL path, not a shared file.
- Foreign keys: enforcement is off in the engine by default, but `Microsoft.Data.Sqlite` was **measured** to enable it (`foreign_keys=1`). Assert it explicitly rather than inheriting it.
- **`busy_timeout` defaults to 0** → instant `SQLITE_BUSY` on contention. This was missing from the original plan and must be set.
- **EF Core migrations rebuild tables.** That would silently drop hand-written triggers — including any legacy-parity trigger. Migration strategy must account for this.

## 5. Document engine

**PDF — QuestPDF 2026.9.2 (provisional, *not selected*).**
Rationale: only candidate combining native Arabic shaping (via its bundled native Skia/HarfBuzz stack), BiDi primitives, PDF/A-2u, mm-exact geometry, verified `ToUnicode` CMaps (upstream unit test exists), loud failure on missing glyphs/fonts, and a licence a small closed-source product can live with.

**Licence caveat the owner must answer:** QuestPDF is **source-available, not open source**. Community licence is free only under USD 1 M revenue **and** excludes government/public-sector and publicly traded companies. Otherwise USD 1,999 (Professional) / 4,999 (Enterprise).

**Rejected:**
| Engine | Why |
|---|---|
| PDFsharp / MigraDoc 6.5.0 | AGPL-3.0-only **and** no shaping/BiDi at all — we would be writing a text layout engine, and pre-shaped glyph runs break text extraction |
| iText core | AGPL, plus `pdfCalligraph` is a separate commercial add-on with a runtime licence component |
| Syncfusion 35.2.13 | no documented *native* Arabic shaping; their Arabic route is HTML→PDF |
| Hand-rolled SkiaSharp + HarfBuzz | means implementing bidi, line breaking, pagination, subsetting, ToUnicode ourselves |

**Fallback order if fixtures fail:** Chromium via Playwright 1.65.1 (MIT) → iText + pdfCalligraph (procurement). **Never** PDFsharp, rasterised pages, or drawing Arabic into an image.

**DOCX — DocumentFormat.OpenXml 3.5.1 (MIT).** No runtime licence, fully documented RTL surface. Verified element set:

`w:bidi` (section + paragraph) · `w:rtl` · `w:cs` · `w:rFonts/@w:cs` · `w:szCs` · `w:bidiVisual` (tables) · `w:pgSz` in twips.

**A4 in twips = `11906 × 16838`.** The ISO/IEC 29500 *example* value `11907 × 16839` equals 210.026 × 297.021 mm — **do not copy that example**; it is already 0.026 mm off.

**Text stays in logical Unicode order.** `w:bidi`/`w:rtl` tell Word to run the algorithm. Pre-reversing would render wrong *and* be unsearchable. This is the single most important DOCX rule.

## 6. RTL — what is actually proven

Two independent harnesses (headless Avalonia 12.2.0 + Skia on this Windows 10 build; and cross-checks against two separate UBA implementations in Python and Node) produced:

| Check | Result |
|---|---|
| `dotnet restore` / `build` on .NET 10 | **PASS** |
| Headless boot + frame render | **PASS** |
| Layout mirroring under `FlowDirection.RightToLeft` (`x=16 → 884` on 900 px) | **PASS** |
| Arabic literal codepoint round-trip (byte-exact; ADO and EF produce identical SHA-256) | **PASS** |
| **Unicode BiDi Algorithm ordering** — 13 fixtures, 26 comparisons, **0 disagreements**, against **two independent UBA implementations** | **CONFIRMED** |
| Arabic shaping: joining, lam-alef ligature, zero-advance marks, real Arabic-Indic glyphs | **CONFIRMED** — with ZWNJ **negative controls** (width 128.25 → 88.17; mark advance delta 0) |
| Bracket mirroring (3 pairs simultaneously) | **CONFIRMED** by render |
| Caret positioned adjacent to the correct glyph (7/7 cases) | **CONFIRMED** by render |
| Clipboard round-trip preserves logical order and adds no bidi control characters | **CONFIRMED inside Avalonia only**; OS-level clipboard interop **UNKNOWN** |
| Real input on a real headless `TextBox`: typing, caret placement, selection, undo, click-to-caret (15/15 samples within one character), copy+paste | **PASS** (Phase 1) — superseded by the Phase 2A suite below |
| **Arrow-key caret movement in mixed text** | **RESOLVED (Phase 2A)** — logical ±1 with paragraph-direction sign; measured identical to a real WPF `TextBox` (152/152 logical, 118/118 visual, Δx ≤ 0.1 px). Not an Avalonia defect; needs a written product decision. |
| **Backspace over a combining diacritic** | **CORRECTED (Phase 2A)** — Phase 1's simple description did **not** reproduce. One press removes one UTF-16 code unit. The real defect needs the caret *between* a letter and its mark (reachable with `←`); that stranded value does reach the bound model. Undo restores exactly. Two mitigations proven; choice is an owner decision. |
| **`Avalonia.Controls.DataGrid` 12.1.2 on core 12.2.0** | **PASS (Phase 2A)** — renders, RTL mirroring correct, cell text order 19/19 matches both UBA references, edit/commit/discard round-trips SHA-equal. One display defect: no ellipsis template, long names clip at both ends. |
| IME composition — framework client | **PASS (Phase 2A)** — preedit with exact code points, never mutates stored value, real caret rect, single commit, clean cancel (5/5). |
| IME composition — **OS level** (`WM_IME_*`, candidate window, `ar-SA` layout) | **BLOCKED** — requires a human at a real window. |
| Screen reader (Narrator/UIA), DPI scaling, window-chrome mirroring | **NOT TESTED** |
| macOS / Linux | **NOT TESTED** |
| Backup → **restore** | **NOT TESTED** (backup + `integrity_check` only) |

### The honest verdict

**Avalonia's text engine is good; its editing behaviour is unproven.** The rendering and ordering story is now genuinely evidenced — better than most teams ever establish before committing. But arrow-key navigation in mixed-direction text already shows behaviour that contradicts the key, and that is exactly the kind of defect a data-entry operator would hit hundreds of times a day.

Three relevant upstream issues remain open (`#18336`, `#18337`, `#21792`), plus `#22375` which is claimed fixed in 12.1.5 but still open.

**Avalonia is ACCEPTED for the Arabic text path and the DataGrid on Windows 10 — conditionally.** The text engine and the grid are evidenced; five conditions remain (OS-IME by a human, a written arrow-key decision, a written diacritic-deletion decision, an ellipsis cell template, and CI golden tests). One gate (G1) is green; RTL is green at the text layer and green-with-conditions at the editing layer.

## 7. A false "Arabic works" result that was caught

The interrupted spike contained **mojibake** — Arabic literals had become `O_O1U^Oc` instead of `دعوة`. Any conclusion of the form "the spike proves Arabic renders correctly" drawn from it would have been **false**. It was fixed and a codepoint assertion now prevents recurrence.

This is the exact failure mode this project is built to avoid, and it occurred inside our own tooling within one session. It argues for codepoint-level assertions in every Arabic test, not visual inspection.

## 8. Decisions explicitly NOT made

- No UI framework is frozen.
- No PDF engine is selected (licence eligibility unknown; fixtures unrun).
- No domain model, schema or migration design — schema is BLOCKED behind the engine.
- No printing parity claimed; nothing has been printed.
- No support window for Avalonia is published → recorded as UNKNOWN, not "N years".

## 9. Gates before architecture is considered settled

| Gate | Content | Status |
|---|---|---|
| G0 | Supported Windows floor decided | **RED** — 20H2 is unsupported |
| G1 | Restore + build + locked package graph | GREEN |
| G2 | DataGrid 12.1.2 against Avalonia 12.2.0 compatibility | **GREEN** (Phase 2A) |
| G3 | RTL/BiDi: UBA ordering, shaping, caret, grid cells | **GREEN with conditions** (Phase 2A) |
| G4 | Backup → restore round-trip | RED — untested |
| G5 | QuestPDF Arabic fixtures TF-01…TF-11, TF-15 | RED — unrun |
| G6 | DOCX TF-12/TF-13 incl. Word round-trip | RED — unrun |
| G7 | Print calibration on the real printer | RED — unrun |
