# Dawati (دعوتي) — Legacy Marriage Invitation System Modernization

**Purpose:** rebuild the legacy Marriage Invitation / Name Arrangement desktop application as a modern, bilingual, cross-platform business application while preserving every verified workflow, historical record, and print layout that still matters.

This folder is an **OpenCode + oh-my-opencode-slim project starter and implementation specification** based on a static inspection of the supplied `Ogapp(1).zip` archive. It is not the rebuilt application, and it does not contain the historical database or PowerBuilder binaries.

## Implemented application — DawatiHub by Deveg

The working replacement now lives in this repository as **`DawatiHub.sln`**:

| Project | Purpose |
|---|---|
| `src/DawatiHub.Domain` | Entities, Arabic search normalisation, name composition, validation, serial rules |
| `src/DawatiHub.Application` | Use cases (`CategoryService`, `FamilyService`, `NameService`, `SelectionService`, `SerialService`, `SearchService`) |
| `src/DawatiHub.Infrastructure` | SQLite store, backup/restore, legacy `dbunload` CSV importer |
| `src/DawatiHub.Documents` | Document model, HTML + DOCX renderers, Edge PDF exporter, report builders |
| `src/DawatiHub.Desktop` | WPF shell (`net10.0-windows`), Arabic/English UI, WebView2 preview |
| `src/DawatiHub.Migration` | Non-shipping CLI: `import`, `stats`, `verify`, `reconcile`, `export` |
| `tests/DawatiHub.Tests` | xUnit suite (71 tests over synthetic fixtures) |

```powershell
dotnet build DawatiHub.sln
dotnet test  DawatiHub.sln
dotnet run --project src\DawatiHub.Desktop
```

First run asks for العربية or English and stores the choice in
`%LOCALAPPDATA%\DawatiHub\settings.json`.

Architecture decisions and evidence: `docs/adr/0001-wpf-desktop-shell.md`,
`docs/adr/0002-sqlite-local-store.md`, `docs/adr/0003-archive-instead-of-delete.md`,
`docs/adr/0004-previewable-renumber.md`, `docs/PDF-ENGINE-DECISION.md`,
`docs/DAWATIHUB-ARCHITECTURE.md`, `docs/MIGRATION-REPORT.md`,
`docs/TEST-EVIDENCE.md`, `docs/KNOWN-LIMITATIONS.md`.
Detailed parity and audit records: `docs/FEATURE-PARITY-MATRIX.md`,
`docs/MISSING-FEATURES.md`, `docs/LEGACY-BEHAVIOUR-REFERENCE.md`,
`docs/PRINT-PARITY-REPORT.md`, `docs/RTL-UI-AUDIT.md`, `docs/ENVIRONMENT-REPORT.md`.
The Avalonia preference below is superseded by ADR 0001 (WPF on .NET 10).

> Current known gaps that block a "finished" claim: the Arabic **PDF text layer is not
> search/copy-faithful** (Edge writes presentation forms; DOCX/HTML are faithful), Word
> visual review, envelope paper size, physical label calibration, the source-snapshot choice,
> label-variant content layouts and packaging. The 97 legacy label stocks are decoded and
> offered as presets. See `docs/MISSING-FEATURES.md` and `docs/KNOWN-LIMITATIONS.md` before
> promising production readiness.



1. Extract this folder into a clean project directory named `Dawati`.
2. Open that directory in OpenCode. Review and trust the project-local `.opencode/oh-my-opencode-slim.jsonc` before allowing it to run; project-local agent configuration and prompts affect agent behavior.
3. Ask the orchestrator to read `AGENTS.md`, `docs/LEGACY-ARCHIVE-ANALYSIS.md`, `docs/LEGACY-DATABASE-ANALYSIS.md`, `docs/FEATURE-TRACEABILITY.md`, and `docs/OPEN-QUESTIONS.md` before editing anything.
4. Use `docs/STARTUP-PROMPT.md` as the initial OpenCode instruction.
5. Keep the original ZIP and every database variant outside the Git repository. Place forensic copies in a separately protected workspace only when the migration work begins.

## What the archive shows

