# ADR 0002 — SQLite local store with an append-only legacy staging area

- Status: **Accepted**
- Date: 2026-12-03

## Context

The legacy data lives in a SQL Anywhere 5 database (`MARRIAGE.DB`, engine 5.5.03) with:

- `catg(ctg)`, `subcatg(sn, ctg, s_ctg, intro_by, recom_by, intro_dt, mark)`,
  `name(ctg, s_ctg, full_name, name_1..name_5, mr, last_word, mark)`;
- a composite primary key on `name (ctg, s_ctg, full_name)` and an `on delete cascade`
  foreign key from `name` to `subcatg`;
- values with meaningful trailing spaces in `full_name` and `intro_by`/`recom_by`;
- no verified event/year column.

DawatiHub must preserve every legacy row exactly, allow a later move to a shared database,
and never put a SQLite file on a network share for concurrent writers.

## Decision

1. **SQLite** (`Microsoft.Data.Sqlite` 10.0.15) as the single-user store, opened with
   `foreign_keys=ON`, explicit transactions and WAL disabled for portable backup semantics.
2. **Surrogate keys + legacy identity.** Every entity has a GUID `id`; the original identity is
   kept in `legacy_key`:
   - category: `ctg`
   - family: `ctg|s_ctg`
   - name: `ctg|s_ctg|full_name`
   A generated key is never presented as the original key.
3. **Raw staging first.** `legacy_rows` stores the verbatim source row as JSON, its table, its
   row ordinal, a per-row SHA-256 and the batch id, before any promotion. Duplicates, spacing
   and unknown columns survive even when the modern model would reject a row.
4. **Search key derived, display value preserved.** `search_key` is a normalised copy used only
   for matching; `full_name`, `name_1..name_5`, `mr` and `last_word` keep their exact characters.
5. **Repository boundary.** Application services talk to `IDataStore`. Replacing SQLite with a
   PostgreSQL-backed API later means implementing that interface, not rewriting the UI.
6. **No cascade deletes.** The legacy cascade is replaced by archiving with an impact preview;
   a family with live names cannot be archived.

## Consequences

- Backup is a checksummed file copy plus `VACUUM INTO`-style snapshot, verified with
  `PRAGMA integrity_check` and `PRAGMA foreign_key_check`, and a restore is demonstrated by test.
- Concurrent multi-user access is explicitly out of scope until an owner decision; the
  interface leaves room for a server store.
- A duplicate `full_name` inside one family is rejected by the modern model exactly as the
  legacy primary key did, while duplicates in different families are allowed.
