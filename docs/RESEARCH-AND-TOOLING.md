# Research notes and candidate tools

**Research date:** 2026-11-30. Re-check versions, maintenance state, licensing and compatibility before adoption.

## 1. PowerBuilder source recovery candidates

### PB DevKit — first candidate to test

Repository: https://github.com/sugitter/pb-devkit

Its current README claims support for **PowerBuilder 5 through 12.6**, ANSI and Unicode, and advertises PBL/PBD parsing, object listing, source export, EXE/PBD extraction and DataWindow SQL analysis. It now describes a Rust-core / CLI / Tauri desktop architecture; its older Python 1.x line is described as no longer actively maintained. The repository is small, so treat its version claim as a candidate, not proof. Test against this exact PB6 `MARRIAGE.PBL` and `marriage.pbd`, compare the 103/91 object inventories, and cross-check extracted scripts. Use parse/info/list/export/decompile read-only paths only; do not use write-back/pack functions on the source libraries.

### PblDump — PB6-focused legacy utility

Project/home page: https://sqlbatch.com/pd/  
Reference/description: https://pblib.com/knowledge-base/pbldump/

PblDump describes itself as a viewer/exporter that does not modify PBL files and reports support for PowerBuilder 6 and later. Its stated operating systems are Windows NT/2000/XP/9x/ME, so it is old software and must be tested only in an isolated VM. It can be a useful cross-check of PB6 object listings and exports, but it is not the primary source of truth if its output is incomplete.

### PowerBuilder 6 Library Painter / export

Use the actual PowerBuilder 6 IDE in a disposable legacy VM as the authoritative fallback for source export and visual inspection. Newer PowerBuilder IDEs may require an explicit migration of old libraries and can alter the library copy. Do not migrate the only copy. Export sources from PB6 without writing them back, then use a copy for any newer IDE migration experiments.

### Other extractor references

- `peter1wong/pblSourceExtractor`: https://github.com/peter1wong/pblSourceExtractor — README says the original was PB8 and revised for PB12.6, not PB6; do not assume it supports this project.
- Ispirer PBExtractor guide for PB6.x–7.x: https://wiki.ispirer.com/sqlways/powerbuilder/extracting-source-from-powerbuilder-6x-7x-files — documents a PB6-based export procedure. It is an alternate route if the PB6 IDE is available; validate the supplied code/tools and licensing.

## 2. SQL Anywhere / Sybase migration resources

- SAP, “Upgrades of Version 9 and Earlier Databases”: https://help.sap.com/docs/SAP_SQL_Anywhere/a3e900ad39b94d689987e838835f39fe/81591cfe6ce210149f0889139dc8d91f.html
- SAP, “Upgrade Utility (`dbupgrad`)”: https://help.sap.com/docs/SAP_SQL_Anywhere/61ecb3d4d8be4baaa07cc4db0ddb5d0a/813e1ef46ce21014ba8c91a0c9e0ae82.html
- SAP, “Database Rebuilds”: https://help.sap.com/docs/SAP_SQL_Anywhere/e38b2f6217f24bdb90a3ff8ae57b1dd5/8184a0196ce210148e44c2c2c08aa7b0.html
- SAP support, `dbunload` rebuild steps: https://help.sap.com/docs/SUPPORT_CONTENT/sqlany/3362971211.html

The key guidance: version 9.0.2 and earlier need unload/reload for a SQL Anywhere 17 destination; `dbupgrad` alone cannot perform that jump. Use version-matched tools and keep source files unchanged. Since this archive contains SQL Anywhere 5.0 setup media, exact v5 compatibility needs a disposable test.

## 3. Arabic/RTL and document-rendering warnings

- Avalonia official localization docs describe `FlowDirection.RightToLeft` and culture-aware layout: https://docs.avaloniaui.net/docs/app-development/localizing
- AvaloniaEdit open issue describes RTL text inversion: https://github.com/AvaloniaUI/AvaloniaEdit/issues/401
- Avalonia core text-rendering issue (closed) recorded RTL punctuation/letter/diacritic problems: https://github.com/AvaloniaUI/Avalonia/issues/21232
- QuestPDF issue describes reversed digits in Arabic RTL content and mixed RTL/LTR text: https://github.com/QuestPDF/QuestPDF/issues/445
- OOXML `w:bidi` / `w:rtl` schema reference: https://ooxml.org/wordml/

These reports demonstrate why the exact renderer and controls must be tested. Do not blindly choose a document library because it has an RTL property. Require a fixture that includes Arabic, English, Latin digits, Arabic-Indic digits, parentheses and punctuation.

## 4. OpenCode / OMO Slim project-local setup

- Project-local config and safe-trust guidance: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/project-local-customization.md
- Current config schema and custom agent shape: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/configuration.md
- Skill discovery and `skills_include_local`: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/skills.md
- Slim skill reference: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/src/skills/oh-my-opencode-slim/SKILL.md

This package therefore uses `.opencode/oh-my-opencode-slim.jsonc`, `.opencode/oh-my-opencode-slim/orchestrator_append.md`, and `.opencode/skills/<name>/SKILL.md`. It does not modify global configuration. Project-local configuration is executable agent behavior: review and trust it before use.

## 5. GitHub / Reddit / developer forum signal

- GitHub PB DevKit's README claims PB5–PB12.6 support and source/DataWindow extraction. This is a useful candidate to test, not independent proof that the app's PBL exports completely.
- GitHub PblDump references describe PB6+ viewer/export support and non-mutating behavior. Test only in a legacy VM.
- Stack Overflow discussion on opening PowerBuilder 6.5 source with a later IDE discusses exporting via Library Painter or PBL Peeper and warns that old/new IDE migration is not a trivial backward-compatible operation: https://stackoverflow.com/questions/4602149/opening-powerbuilder-6-5-source-files-in-powerbuilder-11
- Reddit's `r/AskProgramming` thread about leaving PowerBuilder 11.5 discusses the trade-offs between rewriting, generating a C# API and retaining/moving business logic. It is a single 2020 thread, not a statistical consensus; the practical takeaway is to document workflows and data first rather than assume a one-click migration: https://www.reddit.com/r/AskProgramming/comments/hc2lxa

No forum anecdote should overrule exact source/database evidence, official SAP migration requirements or a test on a copy of this application.

## 6. Recommended OpenCode research behavior

Use connected tools only after checking their real names and permissions:

- **GitHub MCP:** search source-extraction candidates, issues, maintenance state, recent commits, licenses, open RTL bugs and exporters. Prefer exact code/docs from the repo; never publish private app data.
- **Context7 MCP:** retrieve current .NET, Avalonia, EF Core, SQLite, Open XML SDK and document-renderer docs before coding. Pin the package version used by the project.
- **FigCraft MCP:** explore accessible layout hierarchy, design tokens, icon usage and prototype screens; ensure all visuals correspond to real actions and are translated in both locales.
- **Web/forums:** seek primary sources and actual reproduction details. Community posts help discover edge cases; do not treat them as authoritative version compatibility statements.
