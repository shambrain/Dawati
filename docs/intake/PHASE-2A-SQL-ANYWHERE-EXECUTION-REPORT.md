# Phase 2A — SQL Anywhere execution report

**Answer: the engine was NOT executed. No database was opened by any engine.**
This document records exactly why, what was prepared, and what remains.

---

## 1. What was and was not executed

| Action | Performed? |
|---|---|
| `dbeng50.exe` started | **NO** |
| `dbinfo.exe` run | **NO** |
| `dbunload.exe` / `dbvalid.exe` / `isql.exe` run | **NO** |
| Any legacy binary executed on the host | **NO** |
| Any legacy binary executed in the VM | **NO** |
| Any `.DB` file opened by an engine | **NO** |
| Any `.DB` file parsed statically (read-only) | **YES** — see §3 |
| Original `.DB` modified | **NO** |

Binding constraint: the authorisation is **Option A — isolated execution only**. Nothing may run on the host. The isolated VM was built and booted (see `PHASE-2A-VIRTUAL-MACHINE-REPORT.md`) but could not be entered.

## 2. The exact blocker

VMware guest operations require guest OS credentials:

```
vmrun runProgramInGuest → Error: Command requires valid user name and password for the guest OS
```

`checkToolsState` returns `installed`, so VMware Tools is running and the guest is booted. The obstacle is purely authentication to the Windows XP guest.

Credentials were **not guessed**. Attempting passwords would be credential attacking and is outside the authorisation.

### What is ready and waiting
- Isolated VM with **no network adapter, no shared folders, no drag-and-drop, no USB** — configured and snapshotted (`S0-Isolated-Clean`).
- Both XP disks cloned and **SHA-256 verified** against the source.
- SQL Anywhere **5.5.03 build 1666** media present and hash-verified (141/141 files).
- Four disposable database copies with verified hashes.
- A written procedure with hash-before/hash-after attach measurement.

## 3. What was achieved without the engine

Static, read-only analysis of the database bytes produced real evidence:

| Finding | Confidence |
|---|---|
| Page size 2,048 bytes | CONFIRMED (8/8 independent field checks, Phase 1) |
| Four distinct byte-versions; page counts 2644/2644/1522/1687 | CONFIRMED |
| Schema identifiers `catg`, `subcatg`, `name`, `dberror` and every column name present **inside the database bytes** | CONFIRMED (presence) |
| PowerBuilder catalog tables `pbcattbl`, `pbcatcol`, `pbcatfmt`, `pbcatvld` present in the database | CONFIRMED (presence) |
| Catalog objects `systable`, `syscolumn`, `sysindex`, `systrigger`, `sysforeignkey`, `sysprocedure`, `syscollation` referenced | CONFIRMED (presence) |
| `syscheck` absent; views are `SYS.SYSVIEWS` | CONFIRMED from the engine's own 1997 help |
| Database charset is **not** self-described in plaintext (`cp1256`, `1256`, `unicode`, `iso8859` all zero occurrences); the single `arabic` hit is the font name `arial (arabic)` | CONFIRMED (absence) |
| `SYS.SYSCOLUMNS` view definition recoverable from the bootstrap | PARTIAL — 1 statement recovered |
| Logical content overlap between variants | See `PHASE-2A-LOGICAL-RECORD-RECONCILIATION.md` |

**None of this substitutes for the engine.** Types with certainty, nullability, keys, indexes, referential actions, trigger bodies, row counts and per-row values all still require execution.

## 4. The planned command set (prepared, not run)

Inside the isolated guest, from a directory containing the disposable copy and the engine:

```
dbeng50 <db> -n dawati -c 8M          :: start engine on a DISPOSABLE copy only
dbinfo  -d <db>                        :: read database metadata
dbvalid -d <db>                        :: integrity (read-only intent)
isql -q -c "..."                       :: SELECT-only catalog queries
dbstop -y                              :: clean shutdown
```

**Every switch above is UNVERIFIED for this build.** The first action in the guest must be to capture each utility's own `-?` output and correct these lines. Do not trust them as written.

### Mandatory protocol per database (will be enforced when unblocked)
1. Hash the master copy; create a **third** disposable copy from it.
2. Verify the copy's hash against the master.
3. Snapshot the VM (`S2-preattach-<variant>`).
4. **Hash → attach → hash** to measure whether the engine mutates the file merely by opening it. Record the verdict.
5. Run `SELECT`-only queries. **No** `UPDATE`/`DELETE`/`INSERT`/`ALTER`/`DROP`/`TRUNCATE`, no repair, no log truncation, no upgrade.
6. Shut down cleanly; hash every working file; record the delta.
7. Revert the snapshot before the next variant.

## 5. A correction to the Phase 2A warnings

Phase 2A flagged that `REFACTION` might be a real database trigger. That remains **unresolved** and is precisely what `SYS.SYSTRIGGER` is for. The engine's help confirms `SYSTRIGGER` exists in this build, so the question is answerable in one query once the lab runs.

Equally, the family-deletion semantics (block vs cascade) stay **BLOCKED** — the application's error message is consistent with a refusal, but only `SYS.SYSFOREIGNKEY` and `SYS.SYSTRIGGER` can settle it.

## 6. Verdict

**Database execution: BLOCKED.** Not by policy — policy was satisfied by building the VM — but by the absence of guest OS credentials.

**Independent work was not blocked and was completed** (engine provenance, document proof, Arabic acceptance, licensing review, security review). See `PHASE-2A-COMPLETION-REPORT.md`.
