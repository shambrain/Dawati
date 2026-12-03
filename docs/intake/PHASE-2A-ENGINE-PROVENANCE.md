# Phase 2A — Engine provenance

**Subject:** `C:\sqlany50` — 44 files / 11,379,024 bytes, statically analysed. **Nothing was executed.**
**Machine-readable:** `C:\Users\shambrain\Documents\Dawati-Forensics\vm\engine-provenance.json`
**Script:** `…\vm\engine-provenance.py` (opens every file `'rb'` only)

---

## 1. What it is — CONFIRMED

`Sybase SQL Anywhere 5.5.03, Build #1666`, read from the executables' own version resources.

```
FileVersion    : 5.5.03 Build #1666
ProductVersion : 5.5.03 Build #1666
CompanyName    : Sybase, Inc.
ProductName    : Sybase SQL Anywhere
FileDescription: SQL Anywhere Database Engine
LegalCopyright : Copyright by Sybase, Inc., and its subsidiaries, 1988, 1997
```

`dbinfo`, `dbunload`, `dbvalid`, `dbinit`, `dbupgrad` all report the same build.

## 2. Architecture — verified from PE headers, not filenames

The instruction was explicit: do not assume `dbeng50.exe` is the Windows binary from its name. It was checked:

| Result | Count | Meaning |
|---|---:|---|
| `PE32` i386 (32-bit) | **30** | every executable and DLL |
| Non-PE (text/data) | 14 | `.hlp`, `.cnt`, `.sql`, `.ini`, `.h`, `.bat`, `.db`, zero-byte index stubs |

**There are zero DOS executables and zero Win16/NE binaries.** Every binary is 32-bit PE.

Subsystems: `dbeng50.exe` is `WINDOWS_GUI`; most utilities (`dbinfo`, `dbunload`, `dbvalid`, `dbinit`, `dbupgrad`, `dblog`, `dbtran`, `dbbackup`, `dbstop`, `dbstart`, `dbexpand`, `dbshrink`, `dbwrite`, `dberase`, `dbcollat`) are `WINDOWS_CUI`; `isql.exe`, `rtsql.exe`, `rtdsk50.exe` and the Sybase Central DLLs are GUI.

### Consequence: the DOS route is impossible
The continuation brief asked to prioritise a DOS/FreeDOS route if the bundle supported it. It does not:

