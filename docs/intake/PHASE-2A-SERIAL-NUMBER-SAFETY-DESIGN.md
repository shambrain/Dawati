# Phase 2A — Serial-number safety design

**Scope:** design only. **No serial repair was performed on any database, and none will be.**
**Source behaviour:** recovered from `w_autosno_change` and `w_missing_no_list` (Phase 1). Reproduced here so the design is anchored to fact, not to the menu label.

---

## 1. What the legacy actually does

### 1.1 "Fill missing serial number" — a full renumber, not a gap fill

Per category, in PowerScript:

```
for each category:
    retrieve families for that category ORDER BY subcatg.ctg, subcatg.sn
    for i = 1 to rowcount:  sn[i] = i          // assigns 1..N to EVERY row
    update(); if failure -> rollback and return
    commit                          // commits per category
```

Properties that matter:

| Property | Consequence |
|---|---|
| Assigns `sn = 1..N` to every row | **All existing numbers are replaced**, not just gaps filled. Any intentional numbering is destroyed. |
| Commits **per category** | Not atomic across the operation. A failure leaves earlier categories renumbered and later ones untouched. |
| Orders by existing `sn` | Deterministic *if* serials are distinct and non-NULL — which is exactly the damaged state the feature exists to fix. |
| NULL `sn` sorts unpredictably | On a database with NULL serials, the resulting numbering is engine-dependent and unreproducible. |
| No audit, no record of old values | The previous numbers are unrecoverable once committed. |

### 1.2 Missing-number report — two defects

The report walks `chkno` from 1 and, while a row's serial exceeds `chkno`, emits `chkno` as missing.

1. **Trailing gaps are never reported.** The loop ends after the last row, so a category whose highest serial is 7 with 20 families produces no report at all.
2. **Duplicates and NULLs cause an unbounded loop.** If a row's serial is *lower* than `chkno` (a duplicate), the inner `do while true` never exits and rows are inserted indefinitely. A NULL serial behaves identically because `sn = chkno` evaluates to NULL, not true.

Both are **CONFIRMED from the code path**, not inferred from output.

## 2. Why Dawati must not imitate this

- The label lies about the effect ("fill missing"), which is precisely how an operator loses confidence in a system.
- It is irreversible: no audit, no old values, no undo.
- It is non-atomic, so failure leaves a half-renumbered database.
- It renumbers at all — when the business may have deliberately left gaps (a deleted invitation, a reserved block, a family withdrawn).

**Requirement: serial maintenance becomes an explicit, previewed, audited, reversible maintenance action — never an automatic side effect of anything else.**

## 3. Diagnosis model

For each category, classify every family into exactly one state. The diagnosis itself is read-only and safe to run any time.

| State | Detection | Severity |
|---|---|---|
| `Null` | `sn IS NULL` | High — breaks ordering and the legacy report |
| `Duplicate` | same `sn` appears more than once in the category | High — ambiguous identity |
| `NonPositive` | `sn <= 0` | Medium — outside natural range |
| `LeadingGap` | smallest `sn > 1` | Low |
| `InteriorGap` | `sn[i+1] - sn[i] > 1` | Low |
| `TrailingGap` | `max(sn) < count(*)` — **only where a range is known** | Low, **conditionally** |
| `OutOfOrder` | `sn[i+1] < sn[i]` for a non-null pair | Medium |
| `Ok` | none of the above | — |

### The trailing-gap caveat, stated honestly
A trailing gap is only meaningful if the expected range is `1..count`. For a category where serials legitimately start at 100, or where numbers were allocated in blocks, "trailing gap" is a false alarm. **Therefore trailing-gap detection must be opt-in per category, with the expected range shown and editable, never assumed.**

### The duplicate caveat
Two identical serials may be **two genuine families** that were given the same number by mistake, or the visible symptom of an earlier renumber that collided. The tool must **never** guess which row is "correct". It presents both and asks.

## 4. Proposed workflow

### Step 1 — Diagnose (read-only)
- Run the classification above across the selected scope (whole database, one category, or a selection).
- Output: counts per state, per category.
- Persist the diagnosis as a report artifact; change nothing.

### Step 2 — Plan, with explicit intent
The operator chooses one of **three distinct intentions**, and the tool states plainly what each will do:

