# EfsTools

[한국어](README.md) | [日本語](README.ja.md) | [Русский](README.ru.md)

EfsTools is a command-line program that reads and writes the file system (EFS) of Qualcomm modems. It runs on a computer and communicates with the connected device through its diagnostic (DIAG) port.

This is a modified fork of [JohnBel/EfsTools](https://github.com/JohnBel/EfsTools). The changes are listed [below](#differences-from-the-original).

> [!WARNING]
> The EFS holds device-specific settings that the device needs for cellular communication. A wrong change can leave the device without cellular service. Before you write or delete anything, make a backup with `downloadDirectory`. Only change files whose purpose you understand.

## Features

- Show information about the connected device and its EFS
- Read, write, rename and delete files in the EFS
- Create, delete and list directories in the EFS
- Download whole directories to the computer or upload them to the device
- Save modem settings as JSON and apply them
- Extract MBN (modem configuration) files
- Receive logs and messages from the modem
- Access the EFS via WebDAV

## Requirements

- A version of Windows or Linux [supported by .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). You only need it to build from source. If you only want to run an already built program on another computer, the runtime is enough. The [Windows build available for download](#download) includes .NET, so it needs neither.
- A Qualcomm device with its diagnostic port enabled. Windows also needs the Qualcomm USB driver.
- On Linux, the serial port library `libnserial.so.1`. It is not included with the program. Install it separately, following the [SerialPortStream](https://github.com/jcurl/SerialPortStream) instructions.

The changes made in this fork have not been tested on Linux. Some code inherited from the original builds computer paths in the Windows style (`\`), so `extractMbn`, `getModemConfig -i` and `setModemConfig -o` may not work correctly on Linux. When you use `downloadDirectory` or `uploadDirectory` on Linux, end the path of the directory on the computer with `/`.

## Download

A build for Windows x64 is available on the [Releases](https://github.com/hanabi-flex/EfsTools/releases) page. It includes .NET, so you do not have to install it separately. Extract the ZIP file and run the program from the extracted folder.

You can check the SHA-256 hash of the downloaded file in PowerShell. It must match the value in the `.sha256.txt` file published with it. Letter case does not matter.

```
Get-FileHash .\EfsTools-0.15-win-x64.zip
```

The program is not digitally signed, so Windows may show a SmartScreen warning when you run it for the first time.

## Build

To use the program on Linux or to modify it, get the source and build it.

```
git clone https://github.com/hanabi-flex/EfsTools.git
cd EfsTools
dotnet publish EfsTools/EfsTools.csproj -c Release -o publish
```

The program is created in the `publish` directory. Change to it with `cd publish` and run the program there.

The automated tests run without a device.

```
dotnet run --project EfsTools.Tests
```

## Configuration

Edit `EfsTools.dll.config` in the same directory as the program. The default port is `COM7`, so set `port` to the diagnostic port of your device before you use the program. On Windows, you can find the port name in Device Manager under `Ports (COM & LPT)`. On Linux, enter a device name such as `/dev/ttyUSB0`.

| Setting | Default | Description |
| --- | --- | --- |
| `port` | `COM7` | Name of the diagnostic port. With `auto`, the program looks for a Qualcomm port and uses it. |
| `baudrate` | `38400` | Baud rate of the port |
| `password` | `FFFFFFFFFFFFFFFF` | Password sent when connecting |
| `spc` | `000000` | SPC (service programming code) sent when connecting |
| `hdlcSendControlChar` | `False` | If `True`, the HDLC delimiter (`7E`) is also sent at the start of each command. |
| `ignoreUnsupportedCommands` | `True` | If `True`, commands that the device does not support are skipped. Recent devices may reject the password or log commands, so it is best to leave this set to `True`. A rejected file write is always reported as an error, regardless of this setting. |

If `auto` finds no Qualcomm port, the program uses the first serial port it finds. If other serial devices are connected or there is more than one diagnostic port, enter the port name yourself.

To use a different port just once, add `--serialPort` to the command instead of editing the configuration file. It takes the same values as `port` and overrides the `port` setting in the configuration file. It works with every command except `extractMbn`.

```
EfsTools.exe targetInfo --serialPort COM4
```

## Usage

```
EfsTools.exe <command> [options]
```

In this document, `EfsTools.exe` is written as you would type it in the Windows Command Prompt. In PowerShell, type `.\EfsTools.exe`. On Linux, type `./EfsTools`.

EFS paths start with `/`. To see all options of a command, run `EfsTools.exe help <command>`.

### Information

| Command | Description | Example |
| --- | --- | --- |
| `targetInfo` | Show information about the connected device | `EfsTools.exe targetInfo` |
| `efsInfo` | Show information about the EFS | `EfsTools.exe efsInfo` |
| `help` | Show help for a command | `EfsTools.exe help uploadDirectory` |
| `version` | Show the program version | `EfsTools.exe version` |

### Files

| Command | Description | Example |
| --- | --- | --- |
| `readFile` | Save a file from the device to the computer | `EfsTools.exe readFile -i /safe/test/efs -o c:\temp\efs` |
| `writeFile` | Write a file from the computer to the device | `EfsTools.exe writeFile -i c:\temp\efs -o /safe/test/efs` |
| `renameFile` | Rename or move a file | `EfsTools.exe renameFile -p /safe/test/efs -n /safe/test/efs2` |
| `deleteFile` | Delete a file | `EfsTools.exe deleteFile -p /safe/test/efs` |
| `fixFileNames` | Remove line break characters from the names of files in a directory and its subdirectories. Directory names are not changed. If a file with the resulting name already exists, the file with the line break in its name is deleted | `EfsTools.exe fixFileNames -p /safe/test` |

With `-t`, `writeFile` creates an item file instead of a regular file.

### Directories

| Command | Description | Example |
| --- | --- | --- |
| `listDirectory` | List a directory. `-r` includes the contents of subdirectories | `EfsTools.exe listDirectory -p /safe/test -r` |
| `createDirectory` | Create a directory, including any missing parent directories | `EfsTools.exe createDirectory -p /safe/test` |
| `deleteDirectory` | Delete a directory **and everything in it** | `EfsTools.exe deleteDirectory -p /safe/test` |
| `downloadDirectory` | Download a directory from the device to the computer | `EfsTools.exe downloadDirectory -i / -o c:\backup\efs` |
| `uploadDirectory` | Upload the contents of a directory on the computer (`-i`) to a directory on the device (`-o`) | `EfsTools.exe uploadDirectory -i c:\backup\efs -o / --verify` |

`downloadDirectory` appends the permissions and type of each file to its name, in the form `__permissions_type`. `uploadDirectory` reads this information and uploads the file with the same permissions and type. With `downloadDirectory -n`, files are saved under their original names without this information. For a backup, do not use `-n`, and do not rename the downloaded files.

`uploadDirectory` does not create the `-i` directory itself on the device. To upload only the `nv` directory, include the directory in the device path as well, for example `-i c:\backup\efs\nv -o /nv`.

Options of `uploadDirectory`:

- `-v`: Writes files such as `NvItem__00000071`, located directly in the `-i` directory, as NV items. The `-v` option of `downloadDirectory` saves NV items in this format.
- `-t`: Creates item files from files of 2048 bytes or less whose names do not include a type.
- `--verify`: Reads the uploaded files back from the device, compares them with the files on the computer and reports any whose contents do not match. The modem itself changes some files right away, so a mismatch does not always mean that the upload went wrong.

### Modem configuration

| Command | Description | Example |
| --- | --- | --- |
| `getModemConfig` | Save the settings of the device as JSON | `EfsTools.exe getModemConfig -p items_phone.json` |
| | Save the settings from an EFS directory or MBN file on the computer as JSON | `EfsTools.exe getModemConfig -i .\backup -p items_backup.json` |
| `setModemConfig` | Apply the settings in a JSON file to the device. Settings for EFS files that do not exist on the device are skipped without notice | `EfsTools.exe setModemConfig -p items_phone.json` |
| | Write the settings to a directory on the computer, in the EFS directory structure, instead of to the device | `EfsTools.exe setModemConfig -p items.json -o .\efs` |
| `extractMbn` | Extract an MBN file | `EfsTools.exe extractMbn -i mcfg_sw.mbn -p mcfg` |

For `getModemConfig` and `setModemConfig`, `-s` selects the SIM. `0` (the default) is the first SIM and `1` is the second.

### Logs and WebDAV

| Command | Description | Example |
| --- | --- | --- |
| `getLog` | Receive logs (`-l`) and messages (`-m`) from the modem. Separate multiple names with commas | `EfsTools.exe getLog -l IMS_MESSAGE` |
| `webDavServer` | Serve the EFS at `http://127.0.0.1:<port>/` | `EfsTools.exe webDavServer -p 8888` |

`getLog` prints what it receives to the screen. The available names are in [LogId.cs](EfsTools/Qualcomm/QcdmCommands/Base/LogId.cs) (`-l`) and [MessageId.cs](EfsTools/Qualcomm/QcdmCommands/Base/MessageId.cs) (`-m`). `getLog` and `webDavServer` run until you press `Ctrl+C`.

`webDavServer` is read-only by default. Add `-r 0` to allow writing as well.

## Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | Error |
| `2` | The upload succeeded, but `--verify` found files whose contents do not match |
| `3` | The diagnostic port could not be opened. Nothing on the device was changed |

If some files cannot be uploaded, `uploadDirectory` continues with the rest and exits with `1`. With `--verify`, it also finishes the comparison before it exits. If the device does not accept an NV item, or the value read back is different, the program only shows a warning. This does not affect the exit code.

If Windows reports that the port is in use (error 170), the program tries to open it again every 0.5 seconds for up to 10 seconds. If it still cannot open the port, it exits with `3`. If the port cannot be opened for any other reason, it exits with `3` immediately. If the port is set to `auto` and the computer has no serial ports at all, the exit code is `1`.

## Differences from the original

This fork is based on version 0.14 of the original and makes these changes:

- **Fixed file corruption in large uploads.** Each time the data sent over one connection crossed a 128 KB boundary, the command at that boundary was split in two. If the device rejected this command, the program did not report it, and up to 4096 bytes could be missing from the file at each boundary.
- If the device rejects a file write or writes only part of the data, this is no longer ignored. The program either writes the remaining data or reports an error.
- Added `--verify` to `uploadDirectory`.
- Added `--serialPort` to select the diagnostic port on the command line.
- The exit code now depends on the result. It used to be `0` in every case.
- If Windows reports that the port is in use, the program keeps trying to open it for up to 10 seconds.
- NV items that the device does not accept are reported as warnings.
- Moved to .NET 10 and added automated tests.

## License

EfsTools is distributed under the [MIT License](License.md). JohnBel holds the copyright to the original.

The licenses of .NET and the libraries included in the Windows build are in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). Some Microsoft files are covered by the [Microsoft .NET Library License](licenses/DotNet-Library-LICENSE.txt). By using or redistributing the build, you also agree to its terms.

Libraries and reference projects:

- [Command Line Parser](https://github.com/commandlineparser/commandline): Copyright (c) 2005 - 2015 Giacomo Stelluti Scala & Contributors
- [NWebDav](https://github.com/ramondeklein/nwebdav): Copyright (c) 2018 Ramon de Klein
- [Newtonsoft.Json](https://www.newtonsoft.com/json): Copyright (c) 2007 James Newton-King
- [ELFSharp](https://elfsharp.it/): Copyright (c) Konrad Kruczyński, Piotr Zierhoffer, Łukasz Kucharski, Bastian Eicher, Cameron, Fox, Frederik Carlier, Everett Maus
- [libopenpst](https://github.com/openpst/libopenpst): Used as a reference for the protocol that Qualcomm modems use. Copyright (c) Gassan Idriss

Website of the original developer: [JohnBel](http://johnbel.github.io/)
