# PGEdit.Avalonia

裝甲元帥修改器 — Modern UX 重寫版,基於 .NET 8 + Avalonia 11。

> 既有 WinForms 版 (`PGEdit/`) 保留不動,本目錄為平行新版。
> 兩者共用底層 `PGEQReader` 的 .cs source,以 `<Compile Include="..\PGEQReader\*.cs" Link="..." />` 連結;兩個專案都嵌入同一份 XML 字串表。

## Interface language · Lingua dell’interfaccia · 介面語言

Choose **English**, **Italiano**, **繁體中文**, **简体中文** or **日本語** in the top bar. The choice is saved locally.
The selector below the unit list changes the name encoding for the **next file you open**.
Reopen a copy if names look wrong. Check accented names before editing. A successful
decode alone cannot identify the edition or code page.

Scegli **Italiano** nella barra in alto. Il selettore sotto l’elenco delle unità imposta
la codifica dei nomi per il **prossimo file**. Se gli accenti sono errati, cambia codifica
e riapri una copia del file. Cambiare lingua non traduce i nomi nel gioco.

上方選單會立即切換介面，保留目前編輯內容。首次依系統語言選擇繁中、簡中、日文、義文或英文，其後優先讀取
LocalApplicationData 下的 `PGEdit.Avalonia/language.txt`。無寫入權限時只在本次執行有效。
`PGEDIT_SETTINGS_DIR` 可覆寫設定根目錄供測試隔離。共用字串在
`PGEQReader/Localization/Strings.xml`，每個 key 都要有 zh-TW、zh-CN、ja、en 和 it。舊版
`get_type_name(int)` 保留原行為，另有接受 `EquipmentText` 的多載。

- 左下方可選 CP950（原預設）、437、850、1252，於下次開檔生效。請確認目前編碼及名稱，先用副本試改。
- 修改名稱上限為 19 bytes，最後保留 NUL。原名不變時保留全部 20 bytes，包括填充及無 NUL 的滿長名稱。
- 僅接受 2-byte 小端計數、每筆 50 bytes、首筆名稱為 `RESERVED` 加 NUL，總筆數含保留筆為 2–500 的檔案。這是本工具的保守檢查，無法識別發行版本。部分合法變體或模組可能無法開啟。遊戲引擎可能另有限制。
- 第一次寫入建立 .bak。偵測到外部修改時拒絕寫回。僅編輯 EQP，不更改遊戲執行檔、字型或其他文字資源。
- 從儲存庫根目錄執行 `dotnet run --project tests/Issue1 -c Release`。測試在暫存目錄操作樣本副本與合成資料，並以 Avalonia Headless 測試語言切換和儲存。需要 .NET 8 及 Skia 原生相依套件。
- 執行 `dotnet run --project tests/Dos -c Release` 測試兩份合成裝備檔。DOS 1.2 軟碟版及光碟版實檔已通過編輯器讀寫與還原測試，詳見 [實檔重測方式及限制](../tests/Dos/README.md)。

## UX 改進對照

| 舊版 (WinForms) | 新版 (Avalonia) |
|---|---|
| 18 欄位平鋪、無分組 | 卡片分組 (識別 / 攻擊 / 防禦 / 機動 / 經濟 / 進階) |
| 9pt 新細明體,固定 pixel 佈局 | Inter + Noto Sans TC,DPI-aware,可拉伸 |
| 無 Dark mode | 可在 Dark / Light 主題切換,預設 Light |
| ListBox 純文字 | 單位類別 glyph + 搜尋 (`SearchQuery` 即時過濾) |
| `MouseHover` 才顯示說明 | `Watermark` + `ToolTip` + 永遠可見的 hint |
| 直接覆寫 .EQP | 第一次儲存自動 `*.YYYYMMDD-HHMMSS.bak` |
| 無 undo / 無 diff preview | Ctrl+Z / Y、儲存前 DiffDialog 列出全部變更 |
| 純 textbox,可輸入 999 破檔 | `NumericUpDown` + `Slider` 軟上限,cost 自動 step 12 |
| `unknown1~5` 直接外露 | 收進 Expander「進階 / Raw bytes」 |

## 目錄

