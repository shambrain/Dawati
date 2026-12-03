# DawatiHub by Deveg

**DawatiHub (دعوتي) by Deveg** is the modernization and replacement project for the legacy PowerBuilder 6 Marriage / Name Arrangement application.

The purpose is to preserve the original application's verified business rules, historical data, Arabic wording, workflows and print behaviour while delivering a modern, maintainable Windows desktop experience.

> **Current state (2026-12-03):** Phase 3 forensic and engineering hardening is published. The application builds and the recorded suite passes **96/96 tests**. This is not yet a production-ready or visually equivalent replacement. The next development phase is the substantial modernization of the desktop UI, alongside the remaining document, data and owner-dependent release gates.

## Product and application

- **Product:** DawatiHub by Deveg
- **Desktop:** C# / WPF on `.NET 10` (`net10.0-windows`)
- **Data:** SQLite local-first store, with a storage abstraction
- **Preview:** WebView2 using the canonical HTML document model
- **Exports:** editable DOCX and fixed-page PDF
- **Languages:** Arabic RTL and English LTR, with mixed-script name support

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

The Phase 3 evidence records **96 passed, 0 failed, 0 skipped**, with a clean-clone build of zero warnings and zero errors. Re-run the build and tests on the current checkout before treating those figures as current machine results.

## Verified Phase 3 evidence

The published Phase 3 baseline is commit [`67ca01b`](https://github.com/shambrain/Dawati/commit/67ca01bb158d95360956b6ea7ec7284df4903159).

- **297/297 recovered PowerBuilder objects** have explicit dispositions: 201 reimplemented, 24 extended, 44 open, 16 blocked on owner evidence, and 12 not applicable.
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

1. **Desktop UI modernization:** the current WPF shell is still a functional baseline with a top header, nine-tab interface, basic cards, WrapPanels and standard WPF controls. It has not yet received the planned substantial modern desktop redesign. This is the next UI work phase.
2. **Original print visual parity:** no original PowerBuilder print artifact has yet been available for measured side-by-side comparison. Recovered geometry is not proof of visual equivalence.
3. **Arabic PDF text layer:** Edge-generated PDFs display Arabic, but the measured Unicode mapping is not copy/search-faithful. This remains a known FAIL.
4. **Label content layouts:** eight live variants remain open; stock geometry alone does not implement all content layouts.
5. **Physical print calibration:** printer-specific offsets and real stock calibration remain outstanding.
6. **Owner decisions:** envelope A4 versus C5 and confirmation of the source snapshot (including v10) remain open.
7. **Word visual review:** structural and round-trip checks exist, but owner review of representative DOCX documents remains pending.
8. **Accessibility and deployment:** Arabic IME, complete keyboard walkthrough, Narrator/NVDA, installer, code signing and deployment verification remain incomplete.

The full status is tracked in [`docs/MISSING-FEATURES.md`](docs/MISSING-FEATURES.md). A successful build or passing automated tests must never be used to claim that these release gates are closed.

## Immediate next phase

**Phase 4 — Modern desktop UI.** Modernize the existing WPF application into a polished, coherent, Windows desktop experience with clear navigation, a real design system, improved data-entry workflows, readable tables, accessible controls and complete Arabic RTL / English LTR support.

Keep all existing features and business logic. The modernization must not alter database meaning, stored names, legacy print geometry, report content or the PDF/DOCX document model. See [Phase 4 UI modernization directive](docs/PHASE-4-UI-MODERNIZATION.md).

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

