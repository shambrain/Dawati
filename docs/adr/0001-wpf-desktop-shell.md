# ADR 0001 — WPF on .NET 10 LTS as the desktop shell

- Status: **Accepted**
- Date: 2026-12-02
- Supersedes: the earlier "Avalonia UI 12.x" preference recorded in `AGENTS.md`

## Context

The product target is a single-user, local-first Windows desktop application used by the
office that currently runs the PowerBuilder 6 / SQL Anywhere 5 program. The requirements that
carry the most risk are:

- a genuinely RTL Arabic UI with a matching English LTR UI, switchable at run time;
- mixed Arabic/English name entry, selection, copy/paste and IME behaviour;
- exact printed output (A4, labels, envelopes) with a preview that cannot drift from the PDF;
- no dependency on the legacy runtime.

`AGENTS.md` proposed Avalonia with a mandatory RTL spike before committing. The spike outcome
and the remaining constraints are recorded here.

## Decision

Use **WPF on .NET 10 LTS** (`net10.0-windows`) for `DawatiHub.Desktop`.

## Rationale

1. **Arabic text and bidi are handled by the platform.** WPF's text stack (DirectWrite) covers
   Arabic shaping, the Unicode bidi algorithm and IME input without third-party work. The risk
   listed in `AGENTS.md` ("if the controls fail on any target OS, switch to a browser-backed
   layer") is removed rather than mitigated.
2. **`FlowDirection` is a first-class, inherited property.** Switching the root grid's
   `FlowDirection` mirrors the whole layout without duplicating views; a per-field
   `dir="auto"` equivalent is achieved with `FlowDirection` on text runs.
3. **WebView2 is native to WPF.** The approved PDF path (HTML/CSS → headless Edge, see
   `docs/PDF-ENGINE-DECISION.md`) needs a browser control for preview. WebView2 is supported
   and versioned by Microsoft; on Avalonia it is a community control.
4. **No cross-platform requirement has been proven.** The owner's machines are Windows. WPF
   removes an abstraction layer and a class of rendering differences at zero business cost.
   If macOS/Linux becomes a real requirement, the Application/Domain/Infrastructure/Documents
   layers are platform-neutral and only the shell is replaced — this is recorded as the
   migration path.

## Consequences

- The desktop project targets `net10.0-windows`; the other projects target `net10.0` and can be
  reused by a different shell.
- The application is Windows-only until a second shell exists. This is an accepted limitation,
  not an oversight.
- Printing is delegated to Edge/WebView2 rather than to WPF's `PrintDialog`, which keeps the
  PDF and the preview byte-identical.

## Alternatives considered

| Option | Why not now |
|---|---|
| Avalonia 12.x | Unproven Arabic/RTL and printing maturity for this workload; no proven cross-platform need |
| WinUI 3 | Packaging/deployment complexity for a single-user offline installer |
| Browser/PWA shell | Printing and local file/backup access are central; a local desktop app is simpler to support |
| Electron | Large runtime, no benefit over WebView2 for the print path |
