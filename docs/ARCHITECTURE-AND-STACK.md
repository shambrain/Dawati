# Dawati architecture and stack decision

**Decision status:** recommended starting point; validate in a short proof of concept before creating the full application.

## 1. Product constraints

- Windows desktop is the immediate migration target because the source is a 32-bit Windows client and the operator needs a practical replacement.
- Cross-platform means the new codebase should be architected and tested for Windows, macOS and Linux desktop. Do not promise identical printer-driver behavior across platforms until tested.
- The live runtime must not depend on PowerBuilder 6, SQL Anywhere 5, old 32-bit ODBC drivers or any legacy runtime DLL.
- Personal names and historical business data should remain local by default. No mandatory cloud account or online service should be required for ordinary use.
- The app needs good Arabic/English UX and mixed-script text entry, plus both editable DOCX and PDF print output.

## 2. Recommended technology baseline

| Layer | Recommendation | Why / constraints |
|---|---|---|
| Language/runtime | C# / .NET 10 LTS | Supported LTS baseline as of 2026-11-30; Microsoft lists .NET 10 support to 2028-11-14. Prefer LTS over the newly released .NET 11 STS for a business desktop app. |
| Desktop UI | Avalonia UI 12.x | Cross-platform .NET desktop UI. Official docs describe localization and `FlowDirection.RightToLeft`; nevertheless, Arabic shaping and mixed BiDi require a gate test (see below). |
| Persistence | SQLite for one local operator / one active local writer | Simple local database, transactional, easy portable backup. Do not share one SQLite DB file over a network share for concurrent writes. |
| Data access | EF Core 10 + migrations, plus explicit SQL where justified | Keep schema versions, transactions and migrations in source control. Verify provider compatibility and pin exact versions. |
| Multi-user option | ASP.NET Core API + PostgreSQL central service, only if required | Use when multiple concurrent workstations must edit the same collection. Keep the same domain/application layer; replace the storage adapter. |
| Documents | Canonical document layout model + separate PDF and DOCX exporters | Avoid maintaining separate business layout logic. PDF uses a renderer that passes RTL tests; DOCX is generated as editable WordprocessingML, not a screenshot. |
| DOCX | Open XML SDK / WordprocessingML | Create tables, page setup, headers/footers and appropriate paragraph/run BiDi properties. Validate in Microsoft Word and LibreOffice if those products are target readers. |
| PDF | Evaluate Chromium/HTML+CSS print-to-PDF or another engine by golden tests | Do not assume a PDF library handles Arabic mixed runs correctly. The chosen engine must pass the exact Arabic/Latin/digits/punctuation fixtures. |
| Fonts | Properly licensed modern Arabic and Latin fonts | Evaluate Noto Sans Arabic / Noto Naskh Arabic or another OFL-licensed family; verify embedding rights and glyph coverage. |
| Testing | xUnit + integration/UI automation + document golden tests | Test data and rendered outputs, not just compile success. |
| IDE/build | Visual Studio-compatible `Dawati.sln` at repo root; SDK-style projects | Keep solution structure clear and usable from Visual Studio and `dotnet` CLI. |

References:

- .NET support policy: https://learn.microsoft.com/en-us/dotnet/core/releases-and-support
- .NET lifecycle table: https://learn.microsoft.com/en-us/lifecycle/products/microsoft-net-and-net-core
- Avalonia localization/RTL: https://docs.avaloniaui.net/docs/app-development/localizing
- Open XML / WordprocessingML reference: https://ooxml.org/wordml/

## 3. Mandatory early UI/RTL proof of concept

Avalonia documents RTL layout through `FlowDirection`, but community issue reports show that individual text controls and mixed-script rendering can still fail. An AvaloniaEdit report describes RTL text inversion; a more recent Avalonia text-rendering report described punctuation, letter and diacritic problems. A recent unrelated grid issue also demonstrates how mixed Arabic, Latin strings and digits can be reversed when text layout does not implement the Unicode Bidirectional Algorithm. Do not infer that setting a window-level direction fixes all text controls.

Before building the main screens, make a tiny test app and record results on every intended OS:

