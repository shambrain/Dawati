# ADR 0004 — Serial "fill missing numbers" is a previewable, audited, reversible renumber

- Status: **Accepted**
- Date: 2026-12-03

## Context

The legacy workflow has a menu action that "fills missing serial numbers" in a subcategory
(`docs/intake/WORKFLOW-MAP.md`). Read literally it sounds like gap filling (only the missing
numbers are reassigned). The recovered code and the data say otherwise:

- serials in the live snapshot are `1..725` and `1..72` with **no gaps and no duplicates**, so
  the historical dataset is already dense;
- the operation rewrites `subcatg.sn` for the whole ordering, i.e. it is a full `1..N`
  renumber, not a gap patch;
- the legacy UI gave no preview and no undo.

A silent renumber of historical serials is unrecoverable: serial numbers appear on printed
invitations and labels and are the business's only stable reference for a family.

## Decision

1. **Plan first.** `SerialService.PreviewRenumberAsync` computes a `RenumberPlan`:
   for every live family in scope, its current serial, its new serial, and the ordering key
   used (current serial, then creation time, then id) so the plan is deterministic.
2. **Nothing is written by the preview.** The plan is shown as a before/after table.
3. **Apply is one transaction.** Families whose serial does not change are skipped; the others
   are updated inside a single SQLite transaction with a `renumber_batches` header and one
   `renumber_changes` row per changed family.
4. **Audit.** The batch records scope, count, timestamp and the operation; it never stores
   invitee names.
5. **Undo is a real restore.** `UndoRenumberAsync` writes the recorded `old_serial` values back
   in one transaction. It is **refused** if any record in the batch was modified after the
   batch (`UndoConflict`), because then the undo would destroy newer work.
6. **Serials are never renumbered automatically** on import, on archive, or on delete. The
   importer stores the source `sn` verbatim, including gaps and duplicates.

## Evidence

| Test | Asserts |
|---|---|
| `DomainTests.Renumber_plan_assigns_one_to_n_in_current_serial_order` | deterministic 1..N ordering, stable for ties |
| `DomainTests.Numbering_diagnostics_reports_interior_gaps` | gaps are reported, not repaired |
| `DomainTests.Numbering_diagnostics_surfaces_duplicates_and_a_trailing_gap_instead_of_hanging` | duplicate serials reported; no infinite loop |
| `DomainTests.Numbering_diagnostics_surfaces_non_positive_and_non_integral_values` | `sn` anomalies surfaced |
| `StoreTests.Renumber_preview_apply_and_undo_restore_the_exact_previous_serials` | preview writes nothing; apply + undo round-trip exactly |
| `StoreTests.Undo_is_refused_when_the_data_changed_after_the_renumber` | stale undo is rejected |

## Consequences

- Renumbering is a two-step, explicit action. This is slower than the legacy menu item and is
  the intended trade: the user sees every changed row before committing.
- A successful renumber is undoable for as long as the affected rows are untouched; after that
  the safety net is the database backup, not the undo batch.
- Because the operation is scoped to a category, renumbering one category cannot change the
  serial space of another.
