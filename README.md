# DawatiHub by Deveg

**DawatiHub (دعوتي) by Deveg** is the modernization and replacement project for the legacy PowerBuilder 6 Marriage / Name Arrangement application.

The purpose is to preserve the original application's verified business rules, historical data, Arabic wording, workflows and print behaviour while delivering a modern, maintainable Windows desktop experience.

> **Current state (2026-12-03):** Phase 3 forensic hardening, Phase 4.1 top navigation, the Phase 5 label-design/print-catalogue work and the fixed-coordinate A4 main list are implemented. The application builds and the recorded suite passes **118/118 tests**. This is not a production-ready or visually equivalent replacement: original print references, PDF text fidelity, physical calibration and several owner-dependent decisions remain open.

## Product and application

- **Product:** DawatiHub by Deveg
- **Desktop:** C# / WPF on `.NET 10` (`net10.0-windows`)
- **Data:** SQLite local-first store, with a storage abstraction
- **Preview:** WebView2 using the canonical HTML document model
- **Exports:** editable DOCX and fixed-page PDF
- **Languages:** Arabic RTL and English LTR, with mixed-script name support
- **Appearance:** compact horizontal top navigation with contextual sub-navigation, shared design system, Light and Dark themes

WPF is the accepted desktop-shell decision in [ADR 0001](docs/adr/0001-wpf-desktop-shell.md). Do not replace the UI framework without a separately tested, owner-reviewed architectural decision.

## Solution layout

| Project | Responsibility |
|---|---|
| `src/DawatiHub.Domain` | Domain entities, Arabic text handling, name composition, validation and serial rules |
| `src/DawatiHub.Application` | Category, family, name, selection, serial and search use cases |
| `src/DawatiHub.Infrastructure` | SQLite persistence, backup/restore and controlled legacy import |
| `src/DawatiHub.Documents` | Canonical document model, report builders, HTML/PDF and DOCX rendering |
| `src/DawatiHub.Desktop` | WPF desktop shell, bilingual UI and WebView2 preview |
| `src/DawatiHub.Migration` | Non-shipping migration and diagnostic CLI |
| `tests/DawatiHub.Tests` | Automated domain, persistence, migration, document and legacy-inventory tests |
| `tools/` | Non-shipping forensic, object-disposition, PDF and verification utilities |

Build and test:

```powershell
dotnet build DawatiHub.sln
dotnet test DawatiHub.sln
dotnet run --project src\DawatiHub.Desktop
```

The Phase 4 evidence records **100 passed, 0 failed, 0 skipped**, with a clean-clone build of zero warnings and zero errors. Re-run the build and tests on the current checkout before treating those figures as current machine results.

## Phase 4 desktop UI

The shell is no longer a nine-tab strip. It now has a compact five-area horizontal top bar
(Overview, Records, Preparation, Documents, System) with contextual sub-navigation, a shared design
system, Light/Dark themes and a mirrored Arabic layout. All nine destinations remain functional.

- Before/after and bilingual screenshots: [`docs/screenshots/phase4.1/`](docs/screenshots/phase4.1/)
- Navigation refinement report: [`docs/PHASE-4.1-NAVIGATION-REFINEMENT.md`](docs/PHASE-4.1-NAVIGATION-REFINEMENT.md)
- Implementation report: [`docs/PHASE-4-IMPLEMENTATION-REPORT.md`](docs/PHASE-4-IMPLEMENTATION-REPORT.md)
- Toolkit decision: [ADR 0005](docs/adr/0005-phase4-ui-toolkit-and-design-system.md)
- UI automation: 11/11 steps, including navigation persistence and Arabic/English switch
- Navigation probe: 10/10 in each language
- UI structure tests: 5 primary areas, 7 contextual pages, all nine destinations accessible

## Phase 5 print replication

The recovered DataWindow definitions and the live one-line label designs are now represented in the
product. **Exact original-vs-new print parity is still blocked** because no original PowerBuilder
printout is available on this machine.

- Fixed-coordinate main list (recovered `dwr_mainlist`, pagination, 5,001-record proof): [`docs/MAIN-FAMILY-LIST-REPLICATION.md`](docs/MAIN-FAMILY-LIST-REPLICATION.md)
- Print reference catalogue: [`docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md`](docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md)
- Parity matrix: [`docs/PRINT-PARITY-MATRIX.md`](docs/PRINT-PARITY-MATRIX.md)
- Environment/driver record: [`docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md`](docs/PRINT-ENVIRONMENT-AND-DRIVER-RECORD.md)
- Phase 5 report: [`docs/PHASE-5-PRINT-REPLICATION-REPORT.md`](docs/PHASE-5-PRINT-REPLICATION-REPORT.md)
- Implemented label designs: 5267 (Monotype Koufi 20 pt), 1x7 and 2 (MCS Arafat 24 pt), 2new
  (Simplified Arabic 23 pt); the 2-up `w_label3` remains owner-blocked.
