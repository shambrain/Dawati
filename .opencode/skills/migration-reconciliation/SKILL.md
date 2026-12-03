---
name: migration-reconciliation
description: Design and validate a deterministic, idempotent migration from legacy SQL Anywhere records to Dawati's modern data model.
---

# Migration reconciliation workflow

1. Require a database-guardian-approved schema/export and an owner-confirmed choice of source snapshot.
2. Create a raw staging representation that preserves every source field and its type/value before any domain mapping.
3. Add import batch, source archive hash, source DB hash, source table, row ordinal/legacy key, raw row hash, encoding decision and importer version.
4. Preserve duplicate rows and source order. Use a new Dawati ID only as a new identifier; do not claim it existed in the old DB.
5. Build explicit mappings with documented transformations. Any trimming, date parsing, code-page conversion or search normalization must be reversible or retain the untransformed value.
6. Never infer annual event membership, `last_word`, `full_name` authority, identity semantics or a missing serial value.
7. Import into staging in transactions. A failed batch rolls back; rerunning a batch is idempotent.
8. Compare source and target by table and row: counts, duplicates, null/blank values, field lengths, serial/date ranges, joins and row hashes.
9. Keep a rejection report; do not silently skip malformed records or auto-correct them.
10. Require owner sign-off before promoting staging into the live Dawati database.

## Required outputs

- Schema mapping document.
- Reconciliation report by snapshot and table.
- Explicit exception list with proposed handling.
- Importer tests for duplicate preservation, Arabic text, whitespace, nulls, dates and rollback.
