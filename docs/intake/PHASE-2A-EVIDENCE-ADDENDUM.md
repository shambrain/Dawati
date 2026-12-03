# Phase 2A — Evidence addendum and corrections to Phase 1

**Status:** authoritative corrections. The Phase 1 reports are **not edited**; they stand as the record of what was believed then. Where this addendum contradicts them, **this addendum governs.**

Each correction states: the original claim, why it was wrong or premature, the corrected position, and the evidence.

---

## Correction A — Physical page overlap is not logical record overlap

### What Phase 1 claimed
> "A-lineage and B/C-lineage: **separate record populations** … Of A-oct23's 1,810 main data pages, **4** appear in B. The 2007 pair and the 2025 pair share engine, schema and fixed structures but **not records**."
> — `DATABASE-VARIANTS.md` §3.3, `CROSS-SNAPSHOT-COMPARISON.md` §5

### Why it was wrong
That conclusion was drawn from **page-position** overlap: whether the same 2,048-byte block appears at the same place. That measure collapses to near-zero whenever records move, pages get reorganised, or a B-tree is rebuilt — none of which means the *records* are different. The method could not distinguish "different data" from "same data, different layout", yet the report drew a conclusion about data.

Phase 1 did label it STRONG INFERENCE rather than CONFIRMED, but the wording "separate record populations" is a factual claim about records that the method could not support. It also propagated into `PHASE-1-COMPLETION.md` as a headline finding.

### Corrected position
**Content-level comparison (Phase 2A) shows substantial logical overlap between the 2007 pair and the 2025 pair.** At a conservative long-string threshold (40+ characters, which is far less susceptible to shared vocabulary):

| Comparison | Shared long strings | % of B/C present in A |
|---|---:|---:|
| A-oct23 vs B | 750 | **90.6 % of B** |
| A-oct23 vs C | 750 | **90.9 % of C** |
| A-apr24 vs B | 741 | **89.5 % of B** |
| A-apr24 vs C | 741 | **89.8 % of C** |

And at the page level, Phase 1's 0.4 % becomes 199–204 pages sharing *identical content fingerprints* — still low, but the string evidence shows the low page figure is a layout artefact, not evidence of different records.

**Therefore: "separate record populations" is WITHDRAWN.** The evidence is consistent with A being a later state of the same record population, containing most of the 2007 content plus considerably more.

### What remains genuinely unknown
Whether A is a **descendant** of B/C (records carried forward) or a **recurring annual set** (the same families invited again, so the same names recur) cannot be settled by content comparison. Both produce high string overlap. This is **UNKNOWN** and requires row-level comparison with the engine.

### Residual uncertainty in the new method itself
The content method counts text runs recovered from pages, so:
- **Free space may retain deleted text**, inflating overlap. Overlap is therefore an **upper bound**.
- Text runs can be truncated by binary bytes inside a row, so a long name may be split into pieces.
- **A run is not a record.** Table boundaries and row boundaries are unknowable without the engine.

Confidence in the corrected position: **STRONG INFERENCE**. It is strong enough to withdraw the original claim; it is not strong enough to assert row-level identity.

---

## Correction B — All four variants, and B is a pilot only

Phase 1 examined all four byte-versions structurally, which was correct. What must be stated explicitly:

- **B is the engine-compatibility pilot** because it is the smallest (1,522 pages), has the best-dated provenance (2007-12-15 09:09:42, matching `BACKUP.BAT`), and is duplicated by hash so a copy can be sacrificed safely.
- **Being the pilot confers no authority.** No evidence makes B canonical, and two of B's content properties argue against it: it is the smallest and it is missing 151 distinct strings that C has.
- All four must be inspected independently after the pilot succeeds.

Corrected position: **no canonical database is selected, and B must not be described as authoritative.**

---

## Correction C — PowerBuilder source encoding is not database encoding

### What Phase 1 claimed
`POWERBUILDER-RECOVERY.md` §1 states: "**Encoding: Windows-1256, zero undefined codes.**" and then reasons: "This is important for migration: the legacy text is a single-byte Arabic code page, not UTF-8."

### Why this is imprecise
That finding is about **the decoded PowerBuilder object text** — the `.sra`, `.srw`, `.srm`, `.srd` exports. It says the *source files* are CP1256-compatible. It says nothing about:

