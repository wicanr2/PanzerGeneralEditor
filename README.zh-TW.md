# 裝甲元帥編輯器 (Panzer General Editor)

[English](README.md) · **繁體中文** · [Italiano](README.it.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

針對 **Panzer General (DOS/WIN95)** 與 **Allied General** 的裝備檔
(`PANZEQUP.EQP`) 編輯器。可讀取與修改每個單位的數值:攻擊力、防禦力、
射程、偵查、移動量、油量、彈藥、價格等。

本 repo 包含兩個版本:

| 版本 | 技術 | 狀態 |
|---|---|---|
| **PGEdit.Avalonia** | .NET 8 + Avalonia 11,跨平台 (Win / Linux / macOS) | **主要開發版** |
| `PGEdit/` (舊版) | WinForms + .NET 4.5,Visual Studio 2012 | 保留不動 |

兩個版本共用底層解析器 `PGEQReader/`。

---

## PGEdit.Avalonia

上方選單可即時切換 **繁體中文、英文、義大利文、簡體中文及日文**。切換時會保留目前的單位、搜尋條件和未儲存的修改。

![繁體中文介面，選取第 006 號戰鬥機 ME262A1](images/avalonia-zh-TW.png)

[英文介面](images/avalonia-en.png) · [義大利文介面](images/avalonia-it.png) · [簡中介面](images/avalonia-zh-CN.png) · [日文介面](images/avalonia-ja.png)

### 第一次使用

請先複製一份 `PANZEQUP.EQP`。在左下角選擇名稱編碼，再按 Ctrl+O 開啟副本。若中文或重音字顯示異常，換編碼後重新開啟。編輯完成後先按 Ctrl+S 核對差異並存檔，再切換到另一個單位。復原與重做會直接寫入目前檔案。

介面語言與檔案編碼分開設定。可手動選擇 CP950、CP437、CP850 或 Windows-1252。目前不支援 GBK 或日文 CP932。改名上限為 19 bytes，另保留一個結尾 NUL。未改名時會保留原有的 20 bytes。

### 表格編輯

開啟裝備檔副本後按 **Ctrl+G**。雙擊儲存格即可編輯，或從 Excel 複製不含標題的矩形範圍，選取左上角起始格後按 **Ctrl+V**。各列依檔案原始順序排列，單位編號唯讀。數值限 0～255，價格限 0～3060 且須為 12 的倍數。按 **Ctrl+S** 核對差異並確認整批儲存。回到主視窗後，按 **Ctrl+Z** 可整批復原，按 **Ctrl+Y** 重做。

![表格編輯](images/table-zh-TW.png)

#### 用 Excel 批次修改裝備（.xlsx）

1. 開啟裝備檔副本，按 **Ctrl+G**，選擇 **匯出 Excel**。活頁簿會包含表格中尚未儲存的修改。
2. 在 Excel 的 **Equipment** 工作表修改名稱或數值。保留所有單位、欄名和 ID。排序時要連同 ID 整列排序。公式請先複製並貼上為值，再存成 `.xlsx` 並關閉活頁簿。
3. 回到同一份未變更的裝備檔，使用相同編碼。若表格有未存修改，先儲存或放棄再按 **匯入 Excel**。若已寫入裝備檔，請重新匯出活頁簿。
4. 預覽會列出單位數、修改格數與新舊值。按 **套用至表格** 才會更新表格，取消不會改動資料。匯入只會更新表格。按 **Ctrl+S** 核對差異並確認後才會寫入。回到主視窗可按 **Ctrl+Z** 整批復原。

請將 **A 到 S 欄** 一起排序，保留 S 欄核對碼。舊版 v1.3.0 活頁簿須維持原始 ID 順序。清空既有名稱或只交換 ID 會阻止匯入，錯誤會標示儲存格位置。若出現單欄排序提示，請核對欄位內容。

編輯器會核對檔案指紋、編碼與單位編號。請保留隱藏的 **PGEdit** 工作表。僅支援從本工具匯出的活頁簿，不支援巨集。編輯器本身不需要安裝 Excel。

### 檔案相容性

開檔時會檢查檔案長度與第一筆 `RESERVED`。前兩個位元組以小端序記錄總筆數，含保留筆在內可接受 2 至 500 筆，每筆 50 bytes。遊戲版本與編碼仍需手動確認。

| 遊戲版本 | 編輯器驗證結果 |
|---|---|
| Panzer General DOS 1.2 | 軟碟版與光碟版各一份，均為 21,252 bytes。每份 424 筆裝備全數通過讀取、修改、重開與逐位元組還原測試。 |
| Panzer General Windows 95 | 儲存庫內三份樣本通過讀寫測試，原始發行版本尚未確認。 |
| Allied General Windows | 1.1 版文件所載的檔案大小與儲存庫樣本一致，仍不足以確認遊戲版本。 |

兩份 DOS 檔案有 8 個位元組不同，包括 `GB Archer` 的對軟目標攻擊力。儲存庫範例比 DOS 樣本多 13 筆，建議使用自己遊戲版本的裝備檔副本。兩份 DOS 樣本的名稱都是 ASCII，無法據此確認其他語系的編碼。尚未在原版遊戲中載入修改後的檔案。

### 功能

- **雙欄密集排版** — 攻擊/防禦在左,雷達圖、經濟、機動在右;小視窗可垂直捲動。
- **真實 PG hex 單位圖示** — 解析 `ART/TILEART.DAT` (SSI chunk-based 格式
  `Indx` / `Vers` / `CPal` / `RLEi`),抽出 256 個 `u###` hex sprite。EQP byte 42
  (`_little_icon`) 直接 index 進 `Assets/units/u<NN>.png`,跟遊戲中 hex 格子內
  顯示的 sprite 完全一致。
- **Dark / Light 主題** — 預設 Notion 風白底藍 accent,可由 `RequestedThemeVariant` 切換。
- **安全編輯** —
  - 首次儲存自動產生時間戳記 `.bak` 備份
  - 寫回前彈出 Diff 對話框列出每筆變更
  - Undo / Redo (Ctrl+Z / Ctrl+Y),深度 100
  - `NumericUpDown` 帶 range 驗證,避免亂打字破檔;價格自動修為 12 倍數
- **能力雷達圖** — 7 軸 (柔/硬/空/海 攻擊 + 地/空/近戰 防禦)。
- **搜尋與過濾** — 依名稱或類別即時過濾單位列表。
- **大字體** — 16 px 基準字級、64×64 單位圖示、寬鬆間距,長時間編輯不傷眼。
- **快捷鍵** — Ctrl+O 開啟 · Ctrl+S 儲存 · Ctrl+Z/Y 復原/重做 · ↑/↓ 上/下一個單位。

### 建置 (Docker,推薦)

不需要本機安裝 .NET SDK:

```bash
./PGEdit.Avalonia/docker-build.sh linux-x64
# →  PGEdit.Avalonia/out/linux-x64/PGEdit.Avalonia  (self-contained 單檔)
```

其他平台:

| 目標 | RID |
|---|---|
| Windows x64 | `win-x64` |
| macOS Apple Silicon | `osx-arm64` |
| macOS Intel | `osx-x64` |

### 建置 (本機 .NET 8 SDK)

```bash
cd PGEdit.Avalonia
dotnet publish -c Release -r <RID> --self-contained -p:PublishSingleFile=true -o ./out
```

### 目錄結構

```
PGEdit.Avalonia/
├── PGEdit.Avalonia.csproj      .NET 8 SDK-style;link 引用 PGEQReader source
├── Program.cs, App.axaml/.cs   進入點 + Fluent + dark/light palette
├── Models/                     UnitDto, UnitType, StatBounds, DiffRow
├── Services/                   EquipmentFileService, BackupService,
│                               UndoRedoService, UnitIconProvider
├── ViewModels/                 Main, UnitEditor, UnitListItem
├── Views/                      MainWindow.axaml, DiffDialog.axaml
├── Controls/                   StatRadarChart  (自製 Avalonia Control)
├── Themes/                     AppTheme.axaml  (.card / .h2 / .label utility class)
└── Assets/units/u000.png ~ u255.png
```

詳細說明見 [PGEdit.Avalonia/README.md](PGEdit.Avalonia/README.md)。

---

## 回歸測試

從儲存庫根目錄執行，測試程式會使用暫存副本。

```bash
dotnet run --project tests/Issue1 -c Release
dotnet run --project tests/Dos -c Release
```

GitHub Actions 會在推送與提出 Pull Request 時執行上述兩組測試。DOS 測試預設產生兩份合成資料。若要重測 DOS 1.2 實檔，請依序提供軟碟版與光碟版的檔案路徑，測試前會核對 SHA-256。詳見 [DOS 測試說明](tests/Dos/README.md)。

```bash
dotnet run --project tests/Dos -c Release -- /path/to/floppy/PANZEQUP.EQP /path/to/cd/DAT/PANZEQUP.EQP
```

## 工具 (tools/)

`tools/` 目錄提供探勘 PG 資料檔 + 從不同 PG 安裝重抽 unit icon 的腳本:

- `pg-data-explorer.py` — 掃描 PG `DATA/` 或 `ART/` 目錄,輸出每個檔的 magic、
  entropy、ASCII 字串、hex header 摘要報告。
- `extract-art-dat.py` — 解析 SSI chunk-based `.DAT` 檔 (`Indx` TOC + `RLEi`
  RLE-encoded indexed bitmap + `CPal` palette),每個 sprite 輸出一張 PNG。
- `build-icon-picker.py` + `icon-picker.html` — 產出 self-contained 的 HTML
  sprite gallery (依尺寸分組,可搜尋、點選指派、匯出 shell 指令)。

詳細說明見 [tools/README.md](tools/README.md)。

---

## 舊版 `PGEdit/` (WinForms)

保留不動。需要 Visual Studio 2012 + .NET Framework 4.5 建置,或直接執行
`PGEdit/prebuilt/PGEdit.exe`。

---

## 作者

Chun-Yu Wang (wicanr2@gmail.com)
