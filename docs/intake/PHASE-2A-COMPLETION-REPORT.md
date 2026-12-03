# Phase 2A — Completion report

**Date:** 2026-12-01
**Authorisation:** Option A — legacy engine may run **only** in an isolated environment. No engine ran on this host at any point.

---

## 1. The twelve questions

### 1. Did you actually create and boot the isolated environment?
**YES.** A VMware virtual machine was created from cloned, hash-verified copies of the user's XP disks, configured with **no network adapter, no shared folders, no drag-and-drop, no copy/paste, no USB**, started headless (exit 0), reported `checkToolsState = installed`, and snapshotted as `S0-Isolated-Clean`. It was then shut down cleanly with the snapshot retained.

**But it could not be entered** — see Q4.

### 2. Which guest operating system did you use?
**Windows XP Professional, 32-bit** (`guestOS = "winxppro"`), cloned from the user's existing VM at `D:\Vmware ISO\Windows XP Professional\`.

Two corrections: the file `D:\Vmware ISO\winPreVista.iso` is **VMware Tools (72 MB), not XP media**; and the guest uses **two** disks, so a single-disk copy would not boot.

### 3. Which exact SQL Anywhere engine binary did you execute inside it?
**None.** `dbeng50.exe` (and every other legacy binary) was **not executed anywhere**.

Identity is nevertheless CONFIRMED statically, from the executable's version resource:
**`Sybase SQL Anywhere 5.5.03, Build #1666`**, PE32 i386, `WINDOWS_GUI` subsystem.

### 4. Did the engine successfully open each disposable database?
**NO — BLOCKED.** VMware guest operations require guest OS credentials:

`Error: Command requires valid user name and password for the guest OS`

Credentials were not guessed. Everything else is ready: engine media hash-verified, isolation configured, snapshot taken, four disposable copies prepared, attach-mutation protocol written.

### 5. Did you establish the schema and actual record counts for all four variants?
**Partially — and honestly labelled.**

- **Schema names: CONFIRMED**, from two independent sides — recovered PowerBuilder DataWindows *and* identifier presence inside all four database files (`catg`, `subcatg`, `name`, `dberror`, every column, plus the PowerBuilder metadata tables `pbcattbl`/`pbcatcol`/`pbcatfmt`/`pbcatvld`).
- **Catalog object names: CONFIRMED** from the engine's own 1997 help — which corrected three of my earlier guesses (`SYS.SYSVIEWS` is plural, **`SYS.SYSCHECK` does not exist**, `SYS.SYSCOLUMNS` is a view).
- **Row counts: NOT ESTABLISHED. BLOCKED.**

### 6. Did you complete logical record reconciliation?
**At content level: YES. At row level: NO — BLOCKED.**

Length-stratified content comparison across all six pairs. At ≥40 characters: **B↔C share 100 % of C's strings and 99.6 % of B's**; A-oct23↔A-apr24 share 78.7 % / 85.3 % with mutual unique material; **~90 % of B's and C's content also appears in A**. This **withdraws** Phase 1's "separate record populations" claim.

Row-level identity, conflicts, multiplicity and orphans require the engine.

### 7. Did you complete the Arabic 18/18 suite?
**Not the full 18/18.** Two specialists were run: the first completed 37 machine checks (**35 PASS / 1 FAIL / 1 BLOCKED**) and resolved the arrow-key dispute; a second extension round (search/filter, diacritic matrix, mitigations) was still running at the time of writing.

Resolved and proven: BiDi 26/26 against two independent implementations · shaping with ZWNJ negative controls · **arrow keys = logical ±1 with paragraph-direction sign, identical to WPF 152/152** · **DataGrid 12.1.2-on-12.2.0 passes all five checks** · framework IME client 5/5.

Still failing/blocked: caret-between-letter-and-mark deletion (real, narrow, two proven mitigations), and **OS-level IME**, which needs a human at a real keyboard.

### 8. Did you generate and verify real PDF and DOCX fixtures?
**YES, and one of them failed its gate.**

- **DOCX: PASS.** Real **Microsoft Word 2019 round-trip performed** — no repair prompt, `Saved=True` immediately on open, SHA-256 unchanged across open→export→edit→undo→close, Arabic rendered correctly in logical order, text still editable. A4 = 210.009 × 297.004 mm.
- **PDF: geometry PASS, extraction FAIL.** `/MediaBox` = **210.000 × 297.000 mm**, **0 image XObjects**, embedded fonts, ToUnicode present — but **7 of 8 Arabic fixtures extract in visual order**, not logical. That fails the searchable-PDF requirement and is why no PDF engine is selected.

