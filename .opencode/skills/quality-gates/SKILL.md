---
name: quality-gates
description: Define evidence-based tests and release criteria for legacy parity, data integrity, Arabic UX, printing and cross-platform deployment.
---

# Quality gate workflow

1. Begin with a written risk and acceptance checklist; use `docs/VALIDATION-PLAN.md`.
2. Build independent synthetic fixtures for legacy edge cases and mixed-script names.
3. Unit-test domain rules and mapping; integration-test DB transactions, migration, backup/restore and constraints.
4. UI-test the core workflow in Arabic and English, including keyboard-only operation and focus/screen-reader labels.
5. Test text input, copy/paste and data grid content on every advertised OS.
6. Golden-test each report in both PDF and DOCX. Verify physical page geometry, rendered glyphs, extracted text and editable document structure.
7. Use a restore test, not just a successful backup command.
8. Run packaging and upgrade/rollback smoke tests for each supported target.
9. Report test commands, versions, results, artifacts and failures. Mark unrun work “not tested”.
10. Reject “complete” claims that rely on build success, mockups or one screenshot alone.
