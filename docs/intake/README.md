# Phase 1 — forensic intake documentation

Read in this order.

> **Phase 2A is in progress.** New documents are being added with the `PHASE-2A-` prefix.
> **If a Phase 2A document contradicts a Phase 1 document, Phase 2A governs.**
> Start with `PHASE-2A-EVIDENCE-ADDENDUM.md` — it withdraws one Phase 1 conclusion outright
> ("the 2007 and 2025 databases are separate record populations"), which the logical
> comparison disproved.

| # | Document | What it answers |
|---|---|---|
| 1 | `PHASE-1-COMPLETION.md` | **Start here.** What was achieved, what changed our understanding, what is blocked, what to do next. |
| 2 | `PROJECT-STATE.md` | Is this a Git repo? What tools/versions exist? Are the configured agents usable? |
| 3 | `SOURCE-INVENTORY.md` | Exactly what files exist in the three legacy folders, with hashes. |
| 4 | `CROSS-SNAPSHOT-COMPARISON.md` | Are `marriage-apr24` and `marriage-oct23` different? (No — 135/136 identical.) |
| 5 | `DATABASE-VARIANTS.md` | The four database byte-versions, and why none can be chosen yet. |
| 6 | `POWERBUILDER-RECOVERY.md` | The recovered application source, schema, field meanings and print properties. |
| 7 | `WORKFLOW-MAP.md` | Every legacy workflow, its real behaviour, and the dangerous parts. |
| 8 | `FEATURE-TRACEABILITY.md` | Every legacy feature mapped to a Dawati capability and a parity test. |
| 9 | `PRINT-GEOMETRY-EVIDENCE.md` | 97 label stocks decoded; A4 proven; two legacy data defects. |
| 10 | `SECURITY-REPORT.md` | Credential, privacy, and the `.gitignore` gap. |
| 11 | `TECHNICAL-DECISIONS.md` | Verified versions, licences, and the gates still red. |
| 12 | `OPEN-QUESTIONS.md` | What only the owner or the engine can answer. |
| 13 | `HASH-VERIFICATION.md` | Proof that no original was modified. |

## Phase 2A documents

| Document | What it answers |
|---|---|
| `PHASE-2A-EVIDENCE-ADDENDUM.md` | **Read first.** Corrections to Phase 1, including one withdrawn conclusion. Now includes Correction F (SQL Anywhere 5.5.03 build 1666 confirmed). |
| `PHASE-2A-ENVIRONMENT-REPORT.md` | Host OS, virtualization, toolchain; dev-host vs end-user baselines. |
| `PHASE-2A-FOUR-VARIANT-RECONCILIATION.md` | How the four databases relate — logical, not page-based. |
| `PHASE-2A-LOGICAL-RECORD-COMPARISON.md` | Method + all six pairwise comparisons + limits. |
| `PHASE-2A-DATABASE-SCHEMA-CATALOGUE.md` | What is known of the schema, from both PBL and DB bytes; what is blocked. |
| `PHASE-2A-DOMAIN-MAPPING.md` | Field-by-field Category/Family/Name mapping + validation queries for the VM. |
| `PHASE-2A-SERIAL-NUMBER-SAFETY-DESIGN.md` | Why the legacy renumber is unsafe; the replacement workflow. |
| `PHASE-2A-ARABIC-ACCEPTANCE-RESULTS.md` | Arrow-key dispute resolved; DataGrid passes; backspace re-characterised. |
| `PHASE-2A-LICENSING-REVIEW.md` | Approval matrix; AGPL ban; the two unlicensed packages. |
| `PHASE-2A-DECISIONS-AND-BLOCKERS.md` | What only the owner can decide; what is blocked and why. |
| `PHASE-2A-VM-LAB-SPECIFICATION.md` *(in forensics)* | Executable lab procedure. |
| `PHASE-2A-DATABASE-ENGINE-REPORT.md` *(in forensics)* | Engine identity, utilities, licence position. |
| `PHASE-2A-DOCUMENT-EXPORT-RESULTS.md` *(in forensics)* | PDF/DOCX proof-of-concept results. |
| `PHASE-2A-SECURITY-AND-CREDENTIAL-PLAN.md` *(in forensics)* | Repository integrity and rotation plan. |

## Where the raw evidence lives

**Not in this repository.** Raw manifests, extracted PowerBuilder source, database analysis and working copies are in:

```
C:\Users\shambrain\Documents\Dawati-Forensics\
```

That folder contains real records, real database files and the legacy credential. It must never be committed, uploaded or shared.

## Evidence labels used throughout

- **CONFIRMED** — read directly from source, bytes, hash or official documentation.
- **STRONG INFERENCE** — multiple converging signals; plausible but not proven.
- **UNKNOWN** — the evidence does not settle it.
- **BLOCKED** — cannot be progressed without the SQL Anywhere engine, an isolated VM, or an owner decision.

## Two reading warnings

1. **Arabic in a Windows console may display as mojibake.** All Arabic findings here were verified by codepoint inspection. Do the same before trusting any console output.
2. **A passing build is not fidelity.** Nothing in this phase proves print parity, data fidelity or bilingual readiness. Several gates remain red by design — see `TECHNICAL-DECISIONS.md` §9.
