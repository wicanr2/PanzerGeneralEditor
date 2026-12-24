# DOS equipment regression tests

Run from the repository root with .NET 8. With no arguments the suite generates two 425-record files with artificial unit values and nonzero bytes in fields the editor must preserve.

```sh
dotnet run --project tests/Dos -c Release
```

## Reference files

To repeat the DOS 1.2 checks, supply both unmodified equipment files in floppy, CD order. Keep the files outside the repository. The suite checks their SHA-256 digests against [Samples.cs](Samples.cs) and edits only temporary copies. A hash mismatch means the input differs from the reference, which alone says nothing about compatibility.

```sh
dotnet run --project tests/Dos -c Release -- /path/to/floppy/PANZEQUP.EQP /path/to/cd/DAT/PANZEQUP.EQP
```

The [archive listing](https://panzergeneraldownload.com/panzer-general-for-dos.html) identifies the floppy and CD-ROM releases as version 1.2. The floppy sample came from `PG/DAT/PANZEQUP.EQP` and the CD sample from the `PANZERV1.2` volume. The hashes identify the files tested here without authenticating their provenance.

Both files have a two-byte little-endian count of 425, followed by one reserved record and 424 units of 50 bytes each. Seven differences occur at record offset 44 (combat animation in the reader). At file offset 10073, GB Archer has soft attack 1 on floppy and 0 on CD. Offsets start at zero.

## Coverage

- Compare decoded fields with an independent byte parser under CP437, CP850, CP950 and Windows-1252.
- For each unit, check unchanged saves, change 16 numeric fields together, compare the entire file with expected bytes, reopen, restore and compare again.
- Round-trip a synthetic CP850 name (`Città`) and reject invalid names, truncated data, incorrect counts and damaged reserved markers.
- Render a headless Avalonia window in all five languages with pending edits. Confirm the Simplified Chinese save dialog for the floppy sample and the Japanese dialog for the CD sample, verify the single-byte change and backup, then undo, redo and undo again.

Both reference files passed on Linux with .NET 8 and the v1.1.0 editor. All their names were ASCII. Translated game files, the packaged Windows executable and in-game loading require separate checks.
