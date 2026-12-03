# Phase 2A — Final decisions

Only genuine, owner-level decisions remain. Everything technical that could be decided was decided and executed.

---

## 1. Blocking decisions

### D1. Guest credentials for the isolated VM — **the lab is one password away**
The isolated VM exists, boots, is snapshotted (`S0-Isolated-Clean`), has **no network adapter**, no shared folders, no drag-and-drop, no USB, and both XP disks cloned hash-verified. `checkToolsState` = `installed`.

`runProgramInGuest` fails with *"Command requires valid user name and password for the guest OS"*. **Provide the Windows XP account name and password for the clone** — or supply genuine Windows XP media so a fresh guest can be built — and the entire database workstream unblocks in one step.

Credentials were **not guessed**. Attempting them would be credential attacking.

### D2. PDF engine, after the extraction failure
QuestPDF passed geometry, shaping and font embedding but **7 of 8 Arabic fixtures extract in visual order**, which fails the searchable-PDF requirement.

Choose: **Chromium/Playwright (MIT)** — best shaping, extraction order must be measured · **iText + pdfCalligraph** — purpose-built, commercial · or accept non-searchable Arabic PDF and drop the requirement. My view: measure Chromium first, because it is free and the failure mode is measurable.

### D3. The editable grid, now that DataGrid is deprecated
DataGrid 12.1.2 works (proven), but is officially deprecated and its free successor `TableView` is read-only. This is the product's central screen. Decide: stay on deprecated DataGrid · `TableView` + edit form · third-party grid · or keep editing outside the grid.

### D4. QuestPDF eligibility — for completeness only
Revenue under USD 1M consolidated · not public-sector · not publicly traded. **Even if eligible, QuestPDF still fails D2's extraction gate**, so this no longer decides the PDF engine by itself.

### D5. Which database is authoritative — and what happens to the 2007 records
A-oct23 and A-apr24 are **mutually divergent**; neither is a superset. B/C are one source largely contained in A.

**The decisive question:** was the 2007 database carried forward and edited into the 2025 one, or replaced/reset? Descendancy means B's unique records were later deleted and must not be resurrected; a separate edition means they must be preserved. These require opposite migrations and no byte-level method can distinguish them.

### D6. Retire the legacy client, or keep it
Rotation of the database password is functionally **retirement** of the legacy application, because the connect string is compiled into `marriage.exe`/`.pbd`/`.PBL` and is identical across all three generations — it was never rotated. A PowerBuilder 6 rebuild is the only way to rotate and stay operational.

### D7. The unsupported development host
Windows 10 Pro 20H2 (19042) is outside the .NET 10 support matrix and Avalonia Tier 3. Development continues fine; **delivery on this OS should not be offered**. Provisional end-user baseline: **Windows 11 24H2 or later**. The host will not be changed by me.

### D8. Repository strategy
Still no `.git`. Live GitHub credentials are in Windows Credential Manager, so a `git push` would succeed silently. Order: move evidence out → apply ignore policy → **then** `git init` → gates on the index → text-only first commit. Nothing was executed.

### D9. `C:\sqlany50` — retain, quarantine, or remove
Retained untouched as evidence, per instruction. It remains a **hazard**: a working engine beside the originals. Recommend quarantining it once the VM lab is self-sufficient.

### D10. Operational facts for printing and scope
Which of the 97 label stocks are used · envelope size (object says A4 portrait, menu says C5) · real printer(s) · whether the two dead label windows matter · what `recom_by` ("بمعرفة") actually means · whether the forensics folder is cloud-synced.

---

## 2. Decisions I made autonomously, with rationale

| Decision | Choice | Why |
|---|---|---|
| Hypervisor | **VMware Workstation 17.6.2** (already installed) | brief says use an existing operational hypervisor; QEMU would add a second stack for no gain |
| DOS/FreeDOS route | **Rejected on evidence** | all binaries are PE32 i386; no DOS component exists in the install or the media |
| VM provenance | **Clone both disks**, never boot the original | the guest has two disks and no snapshots; booting writes to the user's assets |
| VM isolation | **No NIC at all** (not merely host-only), no shares, no DnD, no USB | brief requires no host browsing and no internet; host-only still exposes an adapter |
| VM RAM | 512 MB | host had ~1.4 GB free; the guest default was 1024 |
| Engine provenance method | **PE headers + version resources**, no execution | instruction: do not assume architecture from filenames |
| Reconciliation method | **content-level with length stratification** | page positions cannot support record claims; stratification removes vocabulary bias |
| Schema confidence | **refused to assert constraints** | nullability/keys/triggers are not recoverable from bytes |
| Word verification | **COM automation on a copy**, `OpenAndRepair := $false` | proves no silent repair; avoids modifying the artifact |
| Printing | **Not attempted** | physical action on user hardware, outside authorisation |

---

## 3. What is genuinely blocked, and by what

| Blocker | Cause |
|---|---|
| Schema, triggers, keys, row counts | **guest credentials** (D1) |
| Row-level reconciliation | guest credentials; content-level done instead |
| OS-level IME verification | requires a human at a real keyboard |
| Physical print calibration | requires owner consent + consumables |
| GitHub visibility | no `gh`, no GitHub tool; and stored credentials invalidate naive tests |
| SQL Anywhere 5.5 licence validity | licence text absent from all six disks |
