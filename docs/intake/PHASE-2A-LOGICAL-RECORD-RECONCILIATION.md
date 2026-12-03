# Phase 2A — Logical record reconciliation

**What this is:** reconciliation at the **content** level, which is the strongest level achievable without executing the engine.
**What this is not:** row-level reconciliation. That is **BLOCKED** and is stated plainly in §5.

**Companion:** `PHASE-2A-LOGICAL-RECORD-COMPARISON.md` (method, limits), `PHASE-2A-FOUR-VARIANT-RECONCILIATION.md` (classification).
**Scripts:** `…\db-inspection\logical-content-compare.py`, `logical-length-stratified.py`, `probe-page-structure.py`, `scan-schema-identifiers.py`, `probe-charset.py`

---

## 1. Why page similarity was rejected

Phase 1 compared **page positions** and concluded the 2007 and 2025 databases were "separate record populations" because only 4 of 1,810 data pages matched. That is a statement about layout, not records, and it was wrong. Records that move pages, or pages rebuilt by a B-tree reorganisation, destroy page-position overlap without changing a single record.

Correction A in the evidence addendum withdrew that conclusion. This document is the replacement evidence.

## 2. Method

Text runs are extracted from every 2,048-byte page, decoded as CP1256, whitespace-normalised only, and filtered to runs with at least two letters. Two measures are then computed:

- **content multiset** — every distinct string and its occurrence count, independent of position;
- **page content fingerprint** — an order-independent digest of the strings on a page, so a page that moved but kept its content still matches.

The comparison is then repeated **stratified by string length**, because short strings are dominated by shared vocabulary (honorifics, common names, category labels). If an apparent overlap is only vocabulary, it collapses at 25+ and 40+ characters. It does not.

## 3. Results — long strings only (≥ 40 characters)

| Pair | Distinct A | Distinct B | Shared | % of A | % of B |
|---|---:|---:|---:|---:|---:|
| A-oct23 ↔ A-apr24 | 1,603 | 1,480 | 1,262 | 78.7 % | 85.3 % |
| A-oct23 ↔ B | 1,603 | 828 | 750 | 46.8 % | **90.6 %** |
| A-oct23 ↔ C | 1,603 | 825 | 750 | 46.8 % | **90.9 %** |
| A-apr24 ↔ B | 1,480 | 828 | 741 | 50.1 % | **89.5 %** |
| A-apr24 ↔ C | 1,480 | 825 | 741 | 50.1 % | **89.8 %** |
| **B ↔ C** | 828 | 825 | **825** | 99.6 % | **100.0 %** |

The same pattern holds in every length bucket (3–7, 8–14, 15–24, 25–39, 40+), so it is not a short-string artefact.

## 4. Interpretation

| Conclusion | Confidence |
|---|---|
| **B and C contain essentially the same records** — C is B's later same-day state | **STRONG INFERENCE** |
| **A-oct23 and A-apr24 are one lineage, mutually divergent**; neither is a superset | **STRONG INFERENCE** |
| **~90 % of B/C's content also appears in A** — they are **not** independent populations | **STRONG INFERENCE** |
| A holds roughly twice the distinct content of B or C | **CONFIRMED** (count) |
| Whether A *descends from* B/C, or is a recurring annual set that reuses the same names | **UNKNOWN** |
| Exact shared-row counts, per-field conflicts, duplicate multiplicity, orphans | **BLOCKED** |

### Why the last row matters most
A descending from B and a recurring annual set produce **identical** content-overlap signatures. They demand **opposite** migrations: descendancy means B's unique records were later deleted and must not be resurrected; a recurring set means B is a separate edition that must be preserved. Only the owner's testimony plus row-level comparison can separate them.

## 5. BLOCKED — true row-level work

The brief asked for type-aware record fingerprints preserving column identity, data type, NULL state, empty string, whitespace, encoded content and duplicate multiplicity, with keyed HMACs.

**None of that can be computed without row boundaries, and row boundaries require the engine.** What was done instead is content-level. The distinction is not cosmetic:

- a text run is **not** a record; it can span columns or be truncated by binary bytes;
- **free space may retain deleted text**, so every overlap figure is an **upper bound**;
- **NULL vs empty vs spaces cannot be distinguished** from bytes;
- **multiplicity is a lower bound** — two identical names may be one person seen twice or two people.

Candidate keys were **not** used for reconciliation. The application's update key `(ctg, s_ctg, full_name)` has not been validated for uniqueness on real data, and using an unvalidated key would manufacture false matches.

## 6. What the engine will add

With the lab unblocked: per-table `COUNT(*)`; `full_name` vs its five components row-by-row; duplicate groups on `(ctg, s_ctg, full_name)`; `sn` NULL/duplicate/gap distribution; date ranges; orphaned children; and a per-row hash over typed, NULL-aware, whitespace-preserving field values — computed **locally**, never uploaded.

Until then, **no canonical database is selected**, and multiple historical databases must be assumed to need coexistence.
