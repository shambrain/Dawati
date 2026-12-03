# Project state report — Dawati forensic intake

**Generated:** 2026-11-30T13:13Z (inventory) / 2026-11-30T13:40Z (this report)
**Prepared by:** Orchestrator, phase 1 (forensic intake)
**Working directory verified:** `C:\Users\shambrain\Documents\GitHub\Dawati`
**Repo root confirmed:** yes — `AGENTS.md`, `docs/`, `.opencode/`, and the three legacy source folders are present at that exact path.

Every finding carries a confidence label: **CONFIRMED** (byte/hash-proven), **STRONG INFERENCE** (multiple converging signals), **UNKNOWN** (insufficient evidence), **BLOCKED** (requires unavailable engine/VM/owner input).

---

## 1. Repository state

| Item | Result | Confidence |
|---|---|---|
| `.git` directory present | **No** | CONFIRMED |
| `git status` | fails: *not a git repository (or any of the parent directories)* | CONFIRMED |
| Git installed | 2.52.0.windows.1 | CONFIRMED |
| Parent-directory repo search | no `.git` from the project root up to the drive root | CONFIRMED |
| Branch / HEAD / remotes | **none — no repository exists locally** | CONFIRMED (absence) |
| Working tree modified/untracked files | not applicable (no index) | CONFIRMED |
| Remote `https://github.com/shambrain/Dawati` reachability | **NOT VERIFIED** — no GitHub MCP tool is connected in this session; the configured `github` MCP server is not exposed as a callable tool | BLOCKED |

### Discrepancy with the project documentation

`AGENTS.md` and `docs/STARTUP-PROMPT.md` state that the working repository already exists at this path with remote `https://github.com/shambrain/Dawati`, and instruct agents to inspect `git status`, remotes and branch before changing anything.

**What is actually true:** this directory is a plain folder, not a Git working tree. It was populated at `2026-11-30 12:54Z` (all file *creation* times cluster there), which is consistent with an extraction of the starter package plus the three legacy folders rather than a clone.

Consequences, stated plainly:

1. **No history exists locally, so no history can be damaged** — the `git reset --hard` / `clean` / force-push prohibitions are currently moot but remain binding for the future.
2. **There is no protection either.** Nothing prevents an accidental `git init` followed by a broad `git add .` from staging 121 MB of databases, PowerBuilder libraries and legacy binaries. The `.gitignore` is the only control, and it must be verified *before* any repository is initialised.
3. **Remote visibility is unknown, not "public" and not "private".** The 2026-11-30 observation in `AGENTS.md` is a historical note from the package author, not a live check. It must be re-verified by the owner in a GitHub session before any push.
4. Do **not** run `git init` here as part of this phase. Repository creation is a deliberate owner decision (see next safe step).

---

## 2. Tooling actually available (verified this session)

| Tool | Version | Evidence | Status |
|---|---|---|---|
| .NET SDK | 10.0.402 (also 8.0.422) | `dotnet --version`, `dotnet --list-sdks` | CONFIRMED — .NET 10 LTS target is installable/buildable here |
| .NET runtime | 10.0.13 (latest line: 10.0.15) | `dotnet --list-runtimes` | CONFIRMED — two security patches behind |
| Python | 3.14.3 | `python --version` | CONFIRMED — used for all binary parsing |
| Node.js | 24.13.1 | `node --version` | CONFIRMED |
| Git | 2.52.0.windows.1 | `git --version` | CONFIRMED (no repo) |
| 7-Zip | present at `C:\Program Files\7-Zip\7z.exe` | path probe | CONFIRMED (not used; .NET zip APIs were sufficient and safer) |
| PowerShell | 5.1 (Windows PowerShell) | execution host | CONFIRMED |
| SQL Anywhere engine (`dbeng*`, `dbunload`, `dbinfo`) | **NOT on PATH**, but **a full SQL Anywhere installation exists at `C:\sqlany50`** | `Get-Command` (PATH) + directory inspection | **CORRECTED in Phase 2A** — Phase 1 recorded "not installed"; see `PHASE-2A-EVIDENCE-ADDENDUM.md` Correction F. Running it on the host remains prohibited. |
| Host OS | **Windows 10 Pro 20H2, build 19042.985** | `Win32_OperatingSystem` + registry | CONFIRMED — **unsupported by .NET 10**; see `TECHNICAL-DECISIONS.md` §3 |
| PowerBuilder IDE / Library Painter | **not installed** | no Sybase/PowerBuilder install directories | CONFIRMED absent |
| GitHub MCP | configured in global `opencode.json` under `mcpServers` but **no github tool is exposed** | tool catalog | BLOCKED |
| Context7 MCP | connected; `context7` `resolve-library-id` / `query-docs` available **to the Orchestrator** | tool catalog | CONFIRMED — specialist subagents reported no callable Context7 tools in their own sessions, to be aware of when delegating research |
| FigCraft MCP | connected (`figcraft`, `figcraft-grm`) | tool catalog | CONFIRMED (not used in phase 1 — no UI work permitted) |