1. `العربية` only.
2. `English only`.
3. `محمد Abdullah 12345`.
4. `رقم الدعوة 2026 / A-15`.
5. Parentheses, slash, hyphen, colon and punctuation around Arabic and English.
6. Arabic with diacritics, long names, copy/paste, caret movement, selection, delete/backspace, IME/keyboard input and clipboard round-trip.
7. DataGrid columns, sorting, row selection and numeric cells under RTL.
8. Screen-reader accessible names and keyboard focus order in both locales.

Use native `TextBox` / standard input controls for simple name fields. Do not introduce a code editor or rich text editor unless needed. In particular, do not select AvaloniaEdit for RTL data-entry fields without testing its known RTL issue and current fix status. If the spike fails, test a browser-backed UI (for example, a maintained WebView-based application layer) before the architecture hardens. A broken Arabic experience is a release blocker, not a cosmetic issue.

## 4. Solution structure

Create a conventional Visual Studio solution at repository root:

```text
Dawati.sln
Directory.Build.props
Directory.Packages.props
src/
  Dawati.Desktop/          # Avalonia shell, views, localization binding, navigation
  Dawati.Application/      # use cases, DTOs, validation, ports/interfaces
  Dawati.Domain/           # entities, value objects, domain rules, audit events
  Dawati.Infrastructure/   # SQLite/EF Core, backup, import/export, repositories
  Dawati.Documents/        # template model, PDF/DOCX exporters, fonts, print metrics
  Dawati.Migration/        # isolated legacy import utilities; never ship old DB engine
 tests/
  Dawati.Domain.Tests/
  Dawati.Application.Tests/
  Dawati.Infrastructure.Tests/
  Dawati.Migration.Tests/
  Dawati.Documents.Tests/
  Dawati.UI.Tests/
 docs/
```

Keep the domain independent from Avalonia, EF Core and document renderer libraries. The Desktop project calls application services; it does not contain SQL or business calculations.

## 5. Domain design direction

Use domain concepts that express actual business meaning. Candidate entities:

- `Category`
- `Subcategory` with verified sequence/serial field and introduction/recommendation metadata
- `Invitee` / `NameRecord` retaining the five name parts plus independently preserved legacy fields
- `Collection` / `EventEdition` only after confirming annual data rules
- `PrintSelection` separate from the original legacy `mark` flag
- `PrintTemplate` and `LabelStockPreset`
- `PrintJob` / immutable `ExportSnapshot`
- `ImportBatch`, `LegacySourceRow`, `AuditEvent`

Do not force a one-to-one mapping before the live source data is understood. A raw import/staging model should hold every original field and provenance even if the final domain model evolves.

## 6. Persistence decision

### Local-first SQLite mode

Use one database file in the user's local application data location with restricted OS permissions. Enable foreign keys and transactional writes. Implement schema versioning and tested backup/restore. Store user settings separately or in a dedicated settings table. Do not keep company data under the install directory or in Git.

### Future central mode

If more than one operator needs concurrent access, do not put the SQLite file on a shared folder. Add an authenticated API and PostgreSQL database with server-side backups and roles. Plan the domain/repository interfaces now, but do not implement a complex server until the actual concurrency requirement is confirmed.

## 7. Modern security posture

- No hard-coded DB login or password.
- Local-first; no external sync by default.
- Least-privilege local data access; optional application roles only if operator/admin separation is required.
- Encrypted backups when stored off-device; document recovery-key handling.
- Privacy-filtered logs; no full invitee names in routine telemetry/logging.
- Explicit audit trail for import/edit/archive/restore/serial repair/export actions.
- Dependency pinning, license checks, SBOM, vulnerability scanning and update policy.

## 8. Why not just upgrade PowerBuilder or SQL Anywhere?

This is not a simple runtime refresh. The legacy client is 32-bit PB6, has static connection credentials, relies on old ODBC/runtime DLLs and uses a database from an obsolete engine era. Keeping the old PB client connected to a modern database would retain the hardest compatibility risks. The new application should replace the client, preserve the data by a controlled extraction pipeline, and keep legacy binaries only in a protected forensic archive.
