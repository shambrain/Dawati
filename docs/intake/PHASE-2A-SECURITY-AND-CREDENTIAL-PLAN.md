# Phase 2A — Security and credential plan (summary)

**Full plan:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\security-reviewer-phase2a\PHASE-2A-SECURITY-AND-CREDENTIAL-PLAN.md`
**Evidence:** `…\repository-integrity-evidence.md`, `credential-presence-scan.json`, `not-ignored-files.txt`
**No secret value appears in this document.** Nothing was rotated, moved, committed or pushed.

---

## 1. The four things that were being conflated — now separated

| Question | Answer | Confidence |
|---|---|---|
| Does a GitHub repository exist? | **UNKNOWN** — `gh` is not installed and no GitHub MCP tool is connected | BLOCKED |
| Is there a local Git working tree? | **ABSENT** — no `.git` directory, no `.git` file, ancestor walk to `C:\` clean | CONFIRMED |
| Is there a remote configuration? | **ABSENT** — no `config`, no `packed-refs`, no `HEAD`, no `FETCH_HEAD`, no `shallow` | CONFIRMED |
| What is the origin URL? | **UNKNOWN** — no local record exists | BLOCKED |
| Is this a clone, archive or copied folder? | **Copied folder / local archive extraction** | STRONG INFERENCE |

**Why not a clone:** a `git checkout` sets modification time ≈ creation time for every file. Here **412 of 480 files carry preserved 1990–2014 modification times against a single creation day (2026-11-30)**, and three evidence bundles appeared within **27 seconds** of each other. A GitHub "Download ZIP" is also excluded, because it stamps one uniform timestamp on everything.

## 2. Credential exposure — measured, not asserted

Detection was rebuilt twice before it was trustworthy. Shape-matching flagged innocent redacted lines; substring-matching produced 35 false positives from prose. **The sound test is assignment-position AND exact-value equality.**

| Artifact class | Contains the credential? |
|---|---|
| `MARRIAGE.PBL` — all 4 copies | **YES** |
| `marriage.pbd` — all 4 copies | **YES** |
| `pbgenreg.pbd` — all 4 copies | no |
| Raw PB exports (`marriage.sra`, `marriage.apl` × 3 variants) | **YES** — 6 files |
| Decoded text exports (308) | **no** — genuinely redacted |
| Reports / CSV / JSON artifacts (248) | **no** |
| Repository documents (63) | **no** |
| ZIP members (8 of them) | **YES** — the archives still carry the originals |
| The four `.DB` files | **UNANSWERABLE** — the token is below byte-scan discrimination, and SQL Anywhere stores the password scrambled anyway |

**Conclusion: the credential is confined to binaries, archives and the six byte-exact raw exports that must keep it as hash evidence.** Those six are quarantined, read-only, and outside any repository.

## 3. The finding that changes the rotation plan

The connect string is compiled into the application, and the connection parameters are **identical across all three library generations** — so the credential was **never rotated** since 1997.

**Therefore: rotating the database password is functionally identical to retiring the legacy application.** A PowerBuilder 6 rebuild is the only way to rotate and stay operational, and we have no PowerBuilder 6 IDE.

Two separate decisions were being conflated:
- **R1 — rotate the secret.** Security hygiene.
- **R2 — retire the client.** An operational/business decision.

### Recommended staged plan (written, not executed)

| Stage | Action |
|---|---|
| R0 | **Freeze** the legacy application; confirm with the owner whether it is still needed |
| R1 | **Seal** the forensic copies with the old secret — they remain offline and read-only, never used to authenticate anything |
| R2 | **Verified export** of all data through the isolated lab, with reconciliation — this must happen **before** any rotation |
| R3 | **Rotate** according to the situation: (a) legacy fully retired → rotate freely; (b) legacy still needed → do not rotate yet; (c) archive-only → keep sealed, never deploy |
| R4 | Dawati **never inherits** the account — it uses its own local, least-privilege store |
| R5 | Verification gates: no credential in the new codebase, no credential in any artifact, restore proves the export is complete |

> **Never rotate before a verified export exists.** Rotation is the step that removes access; if the export is incomplete, the data is gone.

Also confirmed: the connection is **file-based** (`dbeng50` only — there is no `dbsrv50`, no service, no listener). The exposure is a local-file risk, not a network-authentication risk. But the account is `DBA` (full privilege).

## 4. Three findings that need your attention

1. **`C:\sqlany50` is a working SQL Anywhere 5.5.03 engine on this host**, installed minutes before this session. The databases are therefore **openable in place**. The only protection is the `ReadOnly` attribute. See decision D1.
2. **Windows Credential Manager holds live GitHub credentials for `shambrain`.** A `git push` would succeed without a prompt. The only thing preventing accidental publication today is the absence of `.git`.
3. **A cleartext DBA password exists in `HKCU\Software\ODBC\ODBC.INI\SQL Anywhere 5.0 Sample`** — this is the **vendor sample DSN**, not established to be the application's credential. It is still a plaintext password in the registry. Independently, `SETUP.INF` ships the sample DSN with a known default, which is a vendor default, not a secret of the business.

## 5. Ignore-gap — re-measured

`git check-ignore --no-index` in a throwaway repository over 480 paths: **231 uncovered**, of which **164 files / 14,822,949 bytes** are the dangerous class. This is an **exact match** with Phase 1, which independently confirms the proposed additions are sufficient.

Not covered today and relevant to the future: `.dba`, `.log`, `.ocx`, `.pbr`, `.pbt`, and **every `.sr*` PowerBuilder export** — that last one matters most, because exported PowerScript contains the credential verbatim.

## 6. Safe remediation order (not executed)

1. Move `marriage-apr24/`, `marriage-oct23/`, `PB6-SQLANY/` **out** of the project folder (verify 413/413 hashes afterwards).
2. Consider initialising the repository at a **fresh path** so a mistyped `add -A` cannot reach the evidence.
3. Apply the proposed `.gitignore` additions (with the `forensics/` → `/forensics/` anchoring fix; the `docs/forensics/` collision was already avoided by renaming to `docs/intake/`).
4. **Only then** `git init`.
5. Run the pre-commit gates **against the index**, not the working tree: path deny-list · secret scan · binary census · file-size census.
6. Make the first commit **text-only**.

## 7. Status

| Control | Result |
|---|---|
| Credential reproduced anywhere | **No** |
| Original files modified | **No** — 413/413 unchanged |
| Repository created / pushed / visibility changed | **No** |
| Evidence moved or deleted | **No** |
| `.gitignore` edited | **No** |
| Rotation performed | **No** |