- The old application is a **PowerBuilder 6.0, 32-bit Windows desktop application** (`marriage.exe`, `MARRIAGE.PBL`, `marriage.pbd`).
- Its database is a **Watcom / Sybase SQL Anywhere-era database**. The ZIP includes the SQL Anywhere 5.0 installer and tools. The exact database engine version and its live schema still need confirmation by opening a disposable copy with a compatible engine.
- The recovered business workflow includes category and subcategory maintenance, multi-part names, selection/marking, serial-number gap reporting and fill, and print/preview layouts for main lists, indexes, labels and envelopes.
- The archive contains three distinct database byte-versions, not one safely interchangeable file. See the hashes and file map in `docs/LEGACY-ARCHIVE-ANALYSIS.md` and `docs/ARCHIVE-MANIFEST.csv`.
- The old application has a static database credential embedded in its application library. The actual credential is intentionally **not repeated** in this package.

## Proposed name and technical direction

**Dawati (دعوتي)** is the proposed product name; confirm branding before public release.

The recommended implementation starting point is **C# / .NET 10 LTS + Avalonia UI 12.x + SQLite for local-first use**, with a storage abstraction so a future multi-user deployment can use a central PostgreSQL service if required. This is an architecture decision to validate, not permission to assume that every platform or Arabic text case already works. Arabic/English mixed-script rendering, keyboard input, print output and PDF/DOCX parity are mandatory early technical spikes. See `docs/ARCHITECTURE-AND-STACK.md`.

## Important safety boundary

**Do not** run `marriage.exe`, the legacy installer, or old database utilities on the everyday workstation just to see what happens. Do not let an agent open, repair, upgrade, unload, rename, overwrite, delete, or otherwise mutate the supplied database files. Work only on a separately copied forensic image, preferably in an isolated 32-bit Windows VM with snapshots. Preserve SHA-256 evidence before and after every operation.

The original archive is not included here. No customer, family, invitation, or company records are included in this starter ZIP. Do not upload the database, its exports, PBL/PBD/EXE/DLL files, or credentials to GitHub, FigCraft, an LLM, or any external service.

## Existing GitHub repository and privacy

The user has already created `https://github.com/shambrain/Dawati`. It was inspected on 2026-11-30 and was **public**, with only a minimal README in the remote tree at that time. Do not run a repository-creation script. Confirm the current remote state before pushing. Because the legacy application contains personal names and historical invitation records, never commit databases, record exports, legacy binaries, installers, archives, credentials, logs or private source material. Consider making the repository private before adding non-public business material; do not change visibility automatically.

## Existing local legacy folders

The user's existing local repository is `C:\Users\shambrain\Documents\GitHub\Dawati`, with three user-reported source folders: `marriage-apr24`, `marriage-oct23`, and `PB6-SQLANY`. Their actual contents were not available to this package-generation environment. OpenCode must inventory each independently before coding, hash every file, compare variants by content, and preserve all originals. See `docs/LOCAL-SOURCE-FOLDERS.md`.

## Package contents

- `AGENTS.md` — persistent project rules for OpenCode.
- `.opencode/oh-my-opencode-slim.jsonc` — project-local specialist agents.
- `.opencode/skills/*/SKILL.md` — repeatable forensic, database, UX, document and QA workflows.
- `docs/` — source findings, inferred schema, feature map, technical decisions, migration procedure, quality gates and unresolved questions.
- `docs/LOCAL-SOURCE-FOLDERS.md` — first-pass inventory and reconciliation plan for the three local source folders.
- `docs/OPENCODE-OMO-SLIM-CONFIGURATION.md` — verified configuration model and validation steps.
- `docs/ARCHIVE-MANIFEST.csv` — SHA-256/size manifest for every outer ZIP member and each nested application ZIP member. It contains metadata only, not database records.

## Evidence confidence labels

- **Confirmed from archive:** directly supported by file headers, configuration text, recovered object names, or SQL/DataWindow strings.
- **Strong inference:** behavior inferred from multiple application objects or embedded SQL strings; validate against exported PowerScript and a working copy.
- **Unknown / not verified:** requires a live database/catalog query, original operator knowledge, or visual comparison of the legacy application. Never silently promote an unknown to fact.

## External references

- SAP SQL Anywhere: [Upgrades of Version 9 and Earlier Databases](https://help.sap.com/docs/SAP_SQL_Anywhere/a3e900ad39b94d689987e838835f39fe/81591cfe6ce210149f0889139dc8d91f.html)
- SAP SQL Anywhere: [Upgrade Utility (`dbupgrad`)](https://help.sap.com/docs/SAP_SQL_Anywhere/61ecb3d4d8be4baaa07cc4db0ddb5d0a/813e1ef46ce21014ba8c91a0c9e0ae82.html)
- OMO Slim: [Project-local customization](https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/project-local-customization.md)
- OMO Slim: [Configuration reference](https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/configuration.md)
- OMO Slim: [Skills](https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/skills.md)
