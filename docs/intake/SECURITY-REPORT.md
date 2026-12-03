# Security and privacy findings

**Reviewer:** security-reviewer specialist + orchestration verification
**Full report:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\security-reviewer\SECURITY-REPORT.md`
**Proposed ignore policy (unapplied):** `…\proposed-gitignore-additions.txt`
**Per-extension matrix:** `…\extension-risk-matrix.csv`

**No secret value appears in this document or in any deliverable of this project.**

---

## 1. Finding summary

| # | Finding | Severity | Confidence |
|---|---|---|---|
| F-01 | Project root is **not** a Git repository; `AGENTS.md` describes a public remote | High (governance) | CONFIRMED |
| F-02 | Real databases, credential-bearing PBL/PBD, vendor binaries and 1997 installer media sit **inside** the project tree | Critical | CONFIRMED |
| F-03 | `.gitignore` misses **164 files / 14,822,949 bytes** currently on disk | Critical | CONFIRMED |
| F-04 | Hard-coded cleartext DB credential recoverable from `MARRIAGE.PBL` **and** compiled `marriage.pbd`, in two library generations | Critical (data) | CONFIRMED |
| F-05 | The credential has **not** leaked into any text/document file | Informational | CONFIRMED |
| F-06 | Four distinct DB snapshots, all containing real records | Critical (privacy) | CONFIRMED |
| F-07 | `pbodb60.ini` "password" hits are vendor ODBC documentation, **not** a leak | Informational | CONFIRMED |
| F-08 | `docs/ARCHIVE-MANIFEST.csv` holds paths/sizes/hashes only | Low | CONFIRMED |
| F-09 | `docs/*.md` contain no real personal data | Low | CONFIRMED |
| F-10 | No `.gitattributes`; no build manifests yet, so no SBOM surface | Medium | CONFIRMED |
| F-11 | Forensics workspace correctly outside the repo; DBs `ReadOnly` | Good | CONFIRMED |
| F-12 | Unanchored `forensics/` ignore rule silently untracked new documentation | Medium | CONFIRMED → **fixed** |
| F-13 | Concurrent agent sessions write into the repo during audit | Medium | STRONG INFERENCE |

**Bottom line:** nothing has been published and nothing has been lost. The exposure is **potential, not realised**.

## 2. The credential

| Aspect | Finding |
|---|---|
| Location | PowerBuilder application connection script (SQLCA `DBPass`), echoed into a `DBParm` `PWD=`/`UID=`/`DSN=` fragment |
| Also present in | `marriage.pbd` (compiled), and in `backup\` copies and both nested ZIPs |
| Library generations affected | **2** distinct `MARRIAGE.PBL` hashes → assume every generation is compromised |
| Leak into text files | **none** — verified by exact-assignment containment test, not keyword counting |
| `marriage.exe` | clean |
| Treatment | **assume compromised, rotate, never reuse** |
| Value handling | never printed, quoted, partially revealed, length-published, character-class-published or hash-printed |

**Correction of a false positive:** an early keyword scan produced 35 hits because the token is short and alphabetic. Replacing it with an exact-assignment test (`DBPass = "<value>"`, `PWD|UID|LogPass|LogId = <value>`) returned **0 matches in 0 files**. The secret lives only inside binaries. Reporting the keyword hits as a leak would have been wrong.

**Explicitly not a leak, do not escalate:** `pbodb60.ini` contains 111 sections of PowerBuilder/Sybase/ODBC vendor documentation with 19 prose occurrences of *password / user id / dbparm* and **zero** key-assignment values. `SETUP.INF`'s `PWD` mention is a vendor sample DSN name. `pbappl.reg` has no connection keys.

## 3. The `.gitignore` gap — the real risk

Because there is **no repository**, `.gitignore` is currently inert. That is the danger: nobody is watching what *would* be staged. A single `git init && git add -A` today would stage 164 files while **appearing** safe, because the obvious dangerous extensions are already listed.

| Extension | Files | Bytes | Ignored today? | Action |
|---|---:|---:|---|---|
| `.DB` | 4 | 17,063,936 | yes | covered |
| `.PBL` | 4 | 2,364,416 | yes | covered (holds credential) |
| `.pbd` | 8 | 2,545,664 | yes | covered |
| `.zip` | 4 | 4,054,556 | yes | covered |
| `.dll` | 193 | 67,343,636 | yes | covered |
| `.lib` | 16 | 10,513,732 | yes | covered |
| `.exe` | 12 | 2,540,640 | yes | covered |
| `.tlb` | 8 | 47,456 | yes | covered |
| **(no extension)** | **114** | **7,335,260** | **NO** | **add rule** |
| `.1` | 8 | 2,868,224 | **NO** | add rule |
| `.2` | 8 | 3,506,568 | **NO** | add rule |
| `.3` | 1 | 523,670 | **NO** | add rule |
| `.ini` | 16 | 356,080 | **NO** | add rule |
| `.INF` | 4 | 183,320 | **NO** | add rule |
| `.reg` | 4 | 7,696 | **NO** | add rule |
| `.h` | 4 | 41,844 | **NO** | add rule |
| `.BAT` | 4 | 280 | **NO** | add rule |
| `.RSP` | 1 | 7 | **NO** | add rule |
| **Total unignored** | **164** | **14,822,949** | — | — |

Verified empirically with `git 2.52.0` `check-ignore` in a throwaway `%TEMP%` sandbox — **not** by reading the file by eye.

Also uncovered and relevant to the future: `.dba`, `.log`, `.ocx`, `.pbr`, `.pbt`, and **every `.sr*` PowerBuilder export**. That last one is the sharpest edge: exported PowerScript will contain the credential verbatim, so adding source exports to Git later — a very natural thing to do — would publish the secret.

## 4. F-12 — fixed during this phase

`.gitignore` line 39 is `forensics/` **unanchored**, so it matches any directory named `forensics` at any depth. The phase-1 documentation was initially written to `docs/forensics/` and would have been **silently ignored**.

**Action taken:** the documentation directory was renamed to **`docs/intake/`** rather than weakening the ignore rule. Both fixes are also in the proposal (`/forensics/` anchored, plus `!docs/intake/` if that path is ever needed).

## 5. Private-data exposure

| Asset | Contains real records? | Risk |
|---|---|---|
| `marriage-*/MARRIAGE.DB` (4 files) | **yes** | Critical — never publish |
| `marriage.zip`, `newmariiage.zip` | **yes** (DB inside) | Critical |
| `PB6-SQLANY/**` | vendor media, no records; contains vendor binaries | High (licensing) |
| `docs/ARCHIVE-MANIFEST.csv` | paths/sizes/hashes only | Low |
| `docs/*.md`, `docs/intake/*.md` | no records; Arabic strings are generic UI vocabulary or synthetic placeholders such as `محمد Abdullah 12345` | Low |
| `Dawati-Forensics\**` | **yes** (working copies, extracted DB members) | Critical — outside repo by design |

**Licensing note (STRONG INFERENCE):** redistributing Sybase/PowerBuilder runtime DLLs would breach Sybase licensing regardless of `.gitignore`. They are not ours to ship.

## 6. Required pre-commit gates (for when a repository is created)

1. `git status --porcelain` shows **zero** `.DB/.PBL/.pbd/.zip/.exe/.dll` paths.
2. No path under `marriage-apr24/`, `marriage-oct23/`, `PB6-SQLANY/`, `Dawati-Forensics/`.
3. Secret scan over the **index** (not the working tree) for the credential pattern and generic `PWD=`/`DBPass`/`UID=` assignments.
4. Binary-file census of the index: fail if any staged file is not text/media/docs.
5. First commit is **textual only**.
6. File-size census: fail on any staged file above an agreed threshold.

## 7. Recommended remediation order (owner decisions, not performed)

1. **Rotate the legacy DB credential.** Independent of everything else; it is already compromised.
2. Re-verify the GitHub remote's visibility in a real GitHub session (no GitHub tool is connected here — **BLOCKED**).
3. Move `marriage-apr24/`, `marriage-oct23/`, `PB6-SQLANY/` **out** of the project folder into the external forensics workspace (prefer `git init` on a fresh path so a mistyped `add -A` cannot reach evidence).
4. Apply the proposed `.gitignore` additions.
5. Only then `git init`, run the gates, and make a text-only first commit.
6. Optionally confirm whether `Documents\Dawati-Forensics\` is cloud-synced — that would silently upload ~60 MB of real records.

## 8. Status of this phase

| Control | Status |
|---|---|
| Credential value reproduced anywhere | **No** |
| Real records reproduced in any deliverable | **No** |
| Original files modified | **No** (413/413 hashes unchanged) |
| Repository created or pushed | **No** |
| Repository visibility changed | **No** |
| Files deleted or untracked | **No** |