**Implication:** full SQL Anywhere schema inspection is **BLOCKED** on this host by policy *and* by absence of the engine. PowerBuilder source recovery must be done with a purpose-built read-only parser, or in an isolated VM with PowerBuilder 6.

---

## 3. OpenCode / OMO Slim configuration validation

### Components present

| Component | Path | Status |
|---|---|---|
| Project OMO config | `.opencode/oh-my-opencode-slim.jsonc` | present, parses as JSONC |
| Custom agent prompts | `.opencode/oh-my-opencode-slim/*.md` | 9 of 9 specialist prompts present |
| Project skills | `.opencode/skills/<id>/SKILL.md` | 8 of 8 present |
| Installed OMO Slim | `oh-my-opencode-slim@3.0.6` (npm global) | CONFIRMED |
| Installed schema | `%APPDATA%\npm\node_modules\oh-my-opencode-slim\oh-my-opencode-slim.schema.json` | CONFIRMED |

### Schema conformance — PASS

Validated with `reports/validate-omo-config.py` against the schema shipped with the installed 3.0.6 package (`additionalProperties: false` for agent objects).

- Top-level keys used (`agents`) — allowed.
- All 9 specialist agents use only schema-permitted keys: `description`, `model`, `variant`, `skills_include_local`, `orchestratorPrompt`. No unknown keys.
- Orchestrator block uses `skills_include_local` + `skills_add` — both permitted.

### Project skills discovered — PASS

All 8 project skill ids are present **and** were visible to this session as loadable skills:

`a4-document-exports`, `bilingual-arabic-ux`, `database-preservation`, `legacy-forensics`, `migration-reconciliation`, `powerbuilder-workflow-porting`, `quality-gates`, `security-and-release`

### Model references — **FAIL (blocking defect)**

All nine specialist agents are pinned to **`deepseek/deepseek-flash`**.

- No provider named `deepseek` is connected. The connection reports exactly two providers: `opencode-go` (26 models) and `opencode` (46 models).
- The model id `deepseek/deepseek-flash` therefore resolves to nothing.
- **Proven, not theorised:** the first delegation attempt for `powerbuilder-miner` and `database-guardian` failed with
  `Model "deepseek/deepseek-flash" is not available. Use the models tool to see what is available.`

**Workaround used in this phase:** every delegation passed an explicit `model` override (`opencode-go/deepseek-v4.1-flash#high`), which succeeded. Agent *identities, prompts and skills* were unaffected — only the model binding was overridden per call.

**Recommended one-line fix (not applied — owner decision, and it is project-local so it does not violate the "never modify global config" rule):**

```jsonc
// .opencode/oh-my-opencode-slim.jsonc — for each of the 9 specialist agents
"model": "opencode-go/deepseek-v4.1-flash",
"variant": "high"
```

Also note: `.opencode/oh-my-opencode-slim/orchestrator.md` does **not** exist, while `orchestrator_append.md` does. That is consistent with the documented design (the append file augments the built-in orchestrator), but any reader expecting a full orchestrator prompt file should be told. Confidence: STRONG INFERENCE.

---

## 4. Legacy source folders — presence and shape

| Folder | Files | Bytes | Distinct hashes | Interpretation |
|---|---:|---:|---:|---|
| `marriage-apr24` | 136 | 52,280,696 | — | application + runtime + DB + nested ZIPs |
| `marriage-oct23` | 136 | 52,280,696 | — | same shape, same total size |
| `PB6-SQLANY` | 141 | 16,735,593 | 136 | two mostly-disjoint SQL Anywhere installer trees |
| **Total** | **413** | **121,296,985** | **210** | — |

`marriage-apr24` and `marriage-oct23` are **byte-identical in 135 of 136 files**. The sole difference is the root `MARRIAGE.DB`. See `CROSS-SNAPSHOT-COMPARISON.md`.

---

## 5. Data-safety status at end of this stage

- No original file was opened in write mode, renamed, moved, deleted or converted.
- All analysis ran against disposable copies in `C:\Users\shambrain\Documents\Dawati-Forensics\working-copies`, each verified against the manifest (73 files copied, 0 hash mismatches).
- No legacy EXE, DLL, installer or database utility was executed.
- Source hashes were re-verified after forensic work; see `HASH-VERIFICATION.md`.
- No credential value was read aloud, printed, hashed for display, or written into any report.

**Status: PASS (no mutation of originals detected).**
