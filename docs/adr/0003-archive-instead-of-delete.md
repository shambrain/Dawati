# ADR 0003 — Archive instead of delete (no silent data loss)

- Status: **Accepted**
- Date: 2026-12-03

## Context

The recovered schema contains:

```sql
ALTER TABLE "DBA"."name"
  ADD CONSTRAINT "FK_name_subcatg" FOREIGN KEY ("ctg", "s_ctg")
  REFERENCES "DBA"."subcatg" ("ctg", "s_ctg")
  ON DELETE CASCADE;
```

Deleting one `subcatg` row therefore destroys every `name` row that belongs to it, with no
confirmation, no count, and no undo. `AGENTS.md` forbids silent data loss, and
`docs/FEATURE-TRACEABILITY.md` requires a delete-impact preview for subcategories.

## Decision

1. **Deletion is replaced by archiving.** `categories.is_archived` and `families.is_archived`
   (and the same flag on `names`) exist as the only removal mechanism exposed by the UI.
2. **Archiving a family is refused while it still has live names.** The store returns
   `FamilyHasNames` with the count; the user must archive or move the names first. This keeps
   the legacy *refusal* behaviour ("cannot delete a subcategory that has names") that the
   PowerBuilder scripts already implemented before the cascade could fire.
3. **Archiving a category never touches its families.** The impact preview reports
   `families`, `names` and `selected` counts; the operation only flips the category flag.
4. **`ON DELETE RESTRICT` on both foreign keys** in the SQLite schema. A cascade delete cannot
   be reintroduced accidentally; a physical `DELETE` fails loudly.
5. **Every archive is audited** with the entity type and identity, never with record contents.
6. **No implicit purge.** There is no "empty recycle bin" action. Archived rows stay readable
   and restorable. Any future hard purge must be an explicit, counted, previewed, audited
   operation with a backup taken first.

## Evidence

| Test | Asserts |
|---|---|
| `StoreTests.Family_archive_is_refused_while_names_exist_and_never_cascades` | archive with names → refused, name count unchanged |
| `StoreTests.Family_archive_succeeds_once_its_names_are_archived` | archive succeeds after names archived |
| `StoreTests.Category_archive_keeps_every_related_row` | category archive leaves families and names intact |

Migration note: the legacy cascade is described in `docs/MIGRATION-REPORT.md` §6 as a
deliberate deviation, not as a bug fix applied to historical data. Nothing was deleted from
the source.

## Consequences

- The operator must archive names before archiving their family. This is one extra step and
  is intentional: it is the only point where a user sees how many records are affected.
- A category can be archived while still containing live families. It disappears from the
  active pickers but its children remain addressable by id, so nothing becomes orphaned or
  unreachable.
- Restore is a flag flip, so "undo" after a mistaken archive is cheap.
