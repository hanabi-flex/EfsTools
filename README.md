# EfsTools

[English](README.en.md) | [日本語](README.ja.md) | [Русский](README.ru.md)

Qualcomm 모뎀의 파일 시스템(EFS)을 읽고 쓰는 명령줄 프로그램입니다. 컴퓨터에서 실행하며, 연결된 기기와 진단(DIAG) 포트로 통신합니다.

[JohnBel/EfsTools](https://github.com/JohnBel/EfsTools)를 포크해 고친 버전입니다. 원본과 다른 점은 [아래](#원본과-다른-점)에 있습니다.

> [!WARNING]
> EFS에는 통신에 필요한 기기 고유의 설정이 들어 있습니다. 잘못 바꾸면 통신이 되지 않을 수 있습니다. 쓰거나 지우기 전에 `downloadDirectory`로 백업하고, 바꾸는 파일의 의미를 아는 경우에만 사용하세요.

## 할 수 있는 일

- 연결된 기기와 EFS의 정보 보기
- EFS의 파일 읽기, 쓰기, 이름 바꾸기, 지우기
- EFS의 폴더 만들기, 지우기, 목록 보기
- 폴더를 통째로 컴퓨터에 내려받거나 기기에 올리기
- 모뎀 설정을 JSON으로 저장하고 적용하기
- MBN(모뎀 설정) 파일 풀기
- 모뎀의 로그와 메시지 받기
- EFS를 WebDAV로 열기

## 필요한 것

- [.NET 10을 지원하는](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md) Windows 또는 Linux
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). 소스를 직접 빌드할 때만 필요합니다. 빌드한 프로그램을 다른 컴퓨터에서 실행만 할 때는 런타임이면 됩니다. [내려받은 Windows용 빌드](#내려받기)에는 .NET이 들어 있어 둘 다 필요 없습니다.
- 진단 포트가 열린 Qualcomm 기기. Windows에서는 Qualcomm USB 드라이버도 필요합니다.
- Linux에서는 직렬 포트 라이브러리 `libnserial.so.1`. 프로그램에 들어 있지 않으므로 [SerialPortStream](https://github.com/jcurl/SerialPortStream)의 안내에 따라 따로 설치합니다.

포크에서 고친 내용은 Linux에서 시험하지 않았습니다. 원본부터 컴퓨터의 경로를 Windows 방식(`\`)으로 만드는 곳이 있어 `extractMbn`, `getModemConfig -i`, `setModemConfig -o`는 Linux에서 제대로 작동하지 않을 수 있습니다. `downloadDirectory`와 `uploadDirectory`에는 컴퓨터의 폴더를 `/`로 끝나게 적으세요.

## 내려받기

Windows x64용으로 빌드한 파일은 [Releases](https://github.com/hanabi-flex/EfsTools/releases) 페이지에 있습니다. .NET이 들어 있어 따로 설치하지 않아도 됩니다. ZIP의 압축을 풀고 그 안의 폴더에서 실행하세요.

PowerShell에서 받은 파일의 SHA-256을 확인할 수 있습니다. 나온 값이 함께 올린 `.sha256.txt` 파일의 값과 같아야 합니다. 대소문자는 달라도 됩니다.

```
Get-FileHash .\EfsTools-0.15-win-x64.zip
```

프로그램에 디지털 서명이 없어 처음 실행할 때 Windows의 SmartScreen 경고가 나올 수 있습니다.

## 빌드

Linux에서 쓰거나 프로그램을 고치려면 소스를 받아 빌드합니다.

```
git clone https://github.com/hanabi-flex/EfsTools.git
cd EfsTools
dotnet publish EfsTools/EfsTools.csproj -c Release -o publish
```

`publish` 폴더에 프로그램이 만들어집니다. `cd publish`로 이동해 실행하세요.

자동 시험은 기기 없이 실행됩니다.

```
dotnet run --project EfsTools.Tests
```

## 설정

프로그램과 같은 폴더의 `EfsTools.dll.config`를 고칩니다. 처음 값은 `COM7`이므로 사용하기 전에 `port`를 내 기기의 진단 포트로 바꿔야 합니다. 포트의 이름은 Windows에서는 장치 관리자의 `포트(COM & LPT)`에서 확인하고, Linux에서는 `/dev/ttyUSB0` 같은 장치 이름을 적습니다.

| 항목 | 처음 값 | 설명 |
| --- | --- | --- |
| `port` | `COM7` | 진단 포트의 이름. `auto`로 하면 Qualcomm 포트를 찾아 씁니다. |
| `baudrate` | `38400` | 포트의 속도 |
| `password` | `FFFFFFFFFFFFFFFF` | 연결할 때 보내는 비밀번호 |
| `spc` | `000000` | 연결할 때 보내는 SPC(서비스 프로그래밍 코드) |
| `hdlcSendControlChar` | `False` | 명령의 앞에도 HDLC 구분 문자(`7E`)를 붙입니다. |
| `ignoreUnsupportedCommands` | `True` | 기기가 지원하지 않는 명령을 넘어갑니다. 요즘 기기는 비밀번호나 로그 명령을 거부하기도 하므로 그대로 두는 것이 좋습니다. 파일 쓰기가 거부되면 이 값과 관계없이 오류로 알립니다. |

`auto`는 Qualcomm 포트를 찾지 못하면 첫 번째 포트를 씁니다. 다른 직렬 장치가 연결되어 있거나 진단 포트가 여러 개이면 포트의 이름을 직접 적으세요.

한 번만 다른 포트를 쓰려면 설정 파일을 고치지 않고 명령에 `--serialPort`를 붙입니다. `port`와 같은 값을 적으며, 이 옵션이 설정 파일보다 먼저입니다. `extractMbn`을 뺀 모든 명령에 쓸 수 있습니다.

```
EfsTools.exe targetInfo --serialPort COM4
```

## 사용법

```
EfsTools.exe <명령> [옵션]
```

이 문서의 `EfsTools.exe`는 Windows의 명령 프롬프트 기준입니다. PowerShell에서는 `.\EfsTools.exe`, Linux에서는 `./EfsTools`로 적습니다.

EFS의 경로는 `/`로 시작합니다. 명령의 모든 옵션은 `EfsTools.exe help <명령>`으로 볼 수 있습니다.

### 정보

| 명령 | 설명 | 예 |
| --- | --- | --- |
| `targetInfo` | 연결된 기기의 정보 | `EfsTools.exe targetInfo` |
| `efsInfo` | EFS의 정보 | `EfsTools.exe efsInfo` |
| `help` | 명령의 도움말 | `EfsTools.exe help uploadDirectory` |
| `version` | 프로그램의 버전 | `EfsTools.exe version` |

### 파일

| 명령 | 설명 | 예 |
| --- | --- | --- |
| `readFile` | 기기의 파일을 컴퓨터에 저장 | `EfsTools.exe readFile -i /safe/test/efs -o c:\temp\efs` |
| `writeFile` | 컴퓨터의 파일을 기기에 쓰기 | `EfsTools.exe writeFile -i c:\temp\efs -o /safe/test/efs` |
| `renameFile` | 파일 이름 바꾸기, 옮기기 | `EfsTools.exe renameFile -p /safe/test/efs -n /safe/test/efs2` |
| `deleteFile` | 파일 지우기 | `EfsTools.exe deleteFile -p /safe/test/efs` |
| `fixFileNames` | 폴더와 하위 폴더에 있는 파일의 이름에서 줄바꿈 문자를 없앰. 폴더 이름은 바꾸지 않음. 같은 이름의 파일이 이미 있으면 줄바꿈이 든 쪽을 지움 | `EfsTools.exe fixFileNames -p /safe/test` |

`writeFile`에 `-t`를 붙이면 일반 파일이 아니라 아이템 파일(Item file)로 만듭니다.

### 폴더

| 명령 | 설명 | 예 |
| --- | --- | --- |
| `listDirectory` | 목록 보기. `-r`은 하위 폴더까지 | `EfsTools.exe listDirectory -p /safe/test -r` |
| `createDirectory` | 폴더 만들기. 상위 폴더도 함께 만듦 | `EfsTools.exe createDirectory -p /safe/test` |
| `deleteDirectory` | 폴더 지우기. **안에 든 것도 모두 지움** | `EfsTools.exe deleteDirectory -p /safe/test` |
| `downloadDirectory` | 기기의 폴더를 컴퓨터에 내려받기 | `EfsTools.exe downloadDirectory -i / -o c:\backup\efs` |
| `uploadDirectory` | 컴퓨터의 폴더(`-i`)에 든 것을 기기의 폴더(`-o`)에 올리기 | `EfsTools.exe uploadDirectory -i c:\backup\efs -o / --verify` |

`downloadDirectory`는 파일 이름 뒤에 권한과 종류를 `__권한_종류` 형식으로 붙입니다. `uploadDirectory`는 이 정보를 읽어 같은 권한과 종류로 올립니다. `-n`을 붙이면 이 정보 없이 원래 이름으로 저장하므로, 백업할 때는 `-n`을 쓰지 말고 내려받은 파일의 이름도 바꾸지 마세요.

`uploadDirectory`는 `-i` 폴더의 이름을 기기에 만들지 않습니다. `nv` 폴더만 올리려면 `-i c:\backup\efs\nv -o /nv`처럼 기기의 폴더까지 적으세요.

`uploadDirectory`의 옵션:

- `-v`: 폴더 바로 아래에 있는 `NvItem__00000071` 같은 파일을 NV 항목으로 씁니다. `downloadDirectory`의 `-v`는 NV 항목을 이 형식으로 저장합니다.
- `-t`: 이름에 종류가 없는 2048바이트 이하의 파일을 아이템 파일로 만듭니다.
- `--verify`: 올린 파일을 기기에서 다시 읽어 컴퓨터의 파일과 비교하고, 내용이 일치하지 않는 파일을 알립니다. 모뎀이 곧바로 스스로 바꾸는 파일도 있으므로, 일치하지 않는다고 해서 모두 업로드가 잘못된 것은 아닙니다.

### 모뎀 설정

| 명령 | 설명 | 예 |
| --- | --- | --- |
| `getModemConfig` | 기기의 설정을 JSON으로 저장 | `EfsTools.exe getModemConfig -p items_phone.json` |
| | 컴퓨터에 있는 EFS 폴더나 MBN 파일에서 저장 | `EfsTools.exe getModemConfig -i .\backup -p items_backup.json` |
| `setModemConfig` | JSON의 설정을 기기에 적용. 기기에 없는 EFS 파일의 설정은 알리지 않고 건너뜀 | `EfsTools.exe setModemConfig -p items_phone.json` |
| | 기기 대신 컴퓨터의 폴더에 EFS 구조로 만들기 | `EfsTools.exe setModemConfig -p items.json -o .\efs` |
| `extractMbn` | MBN 파일 풀기 | `EfsTools.exe extractMbn -i mcfg_sw.mbn -p mcfg` |

`getModemConfig`와 `setModemConfig`는 `-s`로 SIM을 고릅니다. `0`(기본값)이 첫 번째, `1`이 두 번째 SIM입니다.

### 로그와 WebDAV

| 명령 | 설명 | 예 |
| --- | --- | --- |
| `getLog` | 모뎀의 로그(`-l`)와 메시지(`-m`) 받기. 여러 개는 쉼표로 나눔 | `EfsTools.exe getLog -l IMS_MESSAGE` |
| `webDavServer` | EFS를 `http://127.0.0.1:<포트>/`로 열기 | `EfsTools.exe webDavServer -p 8888` |

`getLog`는 받은 내용을 화면에 출력합니다. 고를 수 있는 이름은 [LogId.cs](EfsTools/Qualcomm/QcdmCommands/Base/LogId.cs)(`-l`)와 [MessageId.cs](EfsTools/Qualcomm/QcdmCommands/Base/MessageId.cs)(`-m`)에 있습니다. `getLog`와 `webDavServer`는 `Ctrl+C`를 누를 때까지 실행됩니다.

`webDavServer`는 읽기 전용으로 열립니다. `-r 0`을 붙이면 쓰기도 할 수 있습니다.

## 종료 코드

| 코드 | 뜻 |
| --- | --- |
| `0` | 정상 |
| `1` | 오류 |
| `2` | 올리는 데는 성공했지만 `--verify`에서 내용이 일치하지 않는 파일이 있음 |
| `3` | 진단 포트를 열지 못함. 기기의 내용은 바뀌지 않음 |

`uploadDirectory`는 일부 파일을 올리지 못해도 나머지를 계속 올리고 `1`로 끝납니다. `--verify`를 붙였으면 비교까지 마친 뒤 끝납니다. NV 항목을 기기가 받지 않았거나 비교한 값이 다르면 경고로만 알리며, 종료 코드에 영향을 주지 않습니다.

Windows에서 포트가 사용 중이라는 오류(170)가 나면 0.5초 간격으로 최대 10초 동안 다시 열어 보고, 끝내 열지 못하면 `3`으로 끝납니다. 다른 이유로 열지 못하면 바로 `3`으로 끝납니다. 포트가 `auto`인데 컴퓨터에 직렬 포트가 하나도 없으면 `1`입니다.

## 원본과 다른 점

원본 0.14를 바탕으로 이 포크에서 바꾼 것입니다.

- **큰 업로드에서 파일이 깨지는 문제를 고쳤습니다.** 한 번 연결해 보낸 데이터가 128KB를 넘을 때마다 그 경계에 걸린 명령이 둘로 쪼개졌습니다. 기기가 이 명령을 거부해도 프로그램이 알리지 않아, 경계마다 파일에서 최대 4096바이트가 빠질 수 있었습니다.
- 기기가 파일 쓰기를 거부하거나 일부만 쓰면 넘어가지 않습니다. 남은 부분을 이어서 쓰거나 오류로 알립니다.
- `uploadDirectory`에 `--verify`를 넣었습니다.
- 명령에 `--serialPort`를 붙여 진단 포트를 고를 수 있습니다.
- 결과에 따라 종료 코드가 달라집니다. 전에는 언제나 `0`이었습니다.
- Windows에서 포트가 사용 중이라는 오류가 나면 최대 10초 동안 다시 엽니다.
- 기기가 받지 않은 NV 항목을 경고로 알립니다.
- .NET 10으로 옮기고 자동 시험을 넣었습니다.

## 라이선스

[MIT 라이선스](License.md)로 배포합니다. 원본의 저작권은 JohnBel에게 있습니다.

Windows용 빌드에 들어 있는 .NET과 라이브러리의 라이선스는 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)에 있습니다. 일부 Microsoft 파일에는 [Microsoft .NET Library License](licenses/DotNet-Library-LICENSE.txt)가 적용되며, 빌드를 쓰거나 다시 배포하면 이 조건에도 동의하는 것입니다.

사용한 라이브러리와 참고한 프로젝트:

- [Command Line Parser](https://github.com/commandlineparser/commandline): Copyright (c) 2005 - 2015 Giacomo Stelluti Scala & Contributors
- [NWebDav](https://github.com/ramondeklein/nwebdav): Copyright (c) 2018 Ramon de Klein
- [Newtonsoft.Json](https://www.newtonsoft.com/json): Copyright (c) 2007 James Newton-King
- [ELFSharp](https://elfsharp.it/): Copyright (c) Konrad Kruczyński, Piotr Zierhoffer, Łukasz Kucharski, Bastian Eicher, Cameron, Fox, Frederik Carlier, Everett Maus
- [libopenpst](https://github.com/openpst/libopenpst): Qualcomm 모뎀과 통신하는 프로토콜을 참고했습니다. Copyright (c) Gassan Idriss

원본 개발자의 사이트: [JohnBel](http://johnbel.github.io/)
