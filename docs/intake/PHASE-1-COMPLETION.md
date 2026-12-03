# Phase 1 completion report — forensic intake

**Completed:** 2026-11-30
**Scope:** understand what exists, what the legacy application actually does, and what historical data is present. **No UI built, no data migrated, no original modified, nothing published.**
**Final integrity check:** 413 / 413 originals unchanged (re-verified 2026-11-30T15:49Z).

---

## 1. What was achieved

| Deliverable | Status | Location |
|---|---|---|
| Project-state report | **Complete** | `docs/intake/PROJECT-STATE.md` |
| Source inventory (3 folders, SHA-256) | **Complete** — 413 files | `docs/intake/SOURCE-INVENTORY.md` + external CSV |
| Nested-archive inventory | **Complete** — 16 members hashed in memory | external `nested-archive-inventory.csv` |
| Cross-snapshot comparison | **Complete** | `docs/intake/CROSS-SNAPSHOT-COMPARISON.md` |
| PowerBuilder object catalogue + **source recovery** | **Complete** | `docs/intake/POWERBUILDER-RECOVERY.md` |
| Database-variant report | **Complete for what bytes can prove**; schema **BLOCKED** | `docs/intake/DATABASE-VARIANTS.md` |
| Legacy workflow map | **Complete** | `docs/intake/WORKFLOW-MAP.md` |
| Feature traceability matrix | **Complete, evidence-updated** | `docs/intake/FEATURE-TRACEABILITY.md` |
| Security report | **Complete** | `docs/intake/SECURITY-REPORT.md` |
| Technical decision report | **Complete; all decisions still gated** | `docs/intake/TECHNICAL-DECISIONS.md` |
| Print geometry evidence | **Complete** — 97 stocks decoded | `docs/intake/PRINT-GEOMETRY-EVIDENCE.md` |
| Open questions | **Complete** | `docs/intake/OPEN-QUESTIONS.md` |
| Hash verification | **Complete — PASS** | `docs/intake/HASH-VERIFICATION.md` |

## 2. The findings that changed our understanding

1. **The two legacy folders are one application, not two versions.** 135 of 136 files are byte-identical; the only difference is the live database. There are **four** distinct database byte-versions, not three.
2. **"Subcategory" is actually `العائلة` — the family.** Recovered from the operator's own menu and column headings. The serial number, "entered by", "recommended by" and entry date belong to the *family*; names hang beneath it. The domain model must say **Category → Family → Name**.
3. **The database snapshots do not form a simple timeline.** A-oct23 and A-apr24 are the *same lineage, mutually diverged* — each is missing roughly 1,843 pages the other has. **Neither is a superset.** The 2007 pair (B/C) shares essentially **zero record pages** with the 2025 pair. "Use the newest file" would silently drop records.
4. **"Fill missing serial numbers" is not gap-filling — it renumbers everything.** It assigns `sn = 1..N` to every family in a category, committing per category. The label is misleading and the operation is not atomic.
5. **The missing-number report has two real defects:** it never reports *trailing* gaps, and it loops unboundedly on duplicate or NULL serials. Reproducing this behaviour faithfully would be actively harmful.
6. **`REFACTION` does not exist in the application source** (0 occurrences in 297 objects). The earlier "silent cascade delete" hypothesis is **not supported**; the app instead *expects the database to refuse* the delete. Still unproven, but the risk is lower than the brief assumed.
7. **`full_name` is derived but stored** — recomputed on save as `trim(name_1..5)` joined by spaces with no final trim. `mr` and `last_word` are **leading and trailing honorifics**, not a title and a "cast" field.
8. **The legacy UI is mixed**: Arabic main menu and Arabic column headings, English message boxes — and the **operator's Arabic vocabulary is now recovered** word for word.
9. **Every report is A4** (paper code 9); only the envelope object is portrait, and it contradicts its own menu caption ("Envelope 23X16" = C5).
10. **PDFsharp 6.5.0 is AGPL-3.0-only, not MIT.** A decision-critical licensing trap avoided.
11. **The workstation OS is unsupported** — Windows 10 **Pro 20H2**, and .NET 10 supports only Windows 10 LTSC/Enterprise.
12. **Avalonia's text engine is genuinely good and its application surface is unproven** — BiDi ordering passed 26/26 against two independent implementations, but backspace over a diacritic can leave an orphaned mark and DataGrid/IME are untested.

