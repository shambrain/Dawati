# Phase 2A — Security review

**Scope:** this continuation round. Prior evidence: `PHASE-2A-SECURITY-AND-CREDENTIAL-PLAN.md` (unchanged, still authoritative for the rotation plan).
**Nothing was rotated, moved, committed, pushed, or deleted. The credential is never reproduced.**

---

## 1. New findings this round

### 1.1 The SQL Anywhere engine is installed on the host — and was placed there deliberately

`C:\sqlany50` holds a complete **5.5.03 build 1666** installation (44 files). Directory created **2026-06-22**; all 44 files created **2026-11-30 12:59:33–46Z** — about 5 minutes after the evidence folders appeared and ~14 minutes before this project's first inventory.

Provenance is established: **`win32\setup.exe` and `win32\setup.inf` are byte-identical to the sealed bundle's installer.** So the installation came from this media.

**Security consequence:** the four `.DB` files are *openable in place* by anyone with access to this machine. `ReadOnly` is the only protection — and Phase 2A already established that a file attribute is not a security control. `C:\sqlany50` was **not** modified or removed, per instruction; it is preserved as evidence.

### 1.2 The user's Windows XP VM changed during this session

The primary `.vmdk` grew by **86,638,592 bytes** and its mtime moved to 2026-12-01 11:19. No process of this session wrote to it — the only VM started was an empty probe with no disks. Reported rather than silently absorbed, because a VM disk that changes underneath a forensic clone invalidates any claim about "the state we analysed".

The clone taken is hash-verified against the **current** state, not the June state.

### 1.3 Live GitHub credentials remain in Windows Credential Manager

Carried from Phase 2A and unchanged: `shambrain` credentials are stored such that **`git push` would succeed without a prompt**. The only thing preventing publication is the absence of `.git`. This remains the single highest-consequence, lowest-effort risk in the project.

**Note a methodological trap:** a `git ls-remote` visibility test is **invalid** on this host, because stored credentials make a *private* repository look reachable. Only an unauthenticated HTTP status probe distinguishes public from private.

### 1.4 The VM lab is isolated by construction

The lab VM was built with **no network adapter**, no shared folders, drag-and-drop disabled, copy/paste disabled, no USB, no serial/parallel. The original `.vmx` had **NAT networking and drag-and-drop enabled**; both were removed. Guest tools auto-upgrade is set to manual.

This is a genuine security improvement over the user's original VM configuration and should be retained for any future lab work.

### 1.5 Licensing is now partly a security/release concern

The stack review found two packages that pull in a **commercial licence-validation component** (`AvaloniaUI.Licensing`) and one deprecated grid control. A licensing gate is a release-safety control, not just legal hygiene — see `PHASE-2A-LICENSING-REVIEW.md`.

## 2. Credential exposure — re-confirmed, unchanged

The legacy credential remains confined to: the PBL/PBD variants, the six byte-exact raw PowerBuilder exports, and the ZIP members. All decoded text exports and all reports remain redacted. **No report in `docs/intake/` contains the value**, and a codepoint-level scan of the documentation set found only Arabic UI vocabulary — no names, no secrets.

## 3. Control status

| Control | Result |
|---|---|
| Credential reproduced in any deliverable | **No** |
| Legacy binary executed on host | **No** |
| Original databases modified | **No** — 413/413 hashes unchanged |
| `C:\sqlany50` modified or deleted | **No** — preserved |
| Repository created / committed / pushed | **No** |
| Repository visibility changed | **No** |
| Evidence deleted or moved | **No** |
| BIOS / firmware / Windows features changed | **No** |
| Windows upgraded | **No** |
| Personal data uploaded anywhere | **No** |

## 4. Outstanding risks, ranked

| # | Risk | Severity | Owner action |
|---|---|---|---|
| 1 | Live GitHub credentials + no `.git` — one `git init && add -A` from publishing | **Critical** | relocate evidence, apply ignore policy, then init |
| 2 | Databases openable in place beside a working engine | **High** | decide on quarantining `C:\sqlany50`; keep originals ReadOnly |
| 3 | Credential compromise is permanent; rotation retires the client | **High** | decide retire-vs-keep before rotating |
| 4 | Forensics folder may be cloud-synced (~60 MB of real records) | **High** | one check |
| 5 | Legacy `.DB` files sit inside the project folder | **Medium** | move before any repo exists |
| 6 | Two packages with undeclared licences enter the build by default | **Medium** | CI licence gate |
