# パンツァージェネラル エディター

[English](README.md) · [繁體中文](README.zh-TW.md) · [Italiano](README.it.md) · [简体中文](README.zh-CN.md) · **日本語**

PGEdit は『Panzer General』と『Allied General』の装備ファイル `PANZEQUP.EQP` を編集するツールです。ユニット名、攻撃力、防御力、移動力、燃料、弾薬、購入価格などを変更できます。Avalonia と .NET 8 を使用し、Windows、Linux、macOS で動作します。[旧 Windows Forms 版](PGEdit/) も引き続き参照できます。

![日本語の編集画面で戦闘機 ME262A1 の能力を表示](images/avalonia-ja.png)

## 使い方

1. ゲームの `PANZEQUP.EQP` をコピーします。操作を試すには[サンプルファイル](PGEQConsole/PANZEQUP.EQP)のコピーも使えます。
2. 画面上部で **日本語** を選びます。次回の起動時にも同じ言語が使われます。表示言語を切り替えても、選択中のユニット、検索条件、未保存の変更は維持されます。
3. ユニット一覧の下で名前の文字コードを選び、**Ctrl+O** でコピーを開きます。文字化けする場合は、文字コードを変更して開き直してください。
4. 名前や兵種で検索し、数値を編集します。別のユニットを選ぶ前に **Ctrl+S** を押し、変更内容を確認して保存します。

ファイルを開いてから初めて保存すると、同じフォルダーに日時付きの `.bak` ファイルが作成されます。**Ctrl+Z** で元に戻し、**Ctrl+Y** でやり直せます。どちらも開いているファイルに直接書き込みます。履歴は最大 100 件です。

## 表形式で編集

装備ファイルのコピーを開き、**Ctrl+G** を押します。セルをダブルクリックして編集するか、Excel で見出しを除いた長方形の範囲をコピーし、左上の開始セルを選んで **Ctrl+V** で貼り付けます。行はファイルの順に並び、ユニット番号は読み取り専用です。数値は 0～255、価格は 0～3060 の範囲で 12 の倍数を入力します。**Ctrl+S** で変更内容を確認して一括保存します。メイン画面で **Ctrl+Z** を押すと一括で元に戻り、**Ctrl+Y** でやり直せます。

![表形式で編集](images/table-ja.png)

### Excel で一括編集する（.xlsx）

1. 装備ファイルのコピーを開き、**Ctrl+G** で **Excel に出力** を選びます。表の未保存の変更も出力されます。
2. Excel の **Equipment** シートで名前や数値を編集します。全ユニット、列見出し、ID を残し、並べ替えるときは ID を含む行全体を選択してください。数式の結果は値として貼り付け、`.xlsx` で保存してブックを閉じます。
3. 出力時と同じ未変更の EQP ファイルと文字コードを使います。表に未保存の変更がある場合は保存または破棄してから **Excel から読込** を選びます。EQP に変更を保存した場合は再度出力してください。
4. 読み込んだだけではファイルは変わりません。**Ctrl+S** で差分を確認して保存します。メイン画面で **Ctrl+Z** を押すと一括で元に戻せます。

ファイルのハッシュ値、文字コード、ユニット ID を照合します。非表示の **PGEdit** シートは削除しないでください。本ツールから出力したブックのみ対応し、マクロは使えません。PGEdit の実行に Excel のインストールは不要です。

## ファイルの互換性

**表示言語とユニット名の文字コードは別々に設定します。** ゲームの版や文字コードの自動判定には対応していません。選べるのは Big5（既定の CP950）、DOS CP437、DOS CP850、Windows-1252 です。日本語の CP932（Windows 版 Shift_JIS）や簡体字中国語の GBK には未対応です。日本語表示に切り替えてもゲーム内の名前は翻訳されません。

| 対象 | エディターでの確認結果 |
| --- | --- |
| Panzer General DOS 1.2 | フロッピー版と CD-ROM 版を各 1 ファイル検証。各 424 ユニットの読み込み、編集、再読み込み、復元後の全バイトの一致を確認しました。 |
| Panzer General Windows 95 | リポジトリ内の 3 ファイルで読み書きを確認しました。配布元のバージョンは未確認です。 |
| Allied General Windows | 1.1 版の資料に記載されたファイルサイズと一致しますが、サイズだけでは判別できません。 |

DOS 版の 2 ファイルはどちらも 21,252 バイトです。GB Archer の対非装甲攻撃を含む 8 バイトに違いがあります。リポジトリのサンプルはこれより 13 レコード多いため、お使いの版のファイルをコピーして編集してください。両方の DOS 版で名前はすべて ASCII でした。各国語版の文字コードや、編集後のファイルを元のゲームで読み込めるかどうかは未確認です。

- 先頭 2 バイトはリトルエンディアンのレコード数です。1 件は 50 バイトで、先頭の `RESERVED` を含めて 2～500 件に対応します。読み込み時にファイルサイズも照合します。
- 新しい名前は終端の NUL を除いて 19 バイトまでです。名前を変更しなければ元の 20 バイトが保持されます。
- 価格は 12 の倍数に切り上げられます。

## ビルドとテスト

.NET 8 SDK をインストールし、リポジトリのルートで実行します。

```sh
dotnet build PGEdit.Avalonia -c Release
dotnet run --project PGEdit.Avalonia -c Release
```

GitHub Actions でも次の 2 組のテストを実行します。1 組目は 5 言語の表示や保存、取り消しなどを検証します。2 組目は既定で生成した 2 つの DOS 形式のファイルを使います。書き込み先は一時コピーです。

```sh
dotnet run --project tests/Issue1 -c Release
dotnet run --project tests/Dos -c Release
```

[DOS 1.2 の検証用ファイル](tests/Dos/README.md)を使う場合は、フロッピー版、CD-ROM 版の順にパスを指定します。テストの開始時に SHA-256 を照合します。

```sh
dotnet run --project tests/Dos -c Release -- /path/to/floppy/PANZEQUP.EQP /path/to/cd/DAT/PANZEQUP.EQP
```

## Windows x64 用の単体実行ファイルを作成する

```sh
dotnet publish PGEdit.Avalonia -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./out/win-x64
```

他の環境については [Avalonia 版の説明](PGEdit.Avalonia/README.md)をご覧ください。