## 3. What is verified versus still blocked

| Verified (CONFIRMED) | Blocked |
|---|---|
| PB6 source recovered; 297 objects byte-exact; encoding CP1256 | Exact engine version, DDL, nullability, PK/FK, indexes |
| Schema columns/types for `catg`, `subcatg`, `name`, `dberror` | Trigger/procedure bodies (incl. any `REFACTION`) |
| `full_name` / `mr` / `last_word` / `mark` semantics | Row counts, serial ranges, date ranges, duplicates |
| Validation rules and transaction handling | DB code page / collation / encryption |
| All report paper sizes and margins | Which snapshot is authoritative |
| 97 label stocks decoded, 20 exact A4 | Physical print calibration |
| 4 DB variants; page size 2,048; lineage relationships | Restore-from-backup (untested) |
| 413 originals unchanged | GitHub remote visibility (no tool) |

## 4. Decisions still required before phase 2

Blocking:
1. **Supported Windows floor** (G0) — the current OS is outside the .NET 10 support matrix.
2. **Which database(s) are authoritative**, and whether the 2007 records must be preserved separately.
3. **QuestPDF licence eligibility** (revenue, sector, public trading).
4. **Legacy credential rotation** — independent of everything else.
5. **Repository strategy** — move evidence out, apply the ignore policy, then `git init`. Currently there is **no repository at all**.

Non-blocking but needed soon: which reports/labels are actually used; envelope size; real printer(s); one operator or several; Arabic/English default.

## 5. Risks carried into phase 2

| Risk | Severity |
|---|---|
| Choosing one DB snapshot silently loses records present only in another | **Critical** |
| Family/name identity is `(ctg, s_ctg, full_name)` — no surrogate; duplicate full names are indistinguishable | High |
| Reproducing the "fill serials" renumber would destroy intentional numbering | High |
| Arabic editing defects (diacritic backspace) in the chosen UI layer | High |
| Unsupported OS invalidating deployment support | High |
| `AvaloniaUI.DiagnosticsSupport` / `TreeDataGrid` declare no licence | Medium |
| Evidence still inside the project folder with no Git protection | Medium (latent) |

## 6. Next safe action

**Do not start implementation.** The correct next step is the **isolated-VM database session**, because it is the only thing that unblocks schema, triggers, row counts and snapshot selection — and therefore blocks migration design, and therefore blocks most of the domain model.

Order:
1. Owner decisions G0 and snapshot authority (§4 above).
2. Provision an isolated 32-bit Windows VM: snapshot first, network off, work on a **third** copy of variant **B** (smallest, best-dated provenance), per `db-inspection/isolated-vm-protocol.md`.
3. Dump the catalogue read-only: DDL, nullability, keys, indexes, triggers (confirm or refute `REFACTION`), `dberror`, and `COUNT(*)` per table for **all four** variants.
4. Only then design the staging schema and the importer.
5. In parallel and independent of the DB: run the Arabic/BiDi acceptance suite on Windows (interactive, real keyboard + IME) and macOS/Linux; and the QuestPDF/DOCX fixtures.

## 7. Honest limitations of this phase

- **No database engine was executed**, so nothing about the live schema, row counts or triggers is confirmed. Every such item is labelled BLOCKED, not guessed.
- **No print test was performed.** Nothing was printed, rendered or calibrated.
- **No migration exists**, not even a draft — correctly, because the source schema is not yet confirmed.
- **Three specialist disagreements** are recorded rather than smoothed over: the `فئة`/`العائلة` hierarchy direction, arrow-key caret behaviour, and whether the shared backup copy should be treated as canonical. Each is resolved or explicitly left open where evidence is insufficient.
- **Three of my own claims were corrected during the phase** (the legacy UI being "English", `dwr_label1` having no stock, and an intermediate assumption about `full_name` derivation). They are corrected in place with the correction visible.
- **The console repeatedly rendered Arabic as mojibake.** Every Arabic finding in this report was verified by codepoint inspection, not by reading console output. Anyone continuing this work should do the same.
