# Phase 2A — Decisions and blockers

Everything below is either **yours to decide** or **blocked on something only you can unblock**. Nothing here is a recommendation disguised as a fact; where I have a view, it says so explicitly.

---

## PART 1 — Decisions only the owner can make

### D1. May legacy engine binaries run on this host? *(new, urgent, blocks the lab)*

**Situation.** A complete **Sybase SQL Anywhere 5.5.03 (build 1666)** installation exists at `C:\sqlany50` — 44 files, `dbeng50.exe`, `dbinit`, `dbinfo`, `dbunload`, `dbvalid`, `dbupgrad`, `dblog`, `dbexport`-era utilities, plus the 1997 help file. All 44 files were written on **2026-11-30 between 12:59:33Z and 12:59:46Z**, which is **~14 minutes before this session's first inventory**. The directory itself dates from **2026-06-22**.

So it looks like you put it there on purpose. But `AGENTS.md` rule 2 says legacy executables must not run on the normal workstation, so I have not executed anything.

**Options**

| | Option | Consequence |
|---|---|---|
| **A** *(recommended)* | Keep the rule. Inspect only inside an isolated VM. | Slower, but the host stays clean and the originals stay untouched. The VM media is already proven complete (141/141 files, hash-verified). |
| **B** | You authorise **in writing** running `dbeng50`/`dbinfo` on the host, against **disposable copies only**, with hashes before and after. | Much faster; immediately unblocks schema, triggers and row counts. Risk: a 1997 32-bit engine on Windows 10 20H2 is unpredictable — it may fail, crash, hold file locks, or create a transaction log. The **data risk** is manageable (copies); the **host risk** is not zero. |
| **C** | Remove `C:\sqlany50` from the host once the VM media is verified from the sealed bundle. | Removes an attractive nuisance; the DBs stop being "openable in place". |

**Why this matters now:** with a working engine beside the originals, the databases are *openable in place*. The only protection is the `ReadOnly` attribute. That is a thinner margin than it was yesterday.

---

### D2. What is the supported Windows baseline? *(blocks deployment, not forensics)*

The development host is **Windows 10 Pro 20H2, build 19042.985** — outside the .NET 10 support matrix on every axis (Microsoft lists only Windows 10 **LTSC/Enterprise** editions; consumer Windows 10 is excluded entirely).

Provisional target recorded: **Windows 11 25H2 or later**. Options:
- standardise on Windows 11 (cleanest, requires new/upgraded hardware);
- standardise on Windows 10 **LTSC/Enterprise** (supported, but a licensing/imaging decision);
- formally accept an unsupported runtime and write the risk down.

Note this is about the **end-user** machine. Development can continue on the current host.

---

### D3. Which database is the source of truth — and what happens to the 2007 data?

The logical comparison changed the picture, so the question is now sharper:

- **A-oct23 and A-apr24 are mutually divergent.** Neither contains everything the other does. Picking one loses the other's unique content.
- **B and C are one source** (B a 2007 backup, C its later same-day state). C ⊃ B.
- **~90 % of B/C's content also appears in A**, so they are not "separate populations" — but A also contains roughly **twice** the distinct content.

**The decisive question only you can answer:** was the 2007 database **carried forward and edited** into the 2025 one, or was it **replaced/reset** at some point?

- If carried forward → the 2007-unique records were later **deleted or changed**, and importing B separately would **resurrect deleted records**.
- If replaced → those records are a genuinely separate edition and must be **preserved**.

These demand opposite migrations. No byte-level method can distinguish them.

Also required: **which A file is current** (A-oct23 or A-apr24), and whether the other is a branch/experiment.

---

### D4. Is QuestPDF commercially eligible?

Community licence requires **under USD 1 M annual revenue** *and* excludes **government/public-sector** and **publicly traded** organisations, at any revenue. Need: revenue band, sector status, public-trading status. If ineligible: budget **USD 1,999/yr**, or fall back to Chromium via Playwright (MIT), or procure iText.

**Until answered, QuestPDF is not approved** — the working PoC does not constitute approval.

---

### D5. Retire the legacy application, or keep it alive?

Rotation is not a password change; it is a **retirement decision**.

The connect string is compiled into `marriage.exe`, `marriage.pbd` and `MARRIAGE.PBL`, and is identical across all three library generations — meaning the credential was **never rotated**. Changing the database password would make the legacy application unable to open its own database, and it cannot be rebuilt without PowerBuilder 6.

So: **rotate the secret ⇒ retire the client.** If the business still needs `marriage.exe` for even one report or one lookup, rotation must wait until Dawati covers it.

Separately: **is `marriage.exe` still in operational use at all?** The `marriage-apr24` database carries a **2026-11-30** timestamp, which is suggestive but not proof of use.

---

### D6. Repository strategy — and a credential exposure you should know about

There is still **no `.git`** anywhere in the tree. But:

- **Windows Credential Manager holds live GitHub credentials for `shambrain`.** A `git push` would succeed without prompting. The only thing preventing accidental publication today is the absence of a repository.
- `.gitignore` still misses **231 paths**, of which **164 files / 14,822,949 bytes** are the dangerous class (extensionless installer binaries, `.1/.2/.3`, `.ini`, `.reg`, `.h`, `.BAT`, `.INF`, `.RSP`).
- The evidence bundle (real databases, credential-bearing PBL/PBD, 1997 media) sits **inside** the project folder.

Required order, if and when you want a repository: **move the three evidence folders out → apply the ignore policy → then `git init` → run the pre-commit gates (secret scan on the index, binary census, size census, path deny-list) → text-only first commit.** Nothing here was executed.

