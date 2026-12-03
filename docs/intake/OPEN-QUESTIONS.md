# Open questions — phase 1

**Rule:** these are questions that the available source evidence genuinely cannot settle. They are not a to-do list for the engineering team, and none of them may be answered by assumption.

Each question states **why it matters** and **what safe default applies until it is answered**, so work can continue without silently inventing an answer.

---

## A. Owner decisions required (blocking)

### A1. Which database is the authoritative source — or are several?
**Context:** four distinct byte-versions exist. A-oct23 and A-apr24 are one lineage with **mutual divergence** — each is missing ~1,843 pages the other has. The 2007-era pair (B/C) shares engine and schema but essentially **zero records** with the 2025 pair.
**Why it matters:** picking one file drops records that only exist in another. Merging them combines two different populations of invitee records.
**Safe default:** import nothing; treat all four as equally authoritative and sealed.

### A2. Is `marriage-apr24\MARRIAGE.DB`’s "today" timestamp expected?
**Context:** its filesystem mtime is **2026-11-30 11:35Z**, ~80 minutes before the folders were created. The session did not write it (hash matches baseline; mtime predates working-copy creation).
**Why it matters:** it may indicate the legacy app was in active use today, or that the file was touched during packaging.
**Safe default:** record it as a provenance fact; attribute **no year** to the database from it.

### A3. Does the business still need the 2007-era records at all?
**Context:** B/C are from 2007-12-15 and share no record pages with the 2025 pair.
**Why it matters:** decides whether migration is "one source" or "two populations that must both be preserved and clearly separated".
**Safe default:** preserve both; never merge.

### A4. Supported Windows floor
**Context:** the workstation is Windows 10 **Pro 20H2** — outside the .NET 10 support matrix entirely, not merely unpatched.
**Why it matters:** gates deployment, packaging and possibly the UI platform.
**Safe default:** no deployment planning until decided.

### A5. QuestPDF licence eligibility
**Context:** Community licence requires < USD 1 M revenue **and** excludes government/public-sector and publicly traded organisations.
**Why it matters:** decides between free, USD 1,999, and choosing a different engine.
**Safe default:** treat PDF engine as unselected.

### A6. Legacy credential rotation
**Context:** cleartext DB password in both PBL generations and the compiled PBD.
**Why it matters:** already compromised; independent of everything else.
**Safe default:** assume compromised; never reuse.

### A7. Repository visibility and evidence relocation
**Context:** no `.git` exists locally; the remote's current visibility is unverified (no GitHub tool connected). Evidence sits inside the project folder.
**Why it matters:** one `git init && git add -A` would stage 164 unignored files.
**Safe default:** do not create a repository; move evidence out first; apply the proposed ignore policy.

## B. Business semantics still unresolved

### B1. `last_word` — what does it mean?
Known: `CHAR(10)`, appears inside `trim()` expressions. A legacy UI label resembles "Cast:" but that is not sufficient evidence.
**Safe default:** keep as an opaque preserved field; never rename or repurpose.

### B2. `full_name` — stored or derived?
Known: `CHAR(130)`, used in display/print. Relationship to `name_1..name_5` unproven.
**Safe default:** preserve both independently; never recompute one from the other.

### B3. `mr` — honorific/title?
Known: `CHAR(14)`, used with `trim()`.
**Safe default:** preserve raw value; do not split into title/first-name fields.

### B4. `mark` — what values, and same meaning in every table?
Known: `CHAR(1)`, actively manipulated by selection SQL. Treated as a selection/print flag.
**Safe default:** keep as historical flag; build a separate modern selection model.

### B5. Is there an event/year dimension?
Known: the owner says the database was reused over many years. No year column has been proven.
**Safe default:** no year is inferred or fabricated anywhere; model an edition only after evidence.

### B6. Does deleting a subcategory intentionally delete its names?
Known: a `REFACTION` trigger is suspected. **Unverified** — trigger text is blocked behind the engine.
**Safe default:** archive instead of hard delete; require an impact preview.

### B7. Serial-number rules
Known: `subcatg.sn` drives gap reporting and range selection. Uniqueness, reuse across years and gap-fill scope are unproven.
**Safe default:** preserve gaps; never renumber on import.

## C. Operator workflow (needs the person, not the bytes)

### C1. Which outputs are actually still used?
97 label stocks exist in `pblab60.ini`, plus main list, index, three labels, four label variants and an envelope window. Which subset is live today is unknown.
**Why it matters:** building all of them is waste; building the wrong one is failure.

### C2. Which printer(s) and label stock, physically?
Required for calibration. No printer offsets are stored anywhere in the legacy config.

### C3. Is `w_envelope1` used, and on what envelope size?
**Context:** no envelope stock exists in `pblab60.ini`, so its paper size is defined elsewhere and is currently blocked.
**Safe default:** do not guess an envelope size.

### C4. One operator or several?
Decides local-first SQLite vs the future API/PostgreSQL path. SQLite cannot be safely shared over a network file system, and allows only one writer.

### C5. Arabic or English default on first run?
**Safe default:** detect OS culture, suggest, require explicit confirmation, persist.

### C6. Which Arabic terminology does the operator actually use?
The glossary in `docs/ARABIC-ENGLISH-UX.md` is a draft and must be reviewed by a fluent speaker who knows the business.

### C7. Date calendar and numerals on documents
Preserve existing dates first; do not auto-convert Gregorian/Hijri or Latin/Arabic-Indic digits.

## D. Technical unknowns (not owner questions — these need work, not answers)

| # | Unknown | Blocked by |
|---|---|---|
| D1 | Exact SQL Anywhere engine/built/format version | isolated VM |
| D2 | Code page, collation, encryption state | isolated VM |
| D3 | Table/column types, nullability, PK/FK, indexes | isolated VM |
| D4 | Trigger/procedure/view definitions incl. `REFACTION` | isolated VM |
| D5 | Row counts, serial min/max, date ranges, duplicate groups | isolated VM |
| D6 | Whether PB6 source exports fully recover scripts and print blocks | PowerBuilder parser / PB6 IDE |
| D7 | Avalonia Unicode BiDi conformance (UBA oracle) | interactive spike |
| D8 | Caret, selection, clipboard, IME behaviour in Arabic | interactive spike |
| D9 | QuestPDF Arabic shaping + logical-order text extraction | document fixtures |
| D10 | DOCX round-trip in Word and LibreOffice | document fixtures |
| D11 | Physical print calibration on the real printer | hardware |
| D12 | Backup **restore** (not just backup) | implementation + test |
| D13 | Avalonia DataGrid 12.1.2 binary compatibility with 12.2.0 | vendor statement / gate G2 |
| D14 | Redistribution rights for `AvaloniaUI.DiagnosticsSupport`, `TreeDataGrid` (no licence declared) | vendor |
| D15 | Whether `Dawati-Forensics` is cloud-synced | owner check |

## E. Questions deliberately NOT asked

Recorded so nobody re-opens them as if unsettled:
- "Is PowerBuilder 6 the source?" — **CONFIRMED** by the `HDR*PowerBuilder…0600` header.
- "Is there a transaction log we should also copy?" — **CONFIRMED absent**; each DB is closed at rest.
- "Is the DB page size 2048?" — **CONFIRMED** 8/8 checks.
- "Are the two snapshot folders different app versions?" — **CONFIRMED identical**, 135/136 files.
- "Did our work modify anything?" — **CONFIRMED no**; 413/413 hashes unchanged.
