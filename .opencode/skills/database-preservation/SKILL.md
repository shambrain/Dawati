---
name: database-preservation
description: Protect and inspect the legacy SQL Anywhere database snapshots while preserving the original data and provenance.
---

# Database preservation workflow

1. Treat the source archive and every DB file as immutable evidence.
2. Work on at least one separately hashed disposable copy per unique DB SHA-256. Keep the three distinct snapshots separate.
3. Identify the actual engine/database version before selecting a utility. The archive includes SQL Anywhere 5.0 tooling, but this alone does not prove the internal DB version.
4. Use a matching old engine only in a disposable isolated VM. Snapshot the VM before installation/attachment. If an attach changes metadata, record this against a second copy.
5. Query and export schema/catalog information: tables, columns, exact types, nullability, keys, constraints, indexes, triggers, procedures, views, DB options, collation, encoding and page size.
6. Run integrity validation on a copy. Never auto-repair, compact, upgrade or replace the only copy.
7. Use version-matched unload/export tools. Verify utility versions, not only executable names. Do not assume modern SQL Anywhere 17 tools can directly attach a version 5 DB.
8. Preserve raw values, fixed-width padding, duplicates, order and encoding evidence. Do not normalize imported Arabic or infer semantics.
9. Record row counts, serial/date ranges, nulls, duplicate groups, orphans and source-to-output hashes.
10. Treat the embedded legacy DBA credential as compromised; never print it or reuse it.

## Veto conditions

Stop if an agent proposes to run a destructive operation on an original, merge snapshots, deduplicate automatically, fill serial gaps on import, or upgrade with `dbupgrad` without a proven compatibility plan.