### 9. Which libraries are approved or rejected by licence?
**Approved:** Avalonia 12.2.0 (MIT) · EF Core/SQLite 10.0.15 (MIT) · DocumentFormat.OpenXml 3.5.1 (MIT) · Noto fonts (OFL-1.1, with notice obligations).
**Rejected:** **PDFsharp 6.5.0 — AGPL-3.0-only** · iText core (AGPL).
**Excluded:** TreeDataGrid and `AvaloniaUI.Licensing` (commercial "Avalonia Pro"); `AvaloniaUI.DiagnosticsSupport` (**no licence declared**).
**Not approved:** QuestPDF — eligibility unanswered *and* it fails the extraction gate.
**Runtime:** stay on **.NET 10 LTS**; .NET 11 is STS with an identical end-of-support date and zero benefit.

### 10. Did all 413 original evidence files remain byte-identical?
**YES.** Verified repeatedly through the phase; final check **413/413 unchanged, 0 missing**. The 44 files of `C:\sqlany50` were also hashed and left untouched.

### 11. What remains blocked, and why?
| Blocker | Cause |
|---|---|
| Schema, triggers, keys, row counts, orphans | **guest OS credentials** for the isolated VM |
| Row-level record reconciliation | same |
| OS-level IME | needs a human at a real keyboard |
| Physical print calibration | needs owner consent and consumables |
| GitHub visibility | no `gh`/GitHub tool; stored credentials invalidate naive tests |
| SQL Anywhere 5.5 licence validity | licence text absent from all six disks |

### 12. Where is everything?
- **Reports:** `C:\Users\shambrain\Documents\GitHub\Dawati\docs\intake\` — 15 `PHASE-2A-*` documents plus Phase 1.
- **Artifact manifest:** `…\Dawati-Forensics\reports\PHASE-2A-ARTIFACT-MANIFEST.csv` (36 repo docs hashed).
- **VM:** `…\Dawati-Forensics\vm\xp-lab\` (3.54 GB, isolated `.vmx`, snapshot `S0-Isolated-Clean`).
- **Engine provenance:** `…\vm\engine-provenance.json` (44 files, hashes, PE architecture).
- **Database analysis:** `…\db-inspection\` (13 scripts + JSON/CSV outputs).
- **Document PoC:** `…\spikes\documents-phase2a\out\` incl. `roundtrip\`.
- **Arabic harness:** `…\spikes\arabic-phase2a\`, `…\spikes\arabic-phase2b\`.
- **Specialist reports:** `…\reports\{database-guardian-phase2a, security-reviewer-phase2a, stack-licensing-phase2b, document-engineer-phase2a, document-engineer-phase2b, arabic-ux-phase2a, arabic-ux-phase2b}\`.

---

## 2. What this round actually changed

1. **A Phase 1 conclusion was withdrawn** — the 2007 and 2025 databases are *not* separate record populations; ~90 % of B/C's content is in A.
2. **The engine was identified exactly** (5.5.03 #1666) and its provenance linked byte-for-byte to the sealed bundle via `setup.exe`/`setup.inf`.
3. **Three prepared catalog queries were corrected before they could waste the lab session.**
4. **A real isolated VM was built and booted** — the lab is one credential away.
5. **The PDF engine decision changed**, because QuestPDF failed Arabic text extraction (7/8 visual-order) — a failure that would have shipped silently had the gate not existed.
6. **The DOCX path was proven against real Word**, and a genuine `w:jc` RTL bug was found and fixed.
7. **The editable grid is now a known architectural risk**, because DataGrid is deprecated and its free successor is read-only.
8. **The DOS/FreeDOS route was ruled out by evidence**, not preference.
9. **A silent change to the user's XP VM was detected and reported**, not absorbed.

## 3. Data-safety statement

No original database, PBL, PBD, EXE or ZIP was modified. No legacy binary was executed on the host. No database was opened by an engine. No record was migrated, merged or renumbered. No credential was reproduced. No repository was created, committed or pushed. `C:\sqlany50` is unchanged. The 413 originals and the 413 working copies are all verified.

**413/413 originals unchanged.**
