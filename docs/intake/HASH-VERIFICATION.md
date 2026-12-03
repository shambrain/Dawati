# Hash verification and provenance ledger

**Purpose:** prove that no original evidence file was modified during the phase-1 forensic work, and that every analysed copy is traceable to a sealed original.

---

## 1. Baseline

| Item | Value |
|---|---|
| Baseline manifest | `C:\Users\shambrain\Documents\Dawati-Forensics\inventory\source-inventory-all.csv` |
| Captured | 2026-11-30T13:13:34Z |
| Files | 413 |
| Bytes | 121,296,985 |
| Distinct SHA-256 | 210 |
| Hash failures | 0 |
| Algorithm | SHA-256 via `Get-FileHash` (PowerShell 5.1) |

## 2. Re-verification after forensic work

| Run | Time (UTC) | Files checked | Unchanged | Changed / missing | Result |
|---|---|---:|---:|---:|---|
| Full re-hash of all originals | 2026-11-30T13:22:33Z | 413 | 413 | 0 | **PASS — originals unmodified** |

Command: `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Users\shambrain\Documents\Dawati-Forensics\reports\Test-OriginalsUnchanged.ps1`

Machine-readable: `…\reports\hash-verification-summary.json`, `…\reports\hash-verification-detail.csv`.

**Result: PASS.** Every one of the 413 original files was byte-identical to its session-start hash after the inventory, archive inspection, copy operations, PowerBuilder analysis and database analysis that ran concurrently.

## 3. Disposable working copies

| Item | Value |
|---|---|
| Location | `C:\Users\shambrain\Documents\Dawati-Forensics\working-copies\` |
| Method | `robocopy /E /COPY:DAT` from sealed originals, then SHA-256 verified per file |
| Files verified | **413 / 413** |
| Missing | 0 |
| Hash mismatches | **0** |
| Ledger | `…\working-copies\copy-ledger.csv` |

Every ledger row records: operation, snapshot id, original relative path, original SHA-256, working-copy path, working-copy SHA-256, hash-match boolean, source-modified flag, timestamp, tool, operator note.

### Why copies matter here
The originals sit inside the project folder under `Documents\GitHub\`. Copies isolate all analysis from any accidental write, and give a disposable object to relax permissions on for the future isolated-VM session **without** ever relaxing the sealed originals.

## 4. Attribute state

| Group | Count | Attributes |
|---|---:|---|
| Ordinary evidence files | 409 | `Archive` |
| Database files | 4 | `ReadOnly, Archive` |

The four databases were already `ReadOnly` before this session. **No attribute was changed by us.** `ReadOnly` was preserved deliberately on the working copies too, so that a careless script fails loudly rather than silently rewriting a copy.

## 5. Manifest reconciliation (independent cross-check)

The earlier static study's `docs/ARCHIVE-MANIFEST.csv` was reconciled against bytes on disk:

| Result | Count |
|---|---:|
| Manifest outer-file rows matching a local file by path **and** SHA-256 | **277 / 277** |
| Local files absent from the manifest | 1 (`marriage-apr24\MARRIAGE.DB`) |
| Manifest rows with no local counterpart | 0 |

This independently confirms the earlier analysis's hashes were correct, and isolates the one artifact it never saw.

## 6. Operations performed, with safety classification

| Operation | Target | Wrote? | Safety |
|---|---|---|---|
| Recursive enumeration + SHA-256 | originals | no | read-only |
| ZIP central-directory read + member hashing in memory | `marriage.zip`, `newmariiage.zip` | no | read-only, no extraction over sources |
| `robocopy /E` | originals → forensics | reads originals only | safe |
| Per-file hash verification of copies | copies | no | read-only |
| Header byte reads (PBL, DB) | working copies | no | read-only |
| `pblab60.ini` parse | working copy | no | read-only |
| DB block/page analysis | working copies | no | read-only, `'rb'` mode only |
| `.gitignore` behaviour test | `%TEMP%` sandbox | temp only | outside project |
| Legacy EXE / installer / DB engine execution | — | **never** | prohibited |

## 7. Known deviation, disclosed

One read-only 200-byte peek of the **original** `PB6-SQLANY\DISKIMGS\DISK02\DBLOGT` occurred early in the DB analysis (before the working-copy set was complete) to classify that payload as an installer fragment. It mutated nothing, and the conclusion rests on path, filename convention and `SETUP.INF` — not on that peek.

## 8. Standing rule

Any future forensic step must repeat this pattern: hash before, work on a copy, hash after, record the ledger row. A backup or export is not accepted until it has been restored and verified.