| Intention | Effect | Default |
|---|---|---|
| **Fill only empty slots** | Assign numbers to `NULL`/missing positions only; **never** change an existing non-null serial | ✅ recommended |
| **Renumber in a range** | Renumber families whose serial falls inside an operator-specified range, preserving their relative order | opt-in |
| **Renumber whole category (legacy equivalent)** | Reproduce the legacy 1..N per category — offered **only** with a warning that it replaces every number in that category | explicit, discouraged |

> "Fill only empty slots" is the closest thing to what the old menu *claimed*. It is the safe default precisely because it preserves every existing number.

### Step 3 — Preview the exact change set
Before anything is written, show a table:

| Category | Family | Old serial | New serial | Reason |
|---|---|---|---|---|

Plus a summary: rows changed / unchanged / skipped-and-why, and per category. Include:
- total families affected,
- how many names are attached to them (**for information only — names are never modified by this operation**),
- whether any duplicate or NULL remains after the plan (i.e. the plan does not fully resolve the data),
- an explicit statement of what will *not* change: names, `full_name`, `mr`, `last_word`, `intro_by`, `recom_by`, `intro_dt`, `mark`.

### Step 4 — Explicit confirmation
- The confirm control states the count: "Renumber 42 families in 3 categories".
- Requires a deliberate action; not a default-focused button.
- The legacy "Are you sure" `MessageBox` is not sufficient — the operator must see the mapping first.

### Step 5 — Apply atomically
- **One transaction for the entire approved change set**, not per category.
- Any failure → full rollback, nothing written.
- On success → commit, then write the audit record.

### Step 6 — Audit and undo
Persist, in the same transaction:

```
SerialRepairRun   Id, StartedUtc, CompletedUtc, Actor, Scope, Intention,
                  RulesVersion, DiagnosisJson, PlanHash, RowsChanged
SerialRepairItem  RunId, FamilyId, OldSerial, NewSerial, Reason
```

- **Old and new value for every row**, so the change is reversible exactly.
- Undo applies the inverse mapping in one transaction, and is itself audited.
- The `PlanHash` lets the system refuse to apply a plan that no longer matches the data (someone else changed a serial in between).

### Step 7 — Post-check
Re-run the diagnosis and show the before/after counts. If duplicates or NULLs remain, say so explicitly rather than implying success.

## 5. Hard rules

1. **Never** run serial repair automatically, on import, on open, or as a side effect.
2. **Never** modify names, honorifics, `full_name`, dates, `intro_by`, `recom_by` or `mark` during serial repair. Serial repair touches `sn` only.
3. **Never** renumber across category boundaries.
4. **Never** resolve a duplicate by picking a winner silently.
5. **Never** claim success while NULLs or duplicates remain — report the residual state.
6. **Never** import with renumbering. Import preserves the gaps exactly as they are.
7. The legacy 1..N behaviour may be offered only as an explicitly-labelled, discouraged, fully-previewed option — and never as the default.

## 6. What this design needs from the database (BLOCKED)

| Need | Why |
|---|---|
| Is `sn` nullable in the schema? | determines whether NULL is legal or a corruption |
| Is `(ctg, sn)` unique? | tells us whether duplicates are already impossible |
| Are there triggers on `subcatg`? | a trigger could react to `sn` changes |
| Real distribution of `sn` | tells us whether gaps are common, and whether ranges start at 1 |
| Row counts per category | needed to compute trailing gaps |

Until then, the design is complete but **unvalidated against real data**.

## 7. Test plan (for when implementation begins)

- Empty category, single family, no gaps → no changes proposed.
- Leading gap only, fill-only intention → only the leading positions change.
- Interior gaps, fill-only → only empty positions change; existing numbers untouched.
- Two families with the same serial → duplicate detected, **no** automatic resolution.
- NULL serial → detected; fill-only assigns the lowest free position; order is deterministic.
- Trailing gap with expected range supplied → reported; without range → not reported.
- Cancel at preview → zero writes.
- Injected failure mid-apply → zero writes (all-or-nothing).
- Undo after a successful run → exact previous values restored.
- Plan applied against data changed since the preview → refused via `PlanHash`.
- Names/honorifics/dates byte-identical before and after (hash comparison).
