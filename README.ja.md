# EfsTools

[한국어](README.md) | [English](README.en.md) | [Русский](README.ru.md)

Qualcommモデムのファイルシステム（EFS）を読み書きするコマンドラインプログラムです。PC上で動作し、接続した端末と診断（DIAG）ポート経由で通信します。

[JohnBel/EfsTools](https://github.com/JohnBel/EfsTools)をフォークし、変更を加えたバージョンです。オリジナルと異なる点は[下記](#オリジナルとの違い)にまとめています。

> [!WARNING]
> EFSには、通信に必要な端末固有の設定が保存されています。誤って変更すると、通信できなくなるおそれがあります。書き込みや削除の前に`downloadDirectory`でバックアップを取り、変更するファイルの意味を理解している場合にのみ使用してください。

## できること

- 接続した端末とEFSの情報の表示
- EFSのファイルの読み取り、書き込み、名前の変更、削除
- EFSのフォルダーの作成、削除、一覧表示
- フォルダー単位でのPCへのダウンロードと端末へのアップロード
- モデム設定のJSON形式での保存と適用
- MBN（モデム設定）ファイルの展開
- モデムのログとメッセージの取得
- WebDAVによるEFSへのアクセス

## 必要なもの

- [.NET 10に対応した](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md)WindowsまたはLinux
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。ソースを自分でビルドする場合にのみ必要です。ビルドしたプログラムを別のPCで実行するだけなら、ランタイムで足ります。[配布しているWindows用ビルド](#ダウンロード)には.NETが含まれているため、どちらも不要です。
- 診断ポートが有効になっているQualcomm搭載端末。Windowsでは、QualcommのUSBドライバーも必要です。
- Linuxでは、シリアルポートライブラリ`libnserial.so.1`。プログラムには含まれていないため、[SerialPortStream](https://github.com/jcurl/SerialPortStream)の説明に従って別途インストールしてください。

このフォークでの変更内容は、Linuxではテストしていません。また、オリジナルの段階からPC側のパスをWindows形式（`\`）で組み立てている箇所があるため、`extractMbn`、`getModemConfig -i`、`setModemConfig -o`はLinuxで正しく動作しない可能性があります。`downloadDirectory`と`uploadDirectory`では、PC側のフォルダーを末尾が`/`になるように指定してください。

## ダウンロード

Windows x64用のビルド済みファイルは、[Releases](https://github.com/hanabi-flex/EfsTools/releases)ページにあります。.NETが含まれているため、別途インストールする必要はありません。ZIPを展開し、その中のフォルダーで実行してください。

ダウンロードしたファイルのSHA-256は、PowerShellで確認できます。表示された値が、一緒に公開している`.sha256.txt`ファイルの値と同じであることを確認してください。大文字と小文字の違いは問題ありません。

```
Get-FileHash .\EfsTools-0.15-win-x64.zip
```

プログラムにはデジタル署名がないため、初回の実行時にWindowsのSmartScreenの警告が表示されることがあります。

## ビルド

Linuxで使用する場合やプログラムを変更する場合は、ソースを取得してビルドします。

```
git clone https://github.com/hanabi-flex/EfsTools.git
cd EfsTools
dotnet publish EfsTools/EfsTools.csproj -c Release -o publish
```

`publish`フォルダーにプログラムが作成されます。`cd publish`で移動して実行してください。

自動テストは、端末がなくても実行できます。

```
dotnet run --project EfsTools.Tests
```

## 設定

プログラムと同じフォルダーにある`EfsTools.dll.config`を編集します。初期値は`COM7`なので、使用する前に`port`を自分の端末の診断ポートに変更する必要があります。ポート名は、Windowsではデバイス マネージャーの`ポート (COM と LPT)`で確認し、Linuxでは`/dev/ttyUSB0`のようなデバイス名を指定します。

| 項目 | 初期値 | 説明 |
| --- | --- | --- |
| `port` | `COM7` | 診断ポートの名前。`auto`にすると、Qualcommのポートを探して使用します。 |
| `baudrate` | `38400` | ポートの通信速度 |
| `password` | `FFFFFFFFFFFFFFFF` | 接続時に送信するパスワード |
| `spc` | `000000` | 接続時に送信するSPC（サービスプログラミングコード） |
| `hdlcSendControlChar` | `False` | コマンドの先頭にもHDLCの区切り文字（`7E`）を付けます。 |
| `ignoreUnsupportedCommands` | `True` | 端末が対応していないコマンドを無視して続行します。最近の端末はパスワードやログのコマンドを拒否することがあるため、このままにしておくことをお勧めします。ファイルの書き込みが拒否された場合は、この値に関係なくエラーとして通知します。 |

`auto`は、Qualcommのポートが見つからない場合、最初のポートを使用します。ほかのシリアルデバイスが接続されている場合や、診断ポートが複数ある場合は、ポート名を直接指定してください。

一度だけ別のポートを使うには、設定ファイルを編集せずに、コマンドに`--serialPort`を付けます。指定できる値は`port`と同じで、このオプションの指定が設定ファイルより優先されます。`extractMbn`を除くすべてのコマンドで使用できます。

```
EfsTools.exe targetInfo --serialPort COM4
```

## 使い方

```
EfsTools.exe <コマンド> [オプション]
```

このドキュメントの`EfsTools.exe`という表記は、Windowsのコマンド プロンプトで実行する場合のものです。PowerShellでは`.\EfsTools.exe`、Linuxでは`./EfsTools`と入力します。

EFSのパスは`/`で始まります。各コマンドのすべてのオプションは、`EfsTools.exe help <コマンド>`で確認できます。

### 情報

| コマンド | 説明 | 例 |
| --- | --- | --- |
| `targetInfo` | 接続した端末の情報 | `EfsTools.exe targetInfo` |
| `efsInfo` | EFSの情報 | `EfsTools.exe efsInfo` |
| `help` | コマンドのヘルプ | `EfsTools.exe help uploadDirectory` |
| `version` | プログラムのバージョン | `EfsTools.exe version` |

### ファイル

| コマンド | 説明 | 例 |
| --- | --- | --- |
| `readFile` | 端末のファイルをPCに保存 | `EfsTools.exe readFile -i /safe/test/efs -o c:\temp\efs` |
| `writeFile` | PCのファイルを端末に書き込み | `EfsTools.exe writeFile -i c:\temp\efs -o /safe/test/efs` |
| `renameFile` | ファイルの名前の変更、移動 | `EfsTools.exe renameFile -p /safe/test/efs -n /safe/test/efs2` |
| `deleteFile` | ファイルの削除 | `EfsTools.exe deleteFile -p /safe/test/efs` |
| `fixFileNames` | フォルダーとそのサブフォルダーにあるファイルの名前から改行文字を除去。フォルダー名は変更しない。改行を除いた名前のファイルがすでにある場合は、名前に改行を含む方のファイルを削除 | `EfsTools.exe fixFileNames -p /safe/test` |

`writeFile`に`-t`を付けると、通常のファイルではなくアイテムファイル（Item file）として作成します。

### フォルダー

| コマンド | 説明 | 例 |
| --- | --- | --- |
| `listDirectory` | 一覧の表示。`-r`でサブフォルダーの中身も表示 | `EfsTools.exe listDirectory -p /safe/test -r` |
| `createDirectory` | フォルダーの作成。親フォルダーも一緒に作成 | `EfsTools.exe createDirectory -p /safe/test` |
| `deleteDirectory` | フォルダーの削除。**中身もすべて削除** | `EfsTools.exe deleteDirectory -p /safe/test` |
| `downloadDirectory` | 端末のフォルダーをPCにダウンロード | `EfsTools.exe downloadDirectory -i / -o c:\backup\efs` |
| `uploadDirectory` | PCのフォルダー（`-i`）の中身を端末のフォルダー（`-o`）にアップロード | `EfsTools.exe uploadDirectory -i c:\backup\efs -o / --verify` |

`downloadDirectory`は、ファイル名の末尾にアクセス権と種類を`__アクセス権_種類`の形式で付加します。`uploadDirectory`はこの情報を読み取り、同じアクセス権と種類でアップロードします。`downloadDirectory`に`-n`を付けると、この情報を付けずに元の名前で保存します。そのため、バックアップでは`-n`を使わず、ダウンロードしたファイルの名前も変更しないでください。

`uploadDirectory`は、`-i`に指定したフォルダーそのものを端末に作成しません。`nv`フォルダーだけをアップロードするには、`-i c:\backup\efs\nv -o /nv`のように、端末側のフォルダーまで指定してください。

`uploadDirectory`のオプション：

- `-v`：フォルダーの直下にある`NvItem__00000071`のようなファイルを、NVアイテムとして書き込みます。`downloadDirectory`の`-v`は、NVアイテムをこの形式で保存します。
- `-t`：名前に種類の情報がない2048バイト以下のファイルを、アイテムファイルとして作成します。
- `--verify`：アップロードしたファイルを端末から読み直してPCのファイルと比較し、内容が一致しないファイルを通知します。アップロードの直後にモデム自身が書き換えるファイルもあるため、一致しないファイルがあっても、必ずしもアップロードに失敗したとは限りません。

### モデム設定

| コマンド | 説明 | 例 |
| --- | --- | --- |
| `getModemConfig` | 端末の設定をJSONで保存 | `EfsTools.exe getModemConfig -p items_phone.json` |
| | PCにあるEFSのフォルダーまたはMBNファイルから設定をJSONで保存 | `EfsTools.exe getModemConfig -i .\backup -p items_backup.json` |
| `setModemConfig` | JSONの設定を端末に適用。端末に存在しないEFSファイルの設定は、通知せずにスキップ | `EfsTools.exe setModemConfig -p items_phone.json` |
| | 端末に適用する代わりに、PCのフォルダーにEFSと同じ構造で出力 | `EfsTools.exe setModemConfig -p items.json -o .\efs` |
| `extractMbn` | MBNファイルの展開 | `EfsTools.exe extractMbn -i mcfg_sw.mbn -p mcfg` |

`getModemConfig`と`setModemConfig`では、`-s`でSIMを選択します。`0`（既定値）が1枚目、`1`が2枚目のSIMです。

### ログとWebDAV

| コマンド | 説明 | 例 |
| --- | --- | --- |
| `getLog` | モデムのログ（`-l`）とメッセージ（`-m`）の取得。複数指定する場合はカンマで区切る | `EfsTools.exe getLog -l IMS_MESSAGE` |
| `webDavServer` | EFSに`http://127.0.0.1:<ポート番号>/`でアクセスできるようにする | `EfsTools.exe webDavServer -p 8888` |

`getLog`は、受信した内容を画面に出力します。指定できる名前は、[LogId.cs](EfsTools/Qualcomm/QcdmCommands/Base/LogId.cs)（`-l`）と[MessageId.cs](EfsTools/Qualcomm/QcdmCommands/Base/MessageId.cs)（`-m`）にあります。`getLog`と`webDavServer`は、`Ctrl+C`を押すまで動作し続けます。

`webDavServer`は、読み取り専用で起動します。`-r 0`を付けると、書き込みもできるようになります。

## 終了コード

| コード | 意味 |
| --- | --- |
| `0` | 正常終了 |
| `1` | エラー |
| `2` | アップロードには成功したが、`--verify`で内容が一致しないファイルが見つかった |
| `3` | 診断ポートを開けなかった。端末の内容は変更されていない |

`uploadDirectory`は、一部のファイルをアップロードできなくても残りのアップロードを続け、`1`で終了します。`--verify`を付けた場合は、比較まで行ってから終了します。端末がNVアイテムを受け付けなかった場合や、比較したNVアイテムの値が異なる場合は、警告を表示するだけで、終了コードには影響しません。

Windowsで、ポートが使用中であることを示すエラー（170）が発生した場合は、0.5秒間隔で最大10秒間、ポートを開く操作を再試行し、それでも開けなければ`3`で終了します。ほかの理由で開けない場合は、すぐに`3`で終了します。ポートが`auto`で、PCにシリアルポートが1つもない場合は、`1`で終了します。

## オリジナルとの違い

オリジナルの0.14をもとに、このフォークで変更した点です。

- **大量のデータをアップロードするとファイルが壊れる問題を修正しました**。同じ接続での累計送信量が128KBの倍数を超えるたびに、その境界にまたがるコマンドが2つに分割されていました。端末がこのコマンドを拒否してもプログラムは通知しなかったため、境界ごとにファイルから最大4096バイトが欠落する可能性がありました。
- 端末がファイルの書き込みを拒否したり、一部しか書き込まなかったりした場合に、無視しないようにしました。残りの部分を続けて書き込むか、エラーとして通知します。
- `uploadDirectory`に`--verify`を追加しました。
- コマンドに`--serialPort`を付けて、診断ポートを選べるようにしました。
- 結果に応じて終了コードが変わるようにしました。以前は常に`0`でした。
- Windowsで、ポートが使用中であることを示すエラーが発生した場合に、最大10秒間、ポートを開く操作を再試行するようにしました。
- 端末が受け付けなかったNVアイテムを警告として通知するようにしました。
- .NET 10に移行し、自動テストを追加しました。

## ライセンス

[MITライセンス](License.md)で配布しています。オリジナルの著作権はJohnBelに帰属します。

Windows用ビルドに含まれる.NETとライブラリのライセンスは、[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)に記載しています。一部のMicrosoftのファイルには[Microsoft .NET Library License](licenses/DotNet-Library-LICENSE.txt)が適用され、ビルドを使用または再配布すると、この条件にも同意したことになります。

使用しているライブラリと参考にしたプロジェクト：

- [Command Line Parser](https://github.com/commandlineparser/commandline): Copyright (c) 2005 - 2015 Giacomo Stelluti Scala & Contributors
- [NWebDav](https://github.com/ramondeklein/nwebdav): Copyright (c) 2018 Ramon de Klein
- [Newtonsoft.Json](https://www.newtonsoft.com/json): Copyright (c) 2007 James Newton-King
- [ELFSharp](https://elfsharp.it/): Copyright (c) Konrad Kruczyński, Piotr Zierhoffer, Łukasz Kucharski, Bastian Eicher, Cameron, Fox, Frederik Carlier, Everett Maus
- [libopenpst](https://github.com/openpst/libopenpst): Qualcommモデムと通信するプロトコルの参考にしました。Copyright (c) Gassan Idriss

オリジナルの開発者のサイト：[JohnBel](http://johnbel.github.io/)