- the **database's** code page,
- the database's **collation** (sort order, case sensitivity, accent behaviour),
- how `char(15)`/`char(130)` columns actually store and compare Arabic,
- whether the database was created with a different charset than the source.

### Corrected position
- **CONFIRMED:** the PowerBuilder source text decodes as CP1256 with zero undefined codes.
- **UNKNOWN / BLOCKED:** the database's character set and collation. These require the engine (`dbinfo`, catalog, database options).
- **Consequence for this phase's own analysis:** the content comparison in `logical-content-compare.py` decodes page bytes with `cp1256`. If the database actually uses a different single-byte code page, the recovered *strings* would differ from the true stored text. The **relative** comparison between variants remains valid because every variant is decoded identically — a systematic decoding error affects all four symmetrically. Absolute string recovery is therefore a decoding hypothesis, not a fact.

Any migration must treat the encoding decision as a **per-snapshot, evidence-backed decision recorded in the import ledger**, not as settled by the source encoding.

---

## Correction D — Family deletion must remain BLOCKED, not concluded

### What Phase 1 claimed
`DATABASE-VARIANTS.md` / `POWERBUILDER-RECOVERY.md`:
> "the application *expects a refusal* … **STRONG INFERENCE**"
and in `PHASE-1-COMPLETION.md`:
> "the 'silent cascade deletion' risk that the project brief anticipated is now **less likely than assumed**"

### What is actually established
- **CONFIRMED:** `REFACTION` does not appear in any recovered PowerBuilder object (0 occurrences across 297 entries, text and compiled strings, and across the whole `PB6-SQLANY` tree). It is not an application artifact.
- **CONFIRMED:** `w_maincat` pre-counts dependents and refuses deletion client-side.
- **CONFIRMED:** `w_subcat` does **not** pre-check names; it deletes and calls `update()`, and on failure shows "Can not delete, Relavant Data Exist!".

### Why the inference is unsafe
The error message is produced **after a failed `update()`**. That failure could equally be caused by:
1. a `FOREIGN KEY … ON DELETE RESTRICT` (blocks),
2. a `FOREIGN KEY … ON DELETE CASCADE` combined with some other constraint failure elsewhere in the same update,
3. a `SYSTRIGGER` that raises an error,
4. a referential-integrity action implemented by a stored procedure.

Only (1) matches "refuses". Nothing in the application distinguishes them.

### Corrected position
**BLOCKED.** The existence, type and behaviour of any database constraint or trigger on `subcatg` deletion is **UNKNOWN** until the catalog and `SYS.SYSTRIGGER` / `SYS.SYSFOREIGNKEY` are read with the engine.

The practical requirement does not change: Dawati must preview impact, default to archive, and audit — because we cannot prove the legacy behaviour either way, and destructive-by-default is unacceptable regardless of what the legacy did.

**The Phase 1 sentence "the risk is lower than assumed" is withdrawn.** The correct statement is: *the risk is unquantified.*

---

## Correction E — Credential handling and operational dependency

Phase 1's handling was correct and is preserved. Two additions:

1. **The credential is not a network service password.** Recovered connection parameters (`DBMS="ODBC"`, `Database="MARRIAGE.DB"`, `UserID="DBA"`, DSN `MARRIAGE`) describe an **embedded file database** opened through an ODBC driver, not a client/server login. The security consequence is that exposure risk is local-file-based rather than remote-authentication-based — but the account is `DBA`, full privilege.
2. **Rotating the database password would retire the legacy application.** The connect string is compiled into `marriage.exe` / `marriage.pbd` / `MARRIAGE.PBL`. Changing the database password would make the old application unable to open its own database, and it cannot be updated without PowerBuilder 6. This is an **operational** finding, not just a security one, and it means "rotate the credential" and "keep the legacy app usable" are mutually exclusive unless the legacy app is deliberately retired.

**Nothing was rotated, and no original credential was changed.** Rotation remains an owner decision with a written plan.

---

## Correction F — The SQL Anywhere engine is installed on this host, and its version is now CONFIRMED

### What Phase 1 and my Phase 2A environment report said
"SQL Anywhere engine: **not installed / not on PATH** — CONFIRMED absent."

