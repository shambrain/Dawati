# Dawati implementation roadmap

The roadmap is ordered to reduce irreversible risk. Do not skip ahead from a promising UI mockup to an unverified production import.

## Phase 0 — repository and safety setup

**Deliverables:** private repo, `Dawati.sln`, layered project skeleton, CI build, dependency pinning, `.gitignore`, protected forensic workspace, archive hash verification and project evidence ledger.

**Exit gate:** no legacy DB/customer data/credentials/binaries in Git; all original hashes match; all work is on copies.

## Phase 1 — complete legacy recovery

**Deliverables:** full PB6 source export from each relevant PBL/PBD, object/source diff, screen inventory, DataWindow SQL catalog, transaction/error map, SQL Anywhere catalog export, DB snapshot comparison and operator workflow map.

**Exit gate:** every legacy workflow and print variant is accounted for; all unknown field semantics are listed; canonical source snapshot chosen by the owner; source records remain untouched.

## Phase 2 — technical proof-of-concept gates

**Deliverables:**

- Arabic/English Avalonia proof with mixed text input, caret/selection/copy/paste/IME, digits, punctuation and DataGrid.
- One representative A4 PDF and one editable DOCX with Arabic/English fixture names.
- SQLite backup/restore demo and migration staging prototype.
- Cross-platform packaging smoke tests on the intended OS targets.

**Exit gate:** RTL and document renderers pass fixtures on each target platform. If not, change the frontend or document engine now rather than after all screens are built.

## Phase 3 — migration and domain foundation

**Deliverables:** normalized domain model, raw staging tables, reversible mapping, idempotent importer, row-level reconciliation, audit events, serial-number rule tests and repository abstractions.

**Exit gate:** source/target table counts and raw row hashes reconcile; duplicates and Arabic text are preserved; exceptions have explicit owner-approved handling.

## Phase 4 — MVP workflows

Build the simplest complete business path:

1. First-run language choice and persistent language switch.
2. Category/subcategory management.
3. Name editor preserving all legacy fields.
4. Search and guided category → subcategory → name selection.
5. Selection summary and explicit serial-number gap report.
6. Safe serial-number repair preview and confirmation.
7. One verified main-list and one label/envelope template.
8. Backup and restore.

**Exit gate:** operator can complete a real workflow in Arabic without developer assistance, and the same workflow passes in English.

## Phase 5 — output parity and remaining reports

Implement all still-used print variants, A4 geometry, indexes, main list, all label variants, envelopes and alternate print flow. Add template editor only after fixed presets match existing output. Add PDF and DOCX output, preview and physical calibration.

**Exit gate:** user signs off every used report; PDF/DOCX content and page measurements pass golden tests.

## Phase 6 — hardening and release

Add accessibility review, load/performance tests, backup automation, restore drills, security review, application signing, installer/portable packaging, versioned release notes and rollback plan. Confirm platform support and printer behavior per OS.

**Exit gate:** Definition of Done in `AGENTS.md` fully satisfied.

## Enhancements after parity

After the old workflow is safe and familiar, consider optional recent activity, saved searches, templates, batch edit with preview, import/export packages, duplicate suggestions (never automatic merge), audit/history viewer, role-based access if needed, and central multi-user mode if required. Avoid adding features that create confusion for the everyday operator.
