# Print environment and driver record

**Status: BLOCKED — no original print environment was available for this work unit.**
The legacy Marriage application is reported to be installed on another laptop. This machine has no
copy of that environment, no VM with the legacy runtime, and no credentials/path to reach it. No
original print preview, print job, `.psr`, `.prn` or scanned page was acquired.

This record therefore defines the exact evidence to collect when the environment is available. It
does **not** claim that any original output was measured.

---

## 1. What must be identified before any legacy execution

| Item | Record |
|---|---|
| Application folder | Absolute path, directory listing, total size |
| Executable | `marriage.exe` (or equivalent), SHA-256, version/PE metadata |
| Libraries | `MARRIAGE.PBL`, `marriage.pbd`, any other PBL/PBD, SHA-256 |
| Dependencies | DLLs, OCX, runtime files, `pbodb60.ini`, `pblab60.ini`, INI/REG configuration |
| Database | Exact DB/DBA/LOG files, SQL Anywhere version, DSN/connection string (redact the password) |
| Fonts | Installed faces/resources used by the DataWindows (Monotype Koufi, MCS Arafat, Simplified Arabic, Arial) |
| Printer | Windows printer name, driver name and version, port, default printer |
| OS | Windows version/build, display scaling, locale |
| Application build | Root PBL hash and deployment PBD hash |

Known values on the current machine (not the legacy laptop):

- Windows 10 Pro 22H2, build 19045, 125 % scaling.
- Installed printers: `TOSHIBA e-STUDIO5015AC-13977843` and `TOSHIBA e-STUDIO4518A-14142366`
  (Microsoft IPP Class Driver), plus OneNote virtual printers.
- Fonts: **Simplified Arabic** and Arial are installed; **Monotype Koufi** and
  **MCS Arafat S_U normal.** are **not** installed.

## 2. Safe acquisition procedure

1. Work in the disposable VM lab with snapshots and no production network.
2. Hash every original file with SHA-256 before touching it; record size and timestamp.
3. Copy the whole application folder to an independent working directory. Never run the original
   in place.
4. Determine the SQL Anywhere 5.5.03 Build 1666 consistent clone/backup procedure from its bundled
   documentation. Do not assume a modern SQL Anywhere utility is compatible and do not copy an
   active database file blindly.
5. Create a disposable database copy, verify it opens read-only, then point the **copied**
   application at that copy only.
6. Verify which database file the copied process opens (handle/process inspection) before
   generating test records.
7. Add synthetic-only test records in the disposable copy if needed: Arabic, Latin, mixed-script,
   long names, honorifics, several families, serial gaps and duplicates.
8. Keep the copied environment and outputs in the protected forensic workspace, outside Git.

## 3. Capture record — required fields per report

Record one row per capture:

| Field | Example |
|---|---|
| DataWindow | `dwr_mainlist` |
| Menu path | `Report → Print the List` |
| Capture type | Print Preview / print job / physical scan / `.psr` |
| Printer | exact Windows printer name |
| Driver | name and version |
| Output file / scan | path, DPI, page count |
| Paper | A4 / Letter / label stock name, dimensions |
| Source/tray | printer setting |
| Orientation | portrait / landscape |
| Margins | as shown by the driver and as measured on the page |
| Scaling | 100 %, fit-to-page, driver scaling |
| Fonts | actual fonts used by the driver |
| Rows / families / pages | counts |
| Database copy | path, SHA-256, snapshot identity |
| Date/operator | timestamp and person |

## 4. Comparison rule

Use the same printer, driver, paper, tray, orientation, margins and scaling for the DawatiHub
comparison. A preview screenshot is supporting evidence, not a substitute for a print reference.
Record driver-induced differences separately from renderer differences.

## 5. Current gap

No row above can be completed on this machine. The print-parity matrix marks the original-reference
column **BLOCKED** for every report. Definition-level geometry is available in
`docs/LEGACY-PRINT-REFERENCE-CATALOGUE.md`; it is not proof of the printed page.
