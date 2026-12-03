# Phase 2A — Domain mapping (proposal)

**Basis:** recovered PowerBuilder source (Phase 1) + the constraint that the live catalog is not yet readable.
**Status:** a **proposal for discussion**, not an implementation schema. Fields marked BLOCKED cannot be finalised until the engine confirms type, nullability and constraints.

---

## 1. The domain, corrected

```
Category  فئة      (catg)
   └── Family  العائلة   (subcatg)   ← carries the serial number
          └── Name  اسم        (name)     ← individuals within the family
```

The middle level is **Family**, not "subcategory" (see `POWERBUILDER-RECOVERY.md` §6). This is the operator's own word and it matches the business: an invitation goes to a family, numbered by serial, listing its members.

## 2. Field-by-field traceability

### `catg` → `Category`

| Source column | Type (source-derived) | Meaning | Target | Confidence |
|---|---|---|---|---|
| `ctg` | `char(15)` | category code/name, **update key** | `Category.Code` (preserve exact text incl. padding) | CONFIRMED |
| `mark` | `char(1)` | print selection, `'1'`/`'0'` | `Category.LegacyPrintMark` (historical) — **not** the new selection model | CONFIRMED |

### `subcatg` → `Family`

| Source column | Type | Meaning (evidence) | Target | Confidence |
|---|---|---|---|---|
| `ctg` | `char(15)` | parent category, **key** | `Family.CategoryId` | CONFIRMED |
| `s_ctg` | `char(20)` | family name/code, **key** | `Family.Code` — the `العائلة` value | CONFIRMED |
| `sn` | `number` | **serial number** used by gap report and range selection | `Family.SerialNumber` (`int?` — may be NULL) | CONFIRMED |
| `intro_by` | `char(35)` | heading `ادخلت بوسطة` = **entered by** | `Family.EnteredBy` | CONFIRMED (label + type) |
| `recom_by` | `char(35)` | heading `بمعرفة` = **by / with the knowledge of** | `Family.RecommendedBy` | CONFIRMED (label + type) |
| `intro_dt` | `date` | heading `تاريخ الأدخال` = **entry date** | `Family.EntryDate` | CONFIRMED |
| `mark` | `char(1)` | print selection | `Family.LegacyPrintMark` | CONFIRMED |

> `recom_by` is the least certain semantic. `بمعرفة` literally means "by/through the knowledge of". It is most likely "recommended by" but the exact business meaning — recommender, referrer, or introducer — should be confirmed with the operator. **STRONG INFERENCE only.**

### `name` → `Name` (individual)

| Source column | Type | Meaning (evidence) | Target | Confidence |
|---|---|---|---|---|
| `ctg` | `char(15)` | parent category, **key** | `Name.FamilyId` (via family) | CONFIRMED |
| `s_ctg` | `char(20)` | parent family, **key** | (as above) | CONFIRMED |
| `full_name` | `char(130)` | display name, **key**, recomputed on save | `Name.FullName` — **preserved as stored** | CONFIRMED |
| `name_1` | `char(26)` | first name part, **required** | `Name.Part1` | CONFIRMED |
| `name_2`…`name_5` | `char(26)` | parts 2–5, optional | `Name.Part2`…`Part5` | CONFIRMED |
| `mr` | `char(14)` | **leading honorific**, default `السيد/ `, required, printed before the name | `Name.HonorificPrefix` | CONFIRMED |
| `last_word` | `char(10)` | **trailing honorific**, default `المحترم`, required, printed after the name | `Name.HonorificSuffix` | CONFIRMED |
| `mark` | `char(1)` | print selection | `Name.LegacyPrintMark` | CONFIRMED |

### `dberror` → error lookup (not domain data)

| Column | Meaning | Target |
|---|---|---|
| `err_code` | error number | `LegacyErrorText.Code` (optional import) |
| `err_text` | message text | `LegacyErrorText.Message` |

Purpose: `f_dberror` selects `err_text` for a numeric code. It is an **error-message catalogue**, not invitation data. Types/row count **BLOCKED**.

## 3. The `full_name` question — settled, with a caveat

**CONFIRMED:** `full_name` is a real stored `char(130)` column *and* it is recomputed on save as:

```
trim(name_1) + " " + trim(name_2) + " " + trim(name_3) + " " + trim(name_4) + " " + trim(name_5)
```

Always five components, single spaces, **no final trim** — so a record with only three parts stored has two trailing spaces inside `full_name`.

**What is NOT settled:** whether every historical row still equals that concatenation. Rows edited by an older build, or by a path that did not recompute, could differ. This must be **measured per row** once the engine is available, and it is one of the checks in the migration ledger.

**Design rule for Dawati:** store `FullName` as a preserved value. Recompute *for display* only. When the operator edits a name, show the recomputed value as a **diff** and require acceptance — never silently overwrite. This is a deliberate improvement over the legacy behaviour, which overwrites without notice.

## 4. The identity problem (most important risk in this document)

The `name` DataWindow's **update key is `(ctg, s_ctg, full_name)`** — three columns, no surrogate.

Consequences:

1. **Two people with an identical full name in the same family cannot be distinguished** by the legacy application. Whether the database *enforces* uniqueness is **BLOCKED**; whether the application behaves correctly if duplicates exist is doubtful (an UPDATE keyed on all three columns would affect both rows).
2. **`full_name` is used as identity, but it is derived.** Editing any name component changes the identity of the row. If a historical row's `full_name` does not match its components, updating it could fail to find its own row.
3. Migrating to a surrogate key is therefore not cosmetic — it is **required for safety**, and the legacy key must be retained as provenance.

