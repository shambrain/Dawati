# Local legacy source folders — inspection plan

The user reports that the existing local Dawati workspace contains:

| Directory | What is known | What must be established |
|---|---|---|
| `marriage-apr24/` | User-provided folder name | Full inventory; exact DB/PBL/PBD/EXE versions; record counts; schema; report layouts; encoding; hash-level relationship to other snapshots |
| `marriage-oct23/` | User-provided folder name | Same full inventory, performed independently; identify changes versus April snapshot without merging |
| `PB6-SQLANY/` | User-provided folder name | Exact PowerBuilder and SQL Anywhere versions, tools, runtime DLLs, documentation, licenses, command-line utilities and compatibility |

These contents have not been directly inspected in this chat because the Windows path is on the user's workstation and is not mounted into this environment. Treat directory names as user-provided facts only. The OpenCode agent running inside the local workspace must inspect the actual contents.

## Required inventory output

Create `docs/forensics/local-source-inventory.csv` with: `snapshot_id`, `root_folder`, `relative_path`, `file_name`, `extension`, `size_bytes`, `sha256`, `modified_utc`, `archive_parent`, `classification`, `sensitive_risk`, `inspection_status`, `notes`. Include nested archive members in a separate table; do not extract archives over their source folders.

Create one manifest per root folder and one cross-snapshot duplicate report. Hash identical files once for storage but retain every source path as provenance. Flag same-name/different-hash and same-hash/different-name cases.

## File-type work queues

- PowerBuilder: PBL/PBD/PBR/PBT and source exports; enumerate objects, events, menus, windows, functions, DataWindows, embedded SQL, print properties and application settings.
- SQL Anywhere: DB/DBA/LOG/SQL/CFG and utilities; identify exact version, page size, encoding, collation, schema, triggers, constraints, indexes, row counts and database options on disposable copies.
- Runtime: EXE/DLL/INI/OCX/installer; record version and dependencies without executing on host.
- Documents/reports: PDF/DOC/DOCX/XLS/RTF/INI/CSV/TXT and image/font assets; classify templates and print geometry.
- Nested archives: list and hash members before extracting into isolated per-archive directories.

## Reconciliation rules

1. Do not assume `apr24` is newer/older in content than `oct23` based solely on labels.
2. Never infer canonical DB from file size, timestamp or folder name alone.
3. Never merge, deduplicate or overwrite historical rows as an exploratory step.
4. Keep raw extracted data immutable and separate from normalized target data.
5. Require row counts, key distributions, duplicate analysis, content hashes and owner approval before choosing migration inputs.