```
PGEdit.Avalonia/
├── PGEdit.Avalonia.csproj      ← .NET 8,SDK-style,引用 PGEQReader source
├── Program.cs                   ← 進入點,註冊 CP950
├── App.axaml / .cs              ← Fluent + 自定 dark/light palette
├── app.manifest                 ← Windows DPI awareness
├── Models/
│   ├── UnitDto.cs               ← 一筆 unit 的不可變快照
│   ├── UnitType.cs              ← enum + Registry (顯示名/glyph/分類)
│   └── StatBounds.cs            ← 軟/硬上限與 hint 文字
├── Services/
│   ├── EquipmentFileService.cs  ← 包 pgeq_reader,DTO 進出
│   ├── BackupService.cs         ← 第一次寫入前 timestamped .bak
│   └── UndoRedoService.cs       ← (Before, After) stack,深度 100
├── ViewModels/
│   ├── MainWindowViewModel.cs   ← 開檔 / 搜尋 / 儲存 / undo / redo
│   ├── UnitEditorViewModel.cs   ← 編輯區所有欄位 + IsDirty 追蹤
│   └── UnitListItemViewModel.cs ← 左側列表單筆
├── Views/
│   ├── MainWindow.axaml         ← 主視窗 mockup (左列表 / 右分組編輯)
│   └── DiffDialog.axaml         ← 儲存前差異確認
├── Controls/
│   └── StatRadarChart.cs        ← 7 軸雷達圖 (custom Control)
├── Converters/
│   └── BoolToBrushConverter.cs
└── Themes/
    └── AppTheme.axaml           ← .card / .h2 / .label 等 utility class
```

## Build (docker)

不依賴本機 .NET SDK,從專案根目錄執行:

```bash
docker run --rm -v "$PWD":/src -w /src/PGEdit.Avalonia \
    mcr.microsoft.com/dotnet/sdk:8.0 \
    dotnet publish -c Release -r linux-x64 --self-contained \
                   -p:PublishSingleFile=true -o ./out
```

執行檔:`PGEdit.Avalonia/out/PGEdit.Avalonia`。

Windows / macOS 對應的 RID:
- Windows x64:`-r win-x64`
- macOS Apple Silicon:`-r osx-arm64`
- macOS Intel:`-r osx-x64`

## Run (開發)

```bash
docker run --rm -it -v "$PWD":/src -w /src/PGEdit.Avalonia \
    --net=host -e DISPLAY=$DISPLAY \
    -v /tmp/.X11-unix:/tmp/.X11-unix \
    mcr.microsoft.com/dotnet/sdk:8.0 \
    dotnet run
```

> Linux 桌面需 X11 forwarding;Wayland 使用者請改用 publish + 本機執行。

## 打包 Windows release

產出 `.zip` 與 `.exe (SFX,自解壓含啟動)` 兩個檔到 `dist/`:

```bash
./PGEdit.Avalonia/make-release.sh
```

腳本會 (第一次跑會自動 cache 不重複下載):

1. docker publish win-x64 self-contained single-file
2. 與 README.txt 一起 zip
3. 從 7-zip.org 抓 Windows SFX module
4. 串接 SFX + config + 7z payload 成可雙擊執行的 `*-setup.exe`

成品:

| 檔案 | 大小 | 用途 |
|---|---|---|
| `PGEdit.Avalonia-<ver>-win-x64.zip` | ~38 MB | 一般 zip |
| `PGEdit.Avalonia-<ver>-win-x64-setup.exe` | ~28 MB | 自解壓 SFX,雙擊解到當前目錄並自動跑 |

## 快捷鍵

| Key | Action |
|---|---|
| Ctrl+O | 開啟 .EQP |
| Ctrl+S | 儲存 (跳 DiffDialog) |
| Ctrl+Z / Ctrl+Y | Undo / Redo |
| ↑ / ↓ | 上 / 下一個單位 |

## 待辦 (尚未實作,留給後續迭代)

- 單位對比模式 (選 2~3 個單位疊圖)
- Export / Import preset (JSON)
- 完整型 Light theme 校色 (現只是反轉 dark)
- 自動偵測 PG DOS / WIN95 / Allied General 的版本與編碼（目前只有結構檢查及手選編碼）
