# Initial prompt for OpenCode

Read `AGENTS.md` and every file under `docs/` before making changes. This is a preservation-critical modernization project. Begin with the `legacy-analyst`, `powerbuilder-miner`, and `database-guardian` agents. Do not write to, launch, connect writable to, upgrade, unload, repair, or otherwise alter any original archive, database, PBL/PBD, EXE, DLL or installer. Do not add any of those files or their contents to Git.

First produce a complete evidence ledger for the archive: enumerate every outer and nested file, verify the SHA-256 manifest, identify all distinct DB/PBL/PBD/EXE variants, export and catalogue the PowerBuilder objects from disposable copies, map every window/menu/DataWindow/event/SQL operation, and inspect the actual SQL Anywhere catalog using a matching legacy engine inside an isolated VM. The archive notes are a starting point, not a substitute for this work. Resolve the exact meaning of every important field and print option; label remaining facts Unknown.

Then create a feature-by-feature traceability matrix and a modern architecture decision record. Validate the .NET 10 LTS / Avalonia RTL approach with an early Arabic/English mixed-script prototype; if it fails, propose and test a better frontend before building the complete UI. Create a Visual Studio-compatible `Dawati.sln`, layered C# solution, automated tests, bilingual localization resources and both A4 PDF and editable DOCX output paths. Build vertical slices; preserve legacy behavior and data fidelity before adding enhancements. Never claim a migration or feature is complete without recorded evidence and tests.

Use the connected GitHub, Context7 and FigCraft MCP tools only when their actual available tool names/capabilities are confirmed. Research and cite primary documentation, and distinguish community suggestions from proven compatibility. Do not create or publish a public repository containing any company data. Report each phase with files changed, exact evidence, tests, gaps and next safe action.


## Existing local workspace and remote repository

The working repository already exists at `C:\Users\shambrain\Documents\GitHub\Dawati`, remote `https://github.com/shambrain/Dawati`. Do not run a repository-creation script. Inspect `git status`, remotes, branch and current tree before any change. The remote was observed as PUBLIC and nearly empty (only an 8-byte README at the time checked); confirm current state because it may have changed. Never force-push, reset, clean, or overwrite uncommitted work.

The local repository contains three existing source folders: `marriage-apr24`, `marriage-oct23`, and `PB6-SQLANY`. Begin by recursively inventorying all three, including nested archives, and produce SHA-256 manifests. Treat the first two as independent source snapshots until content comparison proves relationships. Treat the third as legacy toolchain/reference material. Never assume the folder names reveal database chronology or authority. Do not move, rename or edit source evidence.

Before coding, perform current source-based research. Read the latest OpenCode and OMO Slim docs and validate the project-local configuration against the installed OMO Slim version/schema. Then investigate PowerBuilder 6 extraction, SQL Anywhere version-specific unload/reload, cross-platform UI, SQLite durability/backup, Arabic Unicode/BiDi/font shaping, and searchable PDF plus editable DOCX generation. Build tiny isolated proof-of-concepts for risky technology choices. Record source URLs, exact versions, licenses, dates, test commands and results in `docs/RESEARCH-AND-TOOLING.md`.

The first work phase is analysis and evidence capture only: inventory, object extraction from disposable copies, schema inspection from disposable DB copies, workflow/report catalog, database variant reconciliation, and questions for the business operator. Do not begin migration or replace workflows until those findings are reviewed.