---

### D7. How should arrow keys behave in mixed Arabic/Latin names?

Measured, not opined: Avalonia moves **one logical character per key**, with the direction sign taken from the paragraph direction — and a real WPF `TextBox` behaves **identically** (152/152 logical, 118/118 visual, Δx ≤ 0.1 px). So this is Windows-wide behaviour, not an Avalonia bug.

It nevertheless fails a "the arrow always moves the way it points" ideal in **14 of 19** steps in an RTL field holding a mixed name, and **7 of 7** in an LTR field holding pure Arabic.

**Options:** accept Windows-standard behaviour (simplest, consistent with every other Windows app the operator uses) · implement a custom visual-movement handler (unusual, may surprise) · restrict mixed-script entry. **My view: accept the platform behaviour and document it, because diverging from Windows will confuse the operator more than it helps.**

---

### D8. How should diacritic deletion behave?

Corrected finding: one Backspace removes exactly one UTF-16 code unit. The real defect needs the caret **between a base letter and its combining mark** (reachable with `←`); Backspace then strands the mark, and that value reaches the bound model. Undo restores exactly.

**Two mitigations are proven** (cluster-aware handler: 4 keys → 4 clusters, no orphan; and a combining-mark filter). **Four options with trade-offs** are in the Arabic acceptance report. This is a product decision, not a technical one.

---

### D9. Is `C:\Users\shambrain\Documents\Dawati-Forensics\` cloud-synced?

If that path sits inside OneDrive/Dropbox/Google Drive, **~60 MB of real invitation records and the legacy credential are being uploaded to a third party**. One check by you settles it.

---

### D10. Operational facts needed for printing and scope

- Which of the **97 label stocks** are actually used today?
- **Envelope size**: the object says A4 portrait, the menu says "Envelope 23X16" (C5). Which is real?
- Which printer(s) — the host has an HP Color LaserJet MFP M183fw (USB, default) and a Toshiba e-STUDIO4518A (network).
- Are the two **dead label windows** (`w_label1x8`, `w_label2x7`) ever used?
- Is `recom_by` ("بمعرفة") a recommender, a referrer, or an introducer?

---

### D11. SQL Anywhere 5.5 licensing

The installer references a `license.txt` that is **absent from all six disks** — only the installer's paraphrase and a 60-day evaluation dialog exist. Whether you hold a valid licence for this engine (for forensic use) is a legal question I cannot answer. It is worth resolving before the VM is built, not after.

---

## PART 2 — Blockers

| # | Blocker | What unblocks it | Type |
|---|---|---|---|
| B1 | **VM lab not runnable** | Clone the XP VM (never boot the original) — it has **two disks** and **no snapshots** (`.vmsd` is 0 bytes); disable its **NAT** networking; free ≥3 GB RAM (**1.42 GB free now** against a 1 GB guest). Also needs D1 and D11. | owner + host |
| B2 | **Database schema** — nullability, keys, indexes, defaults, referential actions | D1, then `SYS.SYSTABLE` → `syscolumn`/`sysindex`/`sysforeignkey`/`systrigger`/`sysprocedure` | engine |
| B3 | **Row-level reconciliation** — exact shared rows, conflicts, duplicates, orphans | D1, then the queries in `PHASE-2A-DOMAIN-MAPPING.md` §8 | engine |
| B4 | **Referential behaviour of family deletion** (Correction D) | `SYS.SYSFOREIGNKEY` + `SYS.SYSTRIGGER` on `subcatg` | engine |
| B5 | **Database charset and collation** | `syscharsets` / `syscollation` rows | engine |
| B6 | **`full_name` vs components on real rows** | the comparison query in §8.1 | engine |
| B7 | **OS-level IME** (`WM_IME_*`, candidate window, `ar-SA` layout) | a human at a real window, 6-step procedure provided | human |
| B8 | **Physical print calibration** | a printed 100 % calibration sheet; requires your consent and consumables | owner + hardware |
| B9 | **GitHub repository visibility and origin URL** | an authenticated GitHub session; `gh` is not installed and no MCP is connected. Note a `git ls-remote` test would be **invalid** here because stored credentials make a private repo look reachable — an unauthenticated HTTP status probe is required | credentials |
| B10 | **SQL Anywhere 5.5 licence text** | legal/owner; not on the media | legal |
| B11 | **Whether a live non-archive `MARRIAGE.DB` exists** | owner confirmation | owner |

---

## PART 3 — What is genuinely finished

| Item | Status |
|---|---|
| Environment preflight, OS discrepancy resolved | **done** |
| Evidence corrections A–F, one Phase 1 conclusion withdrawn | **done** |
| Engine identity and exact build | **done — 5.5.03 build 1666, CONFIRMED** |
| Catalog object names, from the engine's own documentation | **done** |
| Logical (content-level) reconciliation of all four variants | **done** |
| Schema catalogue (partial, dual-sourced) | **done for names/types; blocked for constraints** |
| Domain mapping + validation queries | **done as proposal** |
| Serial-number safety design | **done as design** |
| Arabic acceptance (caret, DataGrid, backspace, record line, framework IME) | **done, 35 PASS / 1 FAIL / 1 BLOCKED** |
| Document export PoC (A4 210.000×297.000 mm, vector text, valid DOCX) | **done, independently verified** |
| Licensing review with AGPL ban | **done** |
| Repository integrity + rotation plan | **done as plan** |
| **Database schema, row counts, triggers, reconciliation** | **NOT DONE — blocked** |
| **Physical printing** | **NOT DONE — deliberately** |
