# Phase 2A — Four-variant reconciliation

**Purpose:** classify the four database byte-versions using **logical** evidence, replacing Phase 1's page-position reasoning.
**Companion:** `PHASE-2A-LOGICAL-RECORD-COMPARISON.md` (method and numbers), `PHASE-2A-EVIDENCE-ADDENDUM.md` (corrections).

---

## 1. The four variants

| Label | Path(s) | Bytes | Pages | SHA-256 |
|---|---|---:|---:|---|
| **A-oct23** | `marriage-oct23\MARRIAGE.DB` | 5,414,912 | 2,644 | `fc8e0ac3…534be2` |
| **A-apr24** | `marriage-apr24\MARRIAGE.DB` | 5,414,912 | 2,644 | `a0e64e76…20ff25d` |
| **B** | `*\backup\MARRIAGE.DB`, `marriage.zip!MARRIAGE.DB` | 3,117,056 | 1,522 | `fabfb4c0…c6ab27` |
| **C** | `newmariiage.zip!MARRIAGE.DB` | 3,454,976 | 1,687 | `4a4266fa…98d6db90` |

Physical page size 2,048 (Phase 1, 8/8 proven). "A"/"B"/"C" are identifiers, **not** chronology.

## 2. Relationship matrix — logical evidence

Each cell gives: shared long content strings (≥ 40 chars) / % of the smaller side contained / mutual unique material.

|  | A-oct23 | A-apr24 | B | C |
|---|---|---|---|---|
| **A-oct23** | — | 1,262 shared · 78.7 %/85.3 % · 341 / 218 unique | 750 · **90.6 % of B** · 853 / 78 | 750 · **90.9 % of C** · 853 / 75 |
| **A-apr24** | | — | 741 · **89.5 % of B** · 739 / 87 | 741 · **89.8 % of C** · 739 / 84 |
| **B** | | | — | **825 · 100 % of C · 3 / 0** |
| **C** | | | | — |

Reading the diagonal neighbourhood: **B and C are effectively the same content.** **A-pair is a divergent pair.** **A contains ~90 % of what B and C hold.**

## 3. Classification against the six required categories

| Category | Applies to | Evidence | Confidence |
|---|---|---|---|
| **Exact copy** | none | all four hashes differ; B is one hash reachable by several paths | CONFIRMED |
| **Partial backup** | **B** — a 2007 backup, then superseded | `BACKUP.BAT` = `pkzip marriage marriage.db`; B's mtime 2007-12-15 09:09:42 matches `marriage.zip`'s member timestamp to the second | STRONG INFERENCE |
| **Later state of the same database** | **C** — 11:19 the same day | 100 % of C's long strings appear in B; C has 165 more pages and ~12 % more occurrences | STRONG INFERENCE |
| **Diverged versions** | **A-oct23 vs A-apr24** | identical size and page count; 78.7 %/85.3 % content overlap; each holds unique material | STRONG INFERENCE |
| **Independent historical populations** | **none supported** | Phase 1 claimed this for A vs B/C; content evidence contradicts it | **WITHDRAWN** |
| **Combination** | **overall** | backup + later state (B→C), plus a diverged pair (A/A) plus cross-era containment (B/C ⊂ A content) | STRONG INFERENCE |

**Verdict: a combination of partial backup, later state, and diverged versions — not four independent populations.**

## 4. What this changes for the project

### The good news
The data is far less fragmented than Phase 1 implied. There are not four unrelated record sets. There are two observable lineages and one likely succession, with heavy content continuity.

### The problem that remains
**No variant can be selected, and the reason is now sharper, not weaker:**

- A-oct23 and A-apr24 are **mutually divergent**. Whichever you pick, you lose ~218–341 long strings the other holds. There is no superset.
- B and C are near-identical to each other but **together are largely contained in A**. Importing all three would therefore create massive duplication — and we cannot yet tell whether a name appearing in both B and A is *one person seen twice* or *two people with the same name*.
- A is ~2× the size of B/C but that is not proof it supersedes them: a record present in B could have been **deleted** by 2025.

### The specific risk that must be resolved before any migration
If A descends from B by ordinary editing, then B's unique 78 strings are records that were later deleted or changed — and importing B separately would **resurrect deleted records**. If instead the database was reset and B is an independent edition, those records are legitimately separate and must be preserved.

**These two readings demand opposite migration decisions.** Only row-level comparison with the engine can tell them apart — and even that may not, which is why the owner's testimony matters.

## 5. Recommendation

1. **Do not select a canonical database.** Not supported by evidence.
2. **Treat B and C as one source** (C later, B its backup) rather than two.
3. **Treat the A pair as one source with two divergent states**, and plan to reconcile them row-wise before choosing.
4. **Ask the owner the decisive question:** was the 2007 database *carried forward and edited* into the 2025 one, or *replaced/reset* at some point? No byte-level method can answer this; the person who used it can.
5. Only after that: decide whether the 2007 material is (a) historical residue of the same population, (b) a separate edition to preserve, or (c) superseded and to be archived read-only.

## 6. Blocked

Everything row-level: exact shared row counts, conflicting values for apparent matches, duplicate multiplicity, orphaned references, referential integrity. All require the SQL Anywhere engine in the isolated lab — see `PHASE-2A-VM-LAB-SPECIFICATION.md`.
