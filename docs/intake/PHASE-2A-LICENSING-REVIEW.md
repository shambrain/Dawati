# Phase 2A — Licensing review

**Checked:** 2026-12-01 from NuGet `.nuspec` metadata, Microsoft lifecycle pages, vendor pricing/FAQ, and a **built-and-verified** package graph.
**Principle:** a package is approved only when its licence is stated, compatible with a closed-source commercial desktop product, and its obligations are recorded. **No licence declared = no grant.**

---

## 1. Runtime: stay on .NET 10 LTS

| | .NET 10 | .NET 11 |
|---|---|---|
| Type | **LTS** | **STS** |
| Released | 2025-11-11 | **2026-11-10** |
| End of support | **2028-11-14** | **2028-11-14** |

.NET 11 offers **zero additional support months** and moves the data layer onto `EF Core 11.0.0`, whose only dependency group is `net11.0` with **zero patches shipped**, versus `EF Core 10.0.15` with fifteen.

**Recommendation: target .NET 10 LTS.** Latest is SDK **10.0.404** / runtime **10.0.15**; the host is on 10.0.402 / 10.0.13, i.e. outside the servicing band.

## 2. Two findings that affect architecture, not just versions

### 2.1 `Avalonia.Controls.DataGrid` is deprecated — and this is the name grid
There is no 12.2.0 because the control is **officially deprecated**. The free replacement, `TableView`, is **read-only**.

This matters directly: the family/name management screen is an editable grid, and Phase 2A proved DataGrid 12.1.2 works against core 12.2.0 (RTL mirroring, in-cell edit, commit/discard, all five checks PASS) — but building the product's central screen on a deprecated control is a maintenance decision that cannot be deferred silently.

**Options:** continue on DataGrid 12.1.2 and accept deprecation · build on `TableView` plus a separate edit form · adopt a third-party editable grid · place text editing outside the grid. **This is a decision, not a task.**

### 2.2 `TreeDataGrid` is no longer free
The repository is archived "*moving to Avalonia Accelerate as a commercially supported component*"; documentation says it is available with **Avalonia Pro or higher**. Adding one `PackageReference` pulls in `AvaloniaUI.Licensing 3.1.3`, described as *"Internal license validation infrastructure for Avalonia Pro and XPF components."*

We do not currently need TreeDataGrid — but it must be **actively excluded**, not merely unmentioned.

## 3. Approval matrix

| Package | Version | Licence | Verdict |
|---|---|---|---|
| `Avalonia` | 12.2.0 | **MIT** | ✅ approved |
| `Avalonia.Themes.Fluent` | 12.2.0 | MIT | ✅ approved |
| `Avalonia.Controls.DataGrid` | 12.1.2 | MIT | ⚠️ approved technically, **deprecated** — decision required |
| `Avalonia.Controls.TreeDataGrid` | 12.3.3 | **commercial (Avalonia Pro)** | ⛔ **excluded** |
| `AvaloniaUI.Licensing` | 3.1.3 | commercial runtime | ⛔ **must not enter the graph** |
| `AvaloniaUI.DiagnosticsSupport` | 2.2.3 | **no licence declared** | ⛔ unapproved — exclude or obtain written clarification |
| `Avalonia.Fonts.Inter` | — | **ships no licence file** | ⚠️ OFL notice obligation is ours; must ship notices |
| `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.15 | MIT | ✅ approved |
| `Microsoft.Data.Sqlite` / `SQLitePCLRaw` | 10.0.15 / 2.1.13 | MIT / public domain | ✅ approved |
| `DocumentFormat.OpenXml` | 3.5.1 | **MIT** | ✅ approved |
| `QuestPDF` | 2026.9.2 | source-available, revenue-gated | ⚠️ **not approved** — eligibility unanswered; **and it fails the Arabic extraction gate** |
| `PDFsharp` / `PDFsharp.MigraDoc` | 6.5.0 | **AGPL-3.0-only** | ❌ rejected — and it *ships `net10.0` assets*, so it is easy to add by accident |
| `itext` core | 9.8.1.1 | AGPL | ❌ rejected |
| `itext.pdfcalligraph` | 5.1.1 | commercial + runtime licence component | ⚠️ procurement option only |
| Noto Naskh Arabic / Noto Sans | — | **OFL-1.1** | ✅ approved with notice + embedding conditions |

## 4. CI gate — specified and dry-run proven

Three layers: dependency inventory → deny-list (AGPL/SSPL/unknown) → allow-list with explicit entries.

A dry run over the real 17-package graph produced **14 PASS, 2 FAIL-NO-LICENCE, 1 REVIEW** — the two failures being exactly TreeDataGrid and Licensing, derived independently. So the gate catches the real problem, not a hypothetical one.

Required: SBOM artifact per release · fail on unpinned packages · record font SHA-256 · fail on any `null` licence.

## 5. Windows platform — a narrower answer than expected

Only **Windows 11 24H2 (26100)** is simultaneously .NET-supported **and** Avalonia Tier 1.

- Windows 10 **22H2** is Avalonia Tier 2 but **not** .NET-supported.
- Windows 10 consumer editions are excluded from .NET 10's matrix entirely (LTSC/Enterprise only).
- The host (Win10 Pro 20H2, 19042) is **Avalonia Tier 3** — "*issues will be closed and PRs will not be reviewed*".

**Provisional end-user baseline: Windows 11 24H2 or later.** Windows 10 should not appear in a supported-platform statement. The development host and the product baseline remain separate decisions; the host is unchanged.

## 6. Unresolved

1. QuestPDF eligibility — revenue band (< USD 1M consolidated), public-sector status, publicly traded status. **Note: even if eligible, QuestPDF currently fails the Arabic extraction requirement**, so eligibility alone does not approve it.
2. Written clarification or exclusion for `AvaloniaUI.DiagnosticsSupport`.
3. Which editable-grid strategy replaces deprecated DataGrid.
4. PDF engine choice after the extraction failure (Chromium vs iText).
5. Who signs off licence compliance per release.