### Why it was wrong
`dbeng50` is not on `PATH`, so a PATH probe returned nothing. But a **complete SQL Anywhere installation exists at `C:\sqlany50`** — 44 files including `win32\dbeng50.exe`, `dbinit`, `dbinfo`, `dbunload`, `dbvalid`, `dbupgrad`, `dblog`, `dbbackup`, `dbtran`, `dbstop`, `dbexpand`, `dbshrink`, `dbwrite`, `dberase`, plus `sademo.db` and the 2.5 MB help file.

**The exact engine version is now CONFIRMED from the executable's version resource** (read, not executed):

```
FileVersion     : 5.5.03 Build #1666
ProductVersion  : 5.5.03 Build #1666
CompanyName     : Sybase, Inc.
ProductName     : Sybase SQL Anywhere
FileDescription : SQL Anywhere Database Engine
LegalCopyright  : Copyright by Sybase, Inc., and its subsidiaries, 1988, 1997
```

`dbinfo`, `dbunload`, `dbvalid`, `dbinit` and `dbupgrad` all report the **same build**.

This converts the Phase 2A engine report's "5.5, STRONG INFERENCE / build BLOCKED" into **CONFIRMED: Sybase SQL Anywhere 5.5.03, build 1666.**

### The catalog names are now authoritative, not inferred
The installed 1997 help file (`dbeng50w.hlp`) documents the system catalog for *this exact build*. It confirms `SYS.SYSTABLE`, `SYS.SYSTABLEPERM`, `SYS.SYSCOLUMN`, **`SYS.SYSVIEWS`** (plural), `SYS.SYSTRIGGER`, `SYS.SYSFOREIGNKEY`, `SYS.SYSINDEX`, `SYS.SYSPROCEDURE`, `SYS.SYSDOMAIN`, `SYS.SYSUSERPERM`, and reports **zero occurrences of `SYSCHECK`**. The earlier assumption of `SYS.SYSVIEW`/`SYS.SYSCHECK` was wrong and would have failed in the lab.

(Curiosity worth recording: the database bytes contain a `syscharsets` view definition, yet the engine help does not index `syscharsets`. Do not assume it is a documented system view — query it only after `SYSTABLE` confirms it.)

### What this does NOT change — and the risk it creates
**Availability is not permission.** `AGENTS.md` rule 2 prohibits running legacy executables on this host, and the originals must never be opened in place. So:

- The VM lab is **still required**. A 5.5.03 engine sitting on the host does not license using it there.
- **The risk is now higher, not lower:** a working engine plus the `.DB` files in the same project tree means the databases are *openable in place* by anyone. The only thing protecting them is the `ReadOnly` file attribute plus discipline.
- The install timestamps are 1997-09-19 for the binaries; the *directory* was created **2026-06-22**, and all **44 files were written on 2026-11-30 between 12:59:33Z and 12:59:46Z** — that is, **~14 minutes before this session's first inventory ran (13:13Z)** and ~5 minutes after the evidence folders appeared (12:54Z).

  **Attribution: STRONG INFERENCE that the owner placed the engine there deliberately, immediately before handing the workspace over** — most plausibly to enable exactly this kind of work. It is not something this session did. Who installed it and why remains an **owner question**.

**Recommendation:** treat `C:\sqlany50` as a **host-level hazard** to be either removed or formally quarantined once the VM exists, and never as a shortcut. If the owner intends us to use it on the host, that is a deliberate rule change they must make in writing.

---

## What Phase 1 got right and remains unchanged

For the avoidance of doubt, these stand:

- Four distinct database byte-versions; page size 2,048 proven 8/8.
- `marriage-apr24` and `marriage-oct23` are one application build, 135/136 files identical.
- A-oct23 and A-apr24 are mutually divergent; **neither is a superset** (confirmed again at content level: 78.7 % / 85.3 % of long strings shared, each with unique material).
- B→C is a same-day backup pair (2007-12-15), confirmed and strengthened: **99.7 % of long strings shared**, C a near-superset of B.
- `full_name` is stored and recomputed on save; `mr`/`last_word` are leading/trailing honorifics; `mark` ∈ {`'1'`,`'0'`}.
- The serial "fill" action renumbers 1..N per category and commits per category.
- All reports are A4; the UI is mixed Arabic/English.
- 413 originals unchanged throughout.
