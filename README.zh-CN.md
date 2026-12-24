# 装甲元帅编辑器

[English](README.md) · [繁體中文](README.zh-TW.md) · [Italiano](README.it.md) · **简体中文** · [日本語](README.ja.md)

PGEdit 可以编辑《装甲元帅》（Panzer General）和 Allied General 的 `PANZEQUP.EQP` 装备文件。你可以修改单位名称、攻防数值、移动力、燃料、弹药和购买价格。新版采用 Avalonia 和 .NET 8，支持 Windows、Linux 和 macOS。[旧版 Windows Forms 项目](PGEdit/) 仍然保留。

![简体中文界面中的 ME262A1 战斗机及能力雷达图](images/avalonia-zh-CN.png)

## 开始使用

1. 复制游戏中的 `PANZEQUP.EQP`，或使用[示例文件](PGEQConsole/PANZEQUP.EQP)的副本练习。
2. 在顶部选择 **简体中文**。编辑器会记住你的选择。切换语言会保留当前单位、搜索条件和未保存的修改。
3. 在单位列表下方选择名称编码，按 **Ctrl+O** 打开副本。如果名称乱码，请更换编码并重新打开。
4. 按名称或类别搜索单位，修改数值后按 **Ctrl+S** 核对并保存。切换到其他单位前请先保存。

每次打开文件后，首次保存会在同一目录创建带时间戳的 `.bak` 备份。**Ctrl+Z** 撤销，**Ctrl+Y** 重做。这两项操作会直接写入当前文件，最多保留 100 条操作记录。

## 表格编辑

打开装备文件副本后按 **Ctrl+G**。双击单元格即可编辑，也可以从 Excel 复制不含标题的矩形区域，选中左上角的起始单元格后按 **Ctrl+V**。各行按文件原始顺序排列，单位编号只读。数值范围为 0～255，价格为 0～3060 且须为 12 的倍数。按 **Ctrl+S** 核对并确认批量保存。返回主窗口后按 **Ctrl+Z** 整批撤销，按 **Ctrl+Y** 重做。

![表格编辑](images/table-zh-CN.png)

### 使用 Excel 批量修改装备（.xlsx）

1. 打开装备文件副本，按 **Ctrl+G**，选择 **导出 Excel**。工作簿包含表格中尚未保存的修改。
2. 在 Excel 的 **Equipment** 工作表中修改名称或数值。保留全部单位、列名和 ID。排序时请连同 ID 整行排序。将公式结果粘贴为值，另存为 `.xlsx` 并关闭工作簿。
3. 返回同一份未更改的装备文件，使用相同编码。先保存或放弃表格中未保存的修改，再点击 **导入 Excel**。如果已写入装备文件，请重新导出工作簿。
4. 预览会列出单位数、更改单元格数及新旧值。点击 **应用到表格** 才会更新表格，取消不会修改数据。导入只更新表格。按 **Ctrl+S** 核对并确认后才会写入文件。返回主窗口可按 **Ctrl+Z** 整批撤销。

请将 **A 到 S 列** 一起排序，保留 S 列校验码。旧版 v1.3.0 工作簿须保持原始 ID 顺序。清空已有名称或仅交换 ID 会阻止导入，错误会标明单元格位置。若出现单列排序提示，请核对数据。

编辑器会核对文件指纹、编码和单位编号。请保留隐藏的 **PGEdit** 工作表。只支持本工具导出的工作簿，不支持宏。编辑器本身不需要安装 Excel。

## 文件兼容性

**界面语言与名称编码相互独立。** 编辑器不会自动识别游戏版本或编码。可选 Big5（默认 CP950）、DOS CP437、DOS CP850 和 Windows-1252。目前不支持 GBK（CP936）或日文 CP932。选择简体中文不会转换装备文件中的名称。

| 版本 | 编辑器测试结果 |
| --- | --- |
| Panzer General DOS 1.2 | 软盘版和光盘版各一份，每份 424 个单位均通过读取、修改、重新打开和逐字节还原测试。 |
| Panzer General Windows 95 | 仓库中的三份样本通过读写测试，具体发行版本尚未确认。 |
| Allied General Windows | 1.1 版文档记载的文件大小与样本相同，仅凭大小无法确认版本。 |

两份 DOS 文件均为 21,252 字节，只有 8 个字节不同，包括 GB Archer 的对软目标攻击值。示例文件多出 13 条记录。两份 DOS 样本的名称都只含 ASCII 字符，无法据此确定其他语言版本的编码。尚未在原版游戏中测试修改后的文件。

- 前两个字节以小端序记录总数。每条记录占 50 字节，包括首条 `RESERVED` 在内共允许 2 至 500 条。编辑器会核对文件长度。
- 新名称最多 19 字节，末尾保留一个空字符。名称不变时保留全部 20 个原始字节。
- 价格向上取整到 12 的倍数。

## 构建与测试

安装 .NET 8 SDK，在仓库根目录执行以下命令。

```sh
dotnet build PGEdit.Avalonia -c Release
dotnet run --project PGEdit.Avalonia -c Release
```

GitHub Actions 会运行以下两组测试。第一组检查五种语言、保存和撤销等功能，第二组默认使用两份合成的 DOS 文件。测试只操作临时副本。

```sh
dotnet run --project tests/Issue1 -c Release
dotnet run --project tests/Dos -c Release
```

如需重测 [DOS 1.2 原始样本](tests/Dos/README.md)，请依次提供软盘版和光盘版的路径。测试会先核对 SHA-256。

```sh
dotnet run --project tests/Dos -c Release -- /path/to/floppy/PANZEQUP.EQP /path/to/cd/DAT/PANZEQUP.EQP
```

## 打包 Windows x64 独立版本

```sh
dotnet publish PGEdit.Avalonia -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./out/win-x64
```

其他平台请参阅 [Avalonia 项目说明](PGEdit.Avalonia/README.md)。