- PDF Arabic copy/search remains **FAIL**; DOCX remains the text-faithful editable artifact.

## Verified Phase 3 evidence

The published Phase 3 baseline is commit [`67ca01b`](https://github.com/shambrain/Dawati/commit/67ca01bb158d95360956b6ea7ec7284df4903159).

- **297/297 recovered PowerBuilder objects** have explicit dispositions: 233 reimplemented, 24 extended, 0 open, 28 blocked on owner evidence, and 12 not applicable.
- The legacy label-stock catalogue contains **97 definitions**. Two defective A4 definitions are retained as evidence but excluded from offered presets.
- A recovered PowerBuilder margin-order defect was corrected and pinned by regression tests.
- Arabic/English direction handling has expanded automated coverage and UI Automation evidence.
- PDF diagnostics measured the remaining Arabic text-layer defect using three extraction implementations.
- The Word 2021 DOCX-to-PDF experiment is promising but is not yet the adopted PDF backend.
- Blend 18.12 is installed, but its verification found the seven solution projects unloaded; source editing worked, visual designer support was not established.

See:
- [PowerBuilder object disposition](docs/PB-OBJECT-DISPOSITION.md)
- [PDF text-layer diagnosis](docs/PDF-TEXT-LAYER-DIAGNOSIS.md)
- [Print parity report](docs/PRINT-PARITY-REPORT.md)
- [RTL UI audit](docs/RTL-UI-AUDIT.md)
- [Blend/WPF verification](docs/BLEND-WPF-VERIFICATION.md)
- [Known limitations](docs/KNOWN-LIMITATIONS.md)
- [Test evidence](docs/TEST-EVIDENCE.md)

## Current release gaps — do not mark complete

1. **UI verification depth:** the Phase 4 shell and all nine pages are implemented and pass the automated UI structure, localization and UI Automation checks. Owner visual review, Arabic IME composition, Narrator/NVDA, high contrast and 100 %/150 % scaling remain outstanding.
2. **Original print visual parity:** no original PowerBuilder print artifact has yet been available for measured side-by-side comparison. Recovered geometry is not proof of visual equivalence.
3. **Arabic PDF text layer:** Edge-generated PDFs display Arabic, but the measured Unicode mapping is not copy/search-faithful. This remains a known FAIL.
4. **Label content layouts:** six live one-line designs are implemented with their recovered fonts; `dw_labelx2`/`w_label3` remains blocked on the owner's stock/two-up confirmation. Dead 1×8/2×7 windows remain retired unless the owner confirms use.
5. **Physical print calibration:** printer-specific offsets and real stock calibration remain outstanding.
6. **Owner decisions:** envelope A4 versus C5 and confirmation of the source snapshot (including v10) remain open.
7. **Word visual review:** structural and round-trip checks exist, but owner review of representative DOCX documents remains pending.
8. **Accessibility and deployment:** Arabic IME, complete keyboard walkthrough, Narrator/NVDA, installer, code signing and deployment verification remain incomplete.

The full status is tracked in [`docs/MISSING-FEATURES.md`](docs/MISSING-FEATURES.md). A successful build or passing automated tests must never be used to claim that these release gates are closed.

## Next release gates

The UI modernization is implemented; the next release-critical work is not another redesign:

- obtain an original legacy print sample and complete the comparison package;
- decide the envelope size and the PDF backend (Edge print master versus Word as an optional
  text-faithful backend);
- calibrate a real printer and label/envelope stock;
- complete the owner's Word visual review and the Arabic IME/Narrator pass;
- package, sign and test install/upgrade/restore.

## Legacy data protection — non-negotiable

The original installed Marriage application and every original database variant are preservation-critical.

- Never open the original production database writable or run experiments against it.
- Never repair, upgrade, unload, rename, overwrite, delete or otherwise mutate original legacy files.
- Make and verify isolated working copies before any legacy execution or database operation.
- Retain source hashes and provenance; do not merge or deduplicate historical records without an explicit, evidence-based migration rule.
- Keep actual records, exported names, database files, PowerBuilder libraries, executables, installers, credentials and private evidence outside Git.
- Use synthetic fixtures for public tests and screenshots.
- Treat the retired embedded legacy credential as compromised; do not reproduce it.

## Repository and release hygiene

The repository is public. Publish sanitized source code, reusable tooling and carefully reviewed documentation only. Do not change repository visibility automatically, but review whether forensic inventory metadata is appropriate for a public repository.

Use feature branches, preserve all history, and use fast-forward updates where possible. Never force-push, reset away work or commit secrets and real company records.

