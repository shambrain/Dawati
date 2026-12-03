# Forensic tools (non-shipping)

These console projects read legacy evidence. They are **not** part of `DawatiHub.sln` and must
never be referenced by the shipped application.

Both tools are read-only: `PblInventory` opens the library with `FileAccess.Read`, and `DwSpec`
only reads text files that `PblInventory` produced. Neither writes to its input.

## PblInventory

Extracts the entries of a PowerBuilder 6 `.pbl` library and its data-page chains.

```powershell
dotnet run --project tools\PblInventory -- <library.pbl> <output-directory> --name <label>
```

Output:

| File | Contents |
|---|---|
| `inventory.csv` | one row per object: index, name, extension, type code, declared size, page chain, page count, payload bytes, SHA-256, text SHA-256, source/binary, ambiguity flag |
| `inventory.json` | library-level summary (size, SHA-256, counts, payload total) |
| `objects/` | one file per object; source objects are CP1256 decoded to UTF-8, compiled objects are copied verbatim |

The layout was derived from the sealed `MARRIAGE.PBL` and verified against the documented
totals: root 103 entries / 560,684 bytes, backup 91 / 529,593, newmariiage 103 / 560,682 —
297 objects, 147 source-form, matching the earlier extraction exactly.

**Never commit `objects/`**: `marriage.sra` contains the legacy database credential.

## DwSpec

Reads exported `.srd` DataWindow source and writes a normalised JSON print specification.

```powershell
dotnet run --project tools\DwSpec -- <objects-directory> <output.json>
```

Recorded per DataWindow: units, orientation, paper code, the four print margins, band heights,
group/newpage rule, table columns and every object's band, geometry, font and expression.

Set `DAWATI_DWSPEC_DEBUG=1` to dump the top-level block structure while diagnosing a parse.
