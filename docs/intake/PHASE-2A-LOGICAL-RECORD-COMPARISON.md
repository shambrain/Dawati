# Phase 2A — Logical record comparison

**Question:** do the four databases contain the *same records*?
**Answer method:** content-level comparison, because Phase 1's page-position comparison cannot answer it (see `PHASE-2A-EVIDENCE-ADDENDUM.md` Correction A).

**Scripts:** `Dawati-Forensics\db-inspection\logical-content-compare.py`, `logical-length-stratified.py`, `probe-page-structure.py`
**Raw output:** `logical-content-comparison.json`, `logical-length-stratified.json`

---

## 1. Method

1. Read each database **read-only** (`'rb'`), in 2,048-byte pages (page size proven in Phase 1).
2. On each page, extract maximal runs of printable bytes (≥ 4 characters).
3. Decode runs as **CP1256** (the code page evidenced by the PowerBuilder source), normalise **whitespace only**, and discard runs without at least two letters.
4. Build two independent measurements:
   - **Content multiset** — every distinct string and how many times it occurs. This is position-independent, so a record that moved pages still matches.
   - **Page content fingerprint** — an order-independent digest of the strings on a page. Identical fingerprints mean two pages carry the same *content* even if their bytes differ.
5. Compare all six pairs, and repeat the comparison **stratified by string length** to separate genuine record overlap from shared vocabulary.

### Why length stratification matters
Honorifics (`السيد/`, `المحترم`), category labels and very common given names recur in almost every record. If two databases share only that vocabulary, short-string overlap will look high while long-string overlap collapses. Conversely, a real record overlap survives at 25+ and 40+ characters. **The 40+ bucket is the most trustworthy signal** and is the one used for conclusions.

## 2. Volume per variant

| Variant | Pages | Distinct content strings | Total occurrences | Distinct Arabic strings |
|---|---:|---:|---:|---:|
| A-oct23 | 2,644 | 26,536 | 374,917 | 22,708 |
| A-apr24 | 2,644 | 25,292 | 359,691 | 21,582 |
| B | 1,522 | 20,262 | 194,923 | 16,672 |
| C | 1,687 | 20,128 | 218,216 | 16,539 |

## 3. Results — all strings (≥ 4 chars)

| Pair | Shared distinct | Only in first | Only in second | Jaccard | Matched occurrences |
|---|---:|---:|---:|---:|---|
| A-oct23 ↔ A-apr24 | 22,600 | 3,936 | 2,692 | 0.773 | 90.2 % / 94.0 % |
| A-oct23 ↔ B | 14,574 | 11,962 | 5,688 | 0.452 | 45.6 % / **87.8 %** |
| A-oct23 ↔ C | 14,581 | 11,955 | 5,547 | 0.455 | 48.6 % / **83.4 %** |
| A-apr24 ↔ B | 13,836 | 11,456 | 6,426 | 0.436 | 46.7 % / **86.1 %** |
| A-apr24 ↔ C | 13,845 | 11,447 | 6,283 | 0.439 | 49.7 % / **81.9 %** |
| **B ↔ C** | **20,111** | 151 | 17 | **0.992** | 96.4 % / 86.1 % |

## 4. Results — long strings only (≥ 40 chars), the conservative signal

| Pair | Distinct first | Distinct second | Shared | Jaccard | % of first shared | % of second shared |
|---|---:|---:|---:|---:|---:|---:|
| A-oct23 ↔ A-apr24 | 1,603 | 1,480 | 1,262 | 0.693 | 78.7 % | 85.3 % |
| A-oct23 ↔ B | 1,603 | 828 | 750 | 0.446 | 46.8 % | **90.6 %** |
| A-oct23 ↔ C | 1,603 | 825 | 750 | 0.447 | 46.8 % | **90.9 %** |
| A-apr24 ↔ B | 1,480 | 828 | 741 | 0.473 | 50.1 % | **89.5 %** |
| A-apr24 ↔ C | 1,480 | 825 | 741 | 0.474 | 50.1 % | **89.8 %** |
| **B ↔ C** | 828 | 825 | 825 | **0.996** | 99.6 % | **100.0 %** |

The pattern is stable across every bucket (3–7, 8–14, 15–24, 25–39, 40+): **B and C are almost entirely contained in A's content**, and A holds roughly twice as much distinct long content as B or C. This is not a short-string artefact.

## 5. What each pair means

### B ↔ C — near-total containment
100 % of C's long strings appear in B; 99.6 % of B's appear in C. C has 165 more pages and ~12 % more content occurrences but almost the same distinct vocabulary.

**Reading:** C is the same database as B, later the same day (Phase 1: ZIP timestamps 09:09:42 → 11:19:42, with `BACKUP.BAT` performing the 09:09 backup). C added content — most of it using names already present, which is why occurrences rose while distinct strings did not.
**Confidence: STRONG INFERENCE.**

### A-oct23 ↔ A-apr24 — same lineage, genuinely divergent
78.7 % / 85.3 % of long strings shared. Each file holds material the other lacks: 341 long strings only in A-oct23, 218 only in A-apr24.

**Reading:** one lineage at two states; **neither is a superset.** Choosing one silently loses the other's unique content.
**Confidence: STRONG INFERENCE** (identical size and page count, high content overlap, mutual unique material).

### A ↔ B, A ↔ C — containment, not independence
About **90 % of B/C's long strings are present in A**, while only ~47–50 % of A's appear in B/C.

**Reading:** consistent with A being a **later, larger state of the same record population** that retains most 2007 content. It is *not* consistent with two independent populations, which is what Phase 1 claimed.

**However**, this pattern is also produced by a **recurring annual set**: if the same families are invited each year, the same names recur and overlap stays high without A descending from B. Content comparison cannot distinguish these. **UNKNOWN.**

### Why the page-level numbers were misleading
Phase 1 found only 4 of A-oct23's 1,810 data pages appearing verbatim in B, and concluded independence. At content level, 199–204 pages carry identical content fingerprints and ~90 % of B's long strings appear somewhere in A. The records are largely shared; the **pages are not**, because the B-tree layout was rebuilt. That is precisely the distinction Correction A required.

## 6. Limits — read before quoting any number

1. **A string run is not a record.** Table and row boundaries are unknown without the engine. This is content overlap, **not row identity**.
2. **Free space may retain deleted text**, inflating overlap. Every overlap figure is an **upper bound**.
3. **Decoding is a hypothesis.** Runs are decoded as CP1256. If the database uses another code page, absolute strings are wrong — but the comparison stays valid because all variants are decoded identically.
4. **A long name can be split** by binary bytes inside the row, producing fragments and understating overlap.
5. **Multiplicity is a lower bound on duplication**; matching `min(count)` cannot tell whether two identical names are two people or one person plus retained free space.
6. **No nullability, whitespace significance, or empty-vs-NULL distinction** can be recovered this way.

## 7. Verdict

| Statement | Confidence |
|---|---|
| B and C hold essentially the same records | **STRONG INFERENCE** |
| A-oct23 and A-apr24 are one lineage with mutual divergence | **STRONG INFERENCE** |
| **"A and B/C are separate record populations" — Phase 1 claim** | **WITHDRAWN** |
| A contains most of the 2007 record content, plus roughly twice as much total | **STRONG INFERENCE** |
| Whether A *descends from* B/C or is a recurring annual set | **UNKNOWN** |
| Exact row-level identity between any two variants | **BLOCKED** — needs the engine |
| Which variant is authoritative | **UNKNOWN** — no evidence supports choosing |
