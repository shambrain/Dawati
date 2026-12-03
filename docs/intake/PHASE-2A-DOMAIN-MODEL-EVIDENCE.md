# Phase 2A — Domain model evidence

**Status: proposal, not implementation schema.** Field semantics are evidenced; constraints are not.
**Companion:** `PHASE-2A-DOMAIN-MAPPING.md` (full field table + validation queries), `PHASE-2A-SERIAL-NUMBER-SAFETY-DESIGN.md`.

---

## 1. The model, as the operator actually names it

```
فئة      Category   (catg)
  └── العائلة  Family   (subcatg)   ← owns the serial number
        └── اسم    Name     (name)         ← individuals in the family
```

The middle level is **Family**, not "subcategory". Source: the recovered Arabic menu and DataWindow headings (`ادخال الفئة` → `أدخال أسم العائلة` → `ادخال أسماء الأفراد`), and `subcategory`'s own column headings (`فئة` = ctg, `العائلة` = s_ctg, `تسلسل` = sn).

**Hierarchy direction CONFIRMED** by structure, not by wording: `subcatg.ctg` is a key column referencing `catg`; `dw_selection_subcategory` orders by `subcatg.ctg` then `subcatg.s_ctg`; selection filters `where ctg = :pctn`. An earlier specialist argued the order was inverted; the storage contradicts it.

## 2. Field semantics — CONFIRMED

| Field | Meaning | Evidence |
|---|---|---|
| `subcatg.sn` | **the** serial number; the family is the numbered unit | gap/range features operate on `subcatg`, never on `name` |
| `mr` | **leading honorific**, default `السيد/ `, required | validation text "First respected word is required"; printed before the name |
| `last_word` | **trailing honorific**, default `المحترم`, required | "last respected word is required"; printed after the name with **five literal spaces** |
| `full_name` | stored **and** recomputed on save as `trim(name_1..5)` joined by single spaces, **no final trim** | `w_namedetail` save handler |
| `mark` | print selection, `'1'`/`'0'`, set at three levels (category → family → name) | selection SQL and every print DataWindow filter |
| `intro_by` | "entered by" | heading `ادخلت بوسطة` |
| `recom_by` | "by / with the knowledge of" — likely recommender; exact role unconfirmed | heading `بمعرفة` |
| `intro_dt` | entry date | heading `تاريخ الأدخال` |

Label print expression, which fixes the order definitively:
`trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)`

## 3. The identity problem — the most important design constraint

The `name` DataWindow's **update key is `(ctg, s_ctg, full_name)`** — three columns, **no surrogate**.

Consequences that make a surrogate key mandatory in Dawati:
1. Two people with an identical full name in the same family are **indistinguishable** by key.
2. `full_name` is **derived**, so editing any name component changes the row's identity.
3. If a historical row's `full_name` does not match its components, an update keyed on it may fail to find its own row.

**Design rule:** new integer surrogate PK per row; retain `(ctg, s_ctg, full_name)` plus a `LegacyKeyHash` for provenance; **never merge rows that collided** under the legacy key — flag them for human review. Whether the database enforces uniqueness is **BLOCKED**.

## 4. Preserved-value rule

`full_name` is stored *and* recomputed. Where a recomputed value would differ from the stored one, **show the difference and let the operator accept it**; never silently overwrite. This is a deliberate improvement over the legacy behaviour, which overwrites without notice.

## 5. Target shape (proposal)

`Category(Id, Code, Name, …)` · `Family(Id, CategoryId, Code, SerialNumber?, EnteredBy?, RecommendedBy?, EntryDate?, …)` · `Name(Id, FamilyId, Part1..Part5, HonorificPrefix, HonorificSuffix, FullName, …)` · plus `PrintSelection` (separate from `LegacyPrintMark`), `LegacySourceRow` (provenance), `ImportBatch`, `AuditEvent`.

Imported values immutable by default; every edit writes before/after to the audit trail.

## 6. Blocked before the schema can be finalised

Nullability · defaults · primary/unique constraints · foreign keys and **referential actions** · indexes · triggers · true charset and collation · `sn` uniqueness in real data · row counts.

**Nothing in this document should be treated as a migration mapping.** It is a proposal grounded in source evidence, awaiting catalog confirmation.