- `C:\sqlany50` contains **no DOS engine, no DOS utilities, no DOS SQL client** — only `win32\`.
- The sealed bundle's installer **offers no DOS component**: `SETUP.INF` components are `InstODBC`, `InstSQLCent`, `InstOpSrv`, `InstSQLSrv`, `InstDev`, `InstOld`, `InstHelp`, `InstDynamo`, `InstInfoMaker`, plus **OS/2** and **NetWare (NLM)** branches.
- The DEV16 tree is the 16-bit **Windows 3.x** distribution, also not DOS.

**DOS/FreeDOS is ruled out by evidence.** A Windows guest is required.

## 3. Complete file inventory

| File | Bytes | Type |
|---|---:|---|
| `jcatalog.sql` | 61,912 | text |
| `sademo.db` | 781,312 | **SQL Anywhere sample database** (not our data) |
| `win32\dbeng50.exe` | 885,272 | **the engine**, PE32 GUI |
| `win32\dbeng50w.hlp` | 2,521,989 | 1997 help — authoritative catalog documentation |
| `win32\dbeng50w.cnt` | 97,625 | help index |
| `win32\dbinfo.exe` | 49,176 | database inspection |
| `win32\dbunload.exe` | 47,640 | unload/export |
| `win32\dbvalid.exe` | 46,616 | validation |
| `win32\dbinit.exe` | 50,200 | create database |
| `win32\dbupgrad.exe` | 46,616 | upgrade (see §5) |
| `win32\dbbackup.exe` | 47,128 | backup |
| `win32\dblog.exe` | 47,128 | transaction log |
| `win32\dbtran.exe` | 57,880 | log translation |
| `win32\dbstop.exe` | 47,640 | stop engine |
| `win32\dbstart.exe` | 30,744 | start engine |
| `win32\dbexpand.exe` / `dbshrink.exe` / `dbwrite.exe` / `dberase.exe` / `dbcollat.exe` | 48,664 / 50,200 / 66,072 / 46,616 / 46,616 | maintenance |
| `win32\isql.exe` | 474,648 | SQL client (GUI) |
| `win32\rtsql.exe` / `rtdsk50.exe` | 272,920 / 819,736 | **runtime** deployment (client + engine) |
| `win32\dbsvmn50.exe` | 107,032 | Sybase Central manager |
| `win32\dbtl50t.dll` | 656,408 | runtime library |
| `win32\scsa.hlp`, `scsa.cnt` | 289,362 / 11,413 | Sybase Central help |
| `win32\schilite.dll`, `scsalgen.dll`, `scsqlany.dll`, `scsvmn.dll`, `scsaindt.dll`, `sqlactrs.dll` | — | Sybase Central components |
| `win32\sqlactrs.ini`, `sqlactnm.h` | 20,969 / 4,408 | Sybase Central metadata |
| `win32\wodbc.hlp` | 15,231 | **ODBC help — note: no ODBC driver DLL present** |
| `win32\setup.exe` / `setup.inf` | 729,088 / 49,034 | the installer |
| `win32\rebuild.bat` | 769 | rebuild script |
| `win32\dbeng50w.ftg/.fts/.gid`, `scsa.fts/.gid` | 0 | empty index stubs |

### Notable absences
- **No ODBC driver DLL** (`wod50t.dll` / `wodbc.dll`) despite `wodbc.hlp` being present and the installer registering an ODBC driver. Phase 1 recovered `wod50t.dll` from the media, so the host install is a **partial** deployment.
- **No `dbsrv50.exe`** — only `dbeng50.exe`. This engine is the **standalone/file** engine, consistent with the application connecting to a file (`Database="MARRIAGE.DB"`), not a server.

## 4. Provenance — CONFIRMED link to the sealed bundle

Hashes of all 44 files were cross-matched against the 413-row sealed inventory.

**2 of 44 match byte-identically:**

| Host file | Sealed bundle source |
|---|---|
| `win32\setup.exe` | `PB6-SQLANY/DISKIMGS\DISK01\SETUP.EXE` |
| `win32\setup.inf` | `PB6-SQLANY/SETUP.INF` |

This is the provenance link: **the installer on the host is byte-identical to the installer in the sealed evidence bundle**, so the installation was produced from *this* media, not from somewhere else.

The other 42 files cannot match by hash because the media stores **compressed InstallShield fragments** (`DBENGT`, `DBENGS.1/.2`, `DBENGW`, …) while the host holds the **decompressed** installed files. Absence of a hash match there is expected and is not evidence of a different origin.

## 5. Timing and attribution

| Fact | Value |
|---|---|
| `C:\sqlany50` directory created | **2026-06-22 13:22:51Z** |
| All 44 files created | **2026-11-30 12:59:33Z – 12:59:46Z** |
| Evidence folders created | 2026-11-30 12:54Z |
| This project's first inventory | 2026-11-30 13:13Z |
| Binary internal dates | 1997-09-19 (one 1997-11-17 rebuild in the media) |

**STRONG INFERENCE:** the engine was placed on the host deliberately, ~5 minutes after the evidence bundle was extracted and ~14 minutes before this project's first automated inspection. It was not placed there by any session of this project.

**UNKNOWN:** who performed the install and for what purpose. This is an owner question, not something the bytes can answer.

## 6. Integrity status

| Check | Result |
|---|---|
| Files executed | **0** |
| Files modified | **0** |
| Files deleted | **0** |
| `C:\sqlany50` retained as evidence | **yes** — untouched, per instruction |
| Hashes recorded | **44/44** in `engine-provenance.json` |

**The engine is preserved as evidence, statically characterised, and has not been run on this host.**

## 7. Why this matters for the lab

- The engine is **definitively Win32**, so the guest must be 32-bit Windows — not DOS, not 16-bit.
- The exact build (**5.5.03 #1666**) is what must run; no substitute version is acceptable.
- `dbeng50w.hlp` is a first-class evidence source: it documents the catalog of *this exact build* and already corrected two wrong object names (`SYS.SYSVIEWS` plural; no `SYS.SYSCHECK`).
- The missing ODBC driver means the *application* may not be runnable on the host even if the engine were; but we do not need the application, only `dbinfo`/`dbunload`/`isql`.
