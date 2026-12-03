# Phase 2A — Database engine report

**Full specification:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\database-guardian-phase2a\PHASE-2A-DATABASE-ENGINE-REPORT.md`
**Verified:** 2026-12-01, read-only. No engine executed.

---

## 1. Engine identity — CONFIRMED

The exact version was read from the **installed executable's version resource**, without executing it:

```
FileVersion     : 5.5.03 Build #1666
ProductVersion  : 5.5.03 Build #1666
CompanyName     : Sybase, Inc.
ProductName     : Sybase SQL Anywhere
FileDescription : SQL Anywhere Database Engine
LegalCopyright  : Copyright by Sybase, Inc., and its subsidiaries, 1988, 1997
```

`dbinfo`, `dbunload`, `dbvalid`, `dbinit` and `dbupgrad` all report the **same build**.

**This resolves the build question that Phase 2A listed as BLOCKED.**

### Product naming trap
The **installer's own success dialog says "Sybase SQL Anywhere 5.5"**, while directory names, program groups and driver file names keep the **5.0 / `50` branding**: `c:\sqlany50`, `sqlany50.grp`, `dbeng50.exe`, `wod50t.dll`, `wtr50t.dll`. Reading the branding as the version would have produced "5.0" — which is wrong.

## 2. Distribution media in the bundle — CONFIRMED complete

| Tree | Disks | Files | Product string | Role |
|---|---:|---:|---|---|
| root + `DISKIMGS\DISK01..06` | 6 | 86 | "Sybase SQL Anywhere for **Windows 95 and Windows NT**" | **the 32-bit Win32 build we need** |
| `DEV16\` + `DEV16\DISKIMGS\` | 5 | 55 | "Sybase SQL Anywhere for Windows" | 16-bit Windows 3.x era; not required |

Only **3 hashes** are shared between the trees, so these are genuinely two distributions, not a duplicated folder. Total 141 files / 16,735,593 bytes, all hash-verified against the baseline manifest (Phase 1's inventory gap is closed).

Installer payloads are InstallShield fragments (`DBENGT`, `DBENGS.1/.2`, `DBENGW`, `DBUNLOAW`, `DBINFOW`, `ISQLW`, …) and are **compressed** — a version-string scan found no embedded build number, which is why the installed binary was the right place to read it.

## 3. Utilities shipped

Present as payloads and/or in the installed tree: `dbeng50` (engine), `dbinit`, `dbinfo`, `dbunload`, `dbupgrad`, `dbvalid`, `dblog`, `dbtran`, `dbbackup`, `dbstop`, `dbstart`, `dbexpand`, `dbshrink`, `dbwrite`, `dberase`, `dbcollat`, `dbsvmn50`, `isql`.

> Individual command-line switches are **UNVERIFIED**. Capture each utility's `-?` output in the VM before relying on any flag.

## 4. Upgrade-path constraint

SAP's documented position is that databases from **version 9.0.2 and earlier** cannot be upgraded to SQL Anywhere 17 with `dbupgrad`; they must be rebuilt by **unload/reload**. (The exact SAP note number could not be re-verified in this environment — treat the citation as **UNVERIFIED**, the conclusion as sound.)

Independently of any citation, the media contains **exactly one `dbupgrad.exe`**, so there is no upgrade ladder to climb from 5.5.03 to a modern engine. **Extraction must be unload/export-based, never in-place upgrade.**

## 5. Licensing position

- `SETUP.INF` contains a **60-day no-charge evaluation** dialog and `ApplyLicense=1` (which patches the server binary with a company name).
- The `license.txt` it references is **absent from all six disks** — a confirmed absence.
- Therefore the agreement text **cannot be quoted** from the media; only the installer's paraphrase exists.

**Conclusion:** whether the business holds a valid licence for SQL Anywhere 5.5.03 usable for forensic inspection is a **legal/owner question**, not something the media can settle. Resolve it before building the VM.

## 6. What the engine's own documentation settles

The installed 1997 help (`dbeng50w.hlp`, 2.5 MB) documents the catalog for **this exact build** and confirms:

`SYS.SYSTABLE`, `SYS.SYSTABLEPERM`, `SYS.SYSCOLUMN`, **`SYS.SYSVIEWS`** (plural), `SYS.SYSTRIGGER`, `SYS.SYSFOREIGNKEY`, `SYS.SYSINDEX`, `SYS.SYSPROCEDURE`, `SYS.SYSDOMAIN`, `SYS.SYSUSERPERM`, `syscollation`.

It reports **zero occurrences of `SYSCHECK`** — that object does not exist in this generation. Two prepared queries were corrected as a result.

## 7. Status

| Item | Status |
|---|---|
| Exact product | **CONFIRMED** SQL Anywhere 5.5 |
| Exact build | **CONFIRMED** 5.5.03 build 1666 |
| Media completeness | **CONFIRMED** 141/141, hash-verified |
| Utility set identified | CONFIRMED |
| Utility switches | **UNVERIFIED** — capture `-?` in the VM |
| Licence validity for forensic use | **BLOCKED** on owner/legal |
| Engine runs on Windows XP | **STRONG INFERENCE**, untested |
| Any engine execution | **NONE** — prohibited on this host |
