# Panzer General Editor

**English** · [繁體中文](README.zh-TW.md) · [Italiano](README.it.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

Edit unit names, attack and defense values, movement, supply and purchase costs in
`PANZEQUP.EQP` files from **Panzer General** and **Allied General**. The desktop
editor runs on .NET 8 with Avalonia. The original Windows Forms editor is still
available in [PGEdit](PGEdit/).

![English interface showing the ME262A1 fighter, its combat values and radar chart](images/avalonia-en.png)

## Try the editor

With the .NET 8 SDK installed, run these commands from the repository root.

```sh
dotnet build PGEdit.Avalonia -c Release
dotnet run --project PGEdit.Avalonia -c Release
```

1. Make a working copy of your equipment file. To try the editor without touching a game installation, copy [the sample file](PGEQConsole/PANZEQUP.EQP).
2. Choose **English**, **Italiano**, **繁體中文**, **简体中文** or **日本語** in the top bar. The editor remembers your choice.
3. Select the unit name encoding below the list, then press **Ctrl+O** to open the copy. If accents or Chinese characters look wrong, change the encoding and reopen the file.
4. Search by name or unit class. Select a unit, adjust its values and press **Ctrl+S** to review the changes. Save before selecting another unit.

The first save after opening a file creates a timestamped `.bak` beside it. **Ctrl+Z** and **Ctrl+Y** undo and redo saved changes directly in the open file. The editor keeps up to 100 changes in memory.

## Interface languages

Switching languages keeps the current selection, search text and unsaved edits. The screenshots show the same unit from the same file. The name **ME262A1** and its values stay the same while the labels change.

[Simplified Chinese screenshot](images/avalonia-zh-CN.png) · [Japanese screenshot](images/avalonia-ja.png)

### Italiano

Seleziona **Italiano** nella barra in alto. Per cambiare la codifica dei nomi, usa il menu sotto l’elenco delle unità e riapri una copia del file. Verifica gli accenti prima di salvare.

![Interfaccia italiana con il caccia ME262A1 e i valori di attacco e difesa](images/avalonia-it.png)

### 繁體中文

在上方選擇 **繁體中文** 即可切換介面。若單位名稱出現亂碼，請在左下角調整編碼後重新開啟檔案副本。

![繁體中文介面顯示 ME262A1 戰鬥機的攻防數值與能力雷達圖](images/avalonia-zh-TW.png)

## Table editor

Open a copy of the equipment file and press **Ctrl+G**. Double-click a cell to edit it, or select a starting cell and press **Ctrl+V** to paste a rectangular range from Excel without headers. Rows follow file order. The unit number is read-only. Enter values from 0 to 255 and prices from 0 to 3060 in multiples of 12. Press **Ctrl+S** to review the changes, then confirm to save them together. In the main window, **Ctrl+Z** undoes the entire batch and **Ctrl+Y** reapplies it.

![Table editor](images/table-en.png)

### Edit in Excel (.xlsx)

1. Open a copy of your EQP file, press **Ctrl+G** and choose **Export Excel**. The workbook contains the current table, including pending edits.
2. Edit the **Equipment** sheet in Excel. Keep the headers and ID column intact. You can sort entire rows, including IDs. Keep all units, use plain values and paste formula results as values. Save as `.xlsx` and close the workbook.
3. Return to the same unchanged EQP with the same encoding. Save or discard any pending edits before choosing **Import Excel**. If you saved changes to the EQP, export a fresh workbook first.
4. Review the unit and cell counts and the before/after values. Choose **Apply to table** to stage the edits or cancel to leave the table unchanged. Press **Ctrl+S** to review and confirm. Import alone leaves the file untouched. **Ctrl+Z** in the main window undoes the batch.

Sort all columns **A–S** together. Keep the row key in S. Older v1.3.0 workbooks require the original ID order. Clearing an existing name or changing IDs alone blocks import. Cell errors include the worksheet address. Check any warning about possible single-column sorting.

PGEdit checks the file fingerprint, encoding and unit IDs. Keep the hidden **PGEdit** sheet. Generic workbooks and macros are unsupported. The editor itself does not require Excel.

## File compatibility

The editor checks the equipment layout when opening a file. **Game edition and text encoding are not detected automatically.** A file can pass the layout checks and still display the wrong characters.

| Target | What has been checked |
| --- | --- |
| Panzer General for DOS | Two DOS 1.2 files (floppy and CD-ROM) passed read, edit, reopen and byte-for-byte restore tests for all 424 editable units per file. [Test details](tests/Dos/README.md). |
| Panzer General for Windows 95 | Three repository samples passed read/write tests. Their original release versions have not been established. |
| Allied General for Windows | The documented 1.1 file size matches the samples. File size alone cannot identify the game. |

Both DOS files contain 21,252 bytes (425 records including `RESERVED`). They differ at eight bytes, including the soft attack value of **GB Archer**. Keep a copy of your own edition’s file. The repository sample has 13 more records. All names in the DOS samples were ASCII, so they cannot establish which code page a translated edition uses.

The regression tests cover the editor. Loading edited files in each original game is still unverified.

- **Layout.** The first two bytes give the little-endian record count. Each record occupies 50 bytes. The editor accepts 2–500 records including the first `RESERVED` record and checks the exact file length. Some mods may use another layout. See the [format notes](doc/PANZEQUPAnalysis.txt).
- **Unit names.** Choose Big5 (CP950), DOS CP437, DOS CP850 or Windows-1252 before opening a file. The default is CP950. The Simplified Chinese and Japanese interfaces do not add support for GBK or CP932. A new name can use up to 19 encoded bytes plus a terminating zero. Unchanged names retain all 20 original bytes.
- **Cost.** Purchase prices are stored in multiples of 12. The editor rounds an intermediate value up to the next multiple.

## Build and test

Run the regression suite from the repository root. It uses temporary copies of three sample files, generated encoding cases and a headless Avalonia window. It checks byte preservation, invalid input, language switching, confirmation, backups, undo and redo.

```sh
dotnet run --project tests/Issue1 -c Release
dotnet run --project tests/Dos -c Release
```

GitHub Actions runs both commands on pushes and pull requests. The DOS suite generates two synthetic files by default. To repeat the original file checks, [supply both reference files locally](tests/Dos/README.md).

To build a self-contained desktop executable, choose a runtime identifier such as `win-x64`, `linux-x64`, `osx-arm64` or `osx-x64`.

```sh
dotnet publish PGEdit.Avalonia -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./out/win-x64
```

For a Linux build with Docker, run `./PGEdit.Avalonia/docker-build.sh linux-x64`. See the [Avalonia guide](PGEdit.Avalonia/README.md) for platform and packaging notes.

## Project guide

| Path | Purpose |
| --- | --- |
| [PGEdit.Avalonia](PGEdit.Avalonia/) | Desktop UI, unit list, stat sliders, radar chart and save preview |
| [PGEQReader](PGEQReader/) | Equipment reader shared by the two editors |
| [Strings.xml](PGEQReader/Localization/Strings.xml) | Shared labels and messages. Keep the same format placeholders in all five languages. |
| [tests/Issue1](tests/Issue1/) | Regression tests for localization and equipment files |
| [tools](tools/README.md) | Data exploration and unit icon extraction |
| [PGEdit](PGEdit/) | Legacy Windows Forms project for Visual Studio 2012 and .NET Framework 4.5 |

Maintained by [Chun-Yu Wang](https://github.com/wicanr2).
