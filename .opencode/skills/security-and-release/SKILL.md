---
name: security-and-release
description: Protect historical records, secrets, local privacy, backups, dependencies and repository releases.
---

# Security and release workflow

1. Treat the legacy embedded database password as compromised. Never emit its value. Remove all hard-coded credentials from the new code and rotate the old credential if the old DB remains in service.
2. Search source/config/logs/Git history/artifacts for secrets without displaying the secret itself.
3. Keep real names, records, DB exports, archives and legacy binaries outside Git and external MCPs.
4. Default to private repository and local-first operation. Any cloud sync or external service requires explicit architecture/privacy review.
5. Use OS-protected secrets if credentials are required. Use least privilege, transactions, privacy-filtered logs and audit trail.
6. Backups must be versioned, checksummed, stored independently and restore-tested. Never delete the last known-good backup before a new backup is validated.
7. Review third-party dependency versions, licenses, transitive vulnerabilities and update cadence. Keep an SBOM and pinned package manifest.
8. Validate installer contents and ensure no legacy DB, EXE, PBL/PBD, DLL or secrets are included.
9. Confirm release build, signature where practical, changelog, recovery guide, migration status and rollback path.
10. Do not publish the remote repository until the staged file list has been reviewed and privacy checks pass.