**Design rule:** new integer surrogate PK for every row. Retain `(ctg, s_ctg, full_name)` as `LegacyKeyHash` plus the raw values, to prove origin and to detect collisions. **Never merge rows that collided under the legacy key** — flag them for human review.

## 5. Proposed target shape (not final)

```
Category      Id, Code, Name, IsArchived, CreatedUtc, UpdatedUtc, LegacyPrintMark?
Family        Id, CategoryId, Code, SerialNumber?, EnteredBy?, RecommendedBy?, EntryDate?,
              IsArchived, LegacyPrintMark?, LegacyKeyHash
Name          Id, FamilyId, Part1..Part5, HonorificPrefix, HonorificSuffix,
              FullName (preserved), IsArchived, LegacyPrintMark?, LegacyKeyHash
LegacySourceRow  provenance: snapshot hash, table, row ordinal, raw bytes hash, encoding decision
ImportBatch   id, tool version, timestamp, source hashes, reconciliation status
AuditEvent    actor, action, entity, before/after, timestamp, correlation id
PrintSelection ItemType, ItemId, SelectedAt  (separate from LegacyPrintMark)
```

Every imported value is **immutable by default**; edits write an audit row with before/after.

## 6. Still BLOCKED — do not finalise the schema until these are answered

| Question | Why it blocks |
|---|---|
| Actual column nullability | `char(35)` may be NULL or blank-padded; changes validation rules |
| Defaults | the applicaton defaults `mr`/`last_word`, but the DB may too |
| Primary keys / unique constraints | decides whether duplicates are legal in the source |
| Foreign keys and referential actions | decides the family-delete semantics (Correction D) |
| Indexes | affects search and sort fidelity |
| Triggers / views / procedures | a `REFACTION`-like artifact may exist in the DB even though it is absent from the source |
| True code page & collation | sort order and Arabic comparison behaviour |
| `sn` uniqueness in *real data* | duplicates and NULLs change the serial design |
| Row counts | needed for reconciliation totals |

## 7. What can proceed without the engine

- Domain naming and Arabic terminology (Category / Family / Name).
- The identity/surrogate-key decision (safety-driven, not schema-driven).
- The `full_name` display-vs-stored rule.
- The selection model separation from `mark`.
- The audit and provenance model.
- Serial-number safety design (see `PHASE-2A-SERIAL-NUMBER-SAFETY-DESIGN.md`).

## 8. Validation queries to run in the VM (prepared, not yet executed)

These settle the open semantic questions on **real data** without changing anything. They are read-only `SELECT`s. Object/column names must be confirmed against `SYS.SYSTABLE` first.

### 8.1 Does stored `full_name` equal the concatenation of its parts?
This is the check Correction/§3 requires and it can only be answered from rows.

```sql
SELECT COUNT(*) AS mismatches
FROM name
WHERE full_name <>
      TRIM(name_1) || ' ' || TRIM(name_2) || ' ' || TRIM(name_3) || ' '
      || TRIM(name_4) || ' ' || TRIM(name_5);
```

Notes:
- SQL Anywhere 5.5 may require `+` rather than `||` for concatenation; capture the engine's `-?`/documented operator before running.
- Because the legacy writes five components with a space between each and no final trim, a row with only two parts stored still has three trailing separators, so `full_name` may end in spaces. A byte-exact comparison is required; do **not** trim `full_name` before comparing, or genuine mismatches will be masked.
- Run a **second** variant with `TRIM(full_name)` as well, and report both counts. The difference tells you whether discrepancies are padding-only or substantive.
- Emit **counts and up to a few row identifiers only** — never names — into the evidence log.

### 8.2 Are `(ctg, s_ctg, full_name)` combinations unique?
The legacy update key. If duplicates exist, the legacy app's UPDATE could have modified more rows than intended.

```sql
SELECT ctg, s_ctg, full_name, COUNT(*) AS n
FROM name
GROUP BY ctg, s_ctg, full_name
HAVING COUNT(*) > 1;
```
Report the **number of groups** and the maximum `n`, not the values.

### 8.3 Serial-number health per category
```sql
SELECT ctg,
       COUNT(*)              AS families,
       COUNT(sn)             AS non_null,
       COUNT(*) - COUNT(sn)  AS null_serials,
       MIN(sn)               AS min_sn,
       MAX(sn)               AS max_sn,
       COUNT(DISTINCT sn)    AS distinct_sn
FROM subcatg
GROUP BY ctg;
```
`distinct_sn < non_null` proves duplicate serials. `max_sn <> families` indicates gaps or out-of-range numbering.

### 8.4 Orphaned children
```sql
SELECT COUNT(*) FROM name n
WHERE NOT EXISTS (SELECT 1 FROM subcatg s
                  WHERE s.ctg = n.ctg AND s.s_ctg = n.s_ctg);
```

### 8.5 Empty vs NULL vs spaces
```sql
SELECT SUM(CASE WHEN intro_by IS NULL THEN 1 ELSE 0 END)      AS null_cnt,
       SUM(CASE WHEN intro_by = '' THEN 1 ELSE 0 END)         AS empty_cnt,
       SUM(CASE WHEN intro_by <> '' AND TRIM(intro_by) = '' THEN 1 ELSE 0 END) AS spaces_only
FROM subcatg;
```
Repeat per text column. This distinction is explicitly required by the Phase 2A brief and cannot be inferred from bytes.
