---
name: legacy-forensics
description: Safely inspect and document the historical Dawati source archive, its variants and PowerBuilder application structure without modifying original evidence.
---

# Legacy forensics workflow

1. Read `AGENTS.md` and the legacy analysis documents.
2. Establish the repository state and protected external forensic workspace.
3. Verify the archive and every working-copy hash against `docs/ARCHIVE-MANIFEST.csv`.
4. Separate root, backup and nested ZIP variants. Never collapse files based on matching names alone.
5. Inventory PE architecture, PB library version, runtime DLLs, ODBC profiles, label/font settings, installer media and batch scripts.
6. Export PowerBuilder object names and source from disposable copies with a PB6-compatible, read-only extractor. Compare object inventory and hashes. Cross-check critical code with PB6 Library Painter if necessary.
7. Map every application event, window/menu, DataWindow SQL, embedded SQL, transaction, error handler, selection behavior and report.
8. Keep raw exports immutable and perform decoding/normalization only on a separate analysis copy.
9. Label every finding Confirmed, Strong inference or Unknown; attach the exact path/object/event/SQL evidence.
10. Never run old app binaries, install old runtime packages or mutate any original file on the everyday host.

## Completion artifact

Create a source inventory, build-variant diff, workflow map, DataWindow/report map, security findings and open-questions list. Do not report full source recovery until all expected objects have been exported and reviewed.
