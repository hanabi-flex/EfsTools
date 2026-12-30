# EfsTools. Консольная программа для доступа к файловой системе EFS модемов Qualcomm

[한국어](README.md) | [English](README.en.md) | [日本語](README.ja.md)

Программа позволяет:
- Получить информацию о подключенном устройстве
- Получить информацию о параметрах файловой сиситемы EFS
- Прочитать файл из устройства в компьютер
- Записать файл из компьютера в устройство
- Удалить файл с устройства
- Переименовать (переместить) файл на устройстве
- Создать каталог в устройстве
- Удалить каталог на устройстве
- Получить список файлов и каталогов 
- Загрузить каталог из устройства на компьютер
- Загрузить каталог с компьютера на утройство.

## Системные требования

- Windows или Linux, [поддерживаемые DotNet 10.0](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md)
- [DotNet 10.0](https://dotnet.microsoft.com/download/dotnet/10.0).

## Установка
Необходимо скачать архив релиза с [сайта разработчика](http://johnbel.github.io/). Затем распаковать его.

## Конфигурация
Настройки программы хранятся в файле EfsTools.exe.config. Перед началом работы необходимо указать имя COM-порта (параметр ***port***) и его скорость (***baudrate***).

Параметр командной строки ***--serialPort*** задаёт COM-порт для одного запуска вместо указанного в файле конфигурации. Он доступен во всех командах, кроме extractMbn.

Пример: EfsTools.exe targetInfo --serialPort COM4

## Параметры командной строки

EfsTools.exe <команда> [параметры команды]

### Список команд
  
***targetInfo***
Получение информации о подключенном устройстве.

Пример: EfsTools.exe targetInfo

***efsInfo***
Получение информации о файловой системе EFS в устройстве

Пример: EfsTools.exe efsInfo

***readFile***
Чтение файла с утройства на компьютер

Пример: EfsTools.exe readFile -i /safe/test/efs -o c:\temp\efs

***writeFile***
Запись файла с компьютера на утройство

Пример: EfsTools.exe writeFile -i c:\temp\efs -o /safe/test/efs

***renameFile***
Переименовать файл на устройстве

Пример: EfsTools.exe renameFile -p /safe/test/efs -n /safe/test/efs2


***deleteFile***
Удалить файл на устройстве

Пример: EfsTools.exe deleteFile -p /safe/test/efs

***createDirectory***
Создать каталог на устройстве

Пример: EfsTools.exe createDirectory -p /safe/test/efs


***deleteDirectory***
Удалить каталог на устройстве

Пример: EfsTools.exe deleteDirectory -p /safe/test/efs


***listDirectory***
Получить список файлов и каталогов 

Пример: EfsTools.exe listDirectory -p /safe/test/efs -r

***downloadDirectory***
Загрузить каталог с устройства на компьютер

Пример: EfsTools.exe downloadDirectory -i / -o c:\backup\efs


***uploadDirectory***
Загрузить каталог c компьютера на устройство

Пример: EfsTools.exe uploadDirectory -i c:\backup\efs -o /

С параметром ***--verify*** выгруженные файлы читаются с устройства и сравниваются с исходными. Отличающиеся файлы выводятся в список. Некоторые файлы модем сразу изменяет сам.


***getModemConfig***
Сгенерировать конфигурацию модема используя устройство или каталог (параметр -i) с EFS-структурой

Пример: EfsTools.exe getModemConfig -i .\backup -p .\items_backup.json 
EfsTools.exe getModemConfig -p .\items_phone.json 


***setModemConfig***
Установить конфигурацию модема в устройстве или сгененировать EFS-структуру в каталоге (параметр -o)

Пример: EfsTools.exe setModemConfig -p .\items.json -o .\efs
EfsTools.exe setModemConfig -p .\items_for_phone.json


***extractMbn***
Распаковать содержимое MBN (Modem configuration BiNary) файла в указанную директорию
Пример: EfsTools.exe extractMbn -i mcfg_sw.mbn -p mcfg

***getLog***
Начать захват логов и сообщений модема

Пример: EfsTools.exe getLog -l IMS_MESSAGE

***webDavServer***
Запуск WebDAV сервера

Пример: EfsTools.exe webDavServer  -p 8888 -r 1
  
  
***help***
Показать справку о команде

Пример: EfsTools.exe help createDirectory

***version***
Отобразить версию программы

Пример: EfsTools.exe version

## Код завершения

- 0 - команда выполнена
- 1 - ошибка
- 2 - файлы выгружены, но при проверке (***--verify***) найдены отличия
- 3 - не удалось открыть COM-порт, данные на устройстве не изменены

После ошибки выгрузки остальные файлы всё равно выгружаются и проверяются, код завершения остаётся равным 1.

Элементы NV, которые устройство не приняло, выводятся как предупреждения и не влияют на код завершения.

## Лицензии
Данная программное обеспечение распространяется по лицензии [MIT](/License.md)

Программа использует библиотеку [Commandline](https://github.com/commandlineparser/commandline) Copyright (c) 2005 - 2015 Giacomo Stelluti Scala & Contributors

Программа использует библиотеку [NWebDav](https://github.com/ramondeklein/nwebdav) Copyright (c) 2018 Ramon de Klein

Программа использует библиотеку [Newtonsoft.Json](https://www.newtonsoft.com/json) Copyright (c) 2007 James Newton-King

Программа использует библиотеку [ELFSharp] (http://elfsharp.hellsgate.pl) Copyright (c) Konrad Kruczyński, iotr Zierhoffer, Łukasz Kucharski, Bastian Eicher, Cameron, Fox, Frederik Carlier, Everett Maus

Протокол работы с модемами Qualcomm был прочитан в проекте [libopenpst](https://github.com/openpst/libopenpst) Copyright (c) Gassan Idriss

## Сайт
[JohnBel](http://johnbel.github.io/)
