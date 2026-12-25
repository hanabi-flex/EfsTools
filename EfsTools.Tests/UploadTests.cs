using System.Globalization;
using EfsTools.Items;
using EfsTools.Qualcomm;
using EfsTools.Qualcomm.QcdmCommands;
using EfsTools.Resourses;
using EfsTools.Utils;
using RJCP.IO.Ports;

namespace EfsTools.Tests;

[TestClass]
public sealed class UploadTests
{
    private const int BufferSize = 131072;

    private readonly StringWriter _output = new();
    private string _folder = null!;
    private Logger _logger = null!;
    private QcdmManager _manager = null!;
    private FakeModem _modem = null!;
    private FakePort _port = null!;

    [TestInitialize]
    public void Open()
    {
        Console.SetOut(_output);
        Strings.Culture = CultureInfo.InvariantCulture;
        _folder = Directory.CreateTempSubdirectory("EfsToolsTests").FullName;
        _logger = new Logger();
        _modem = new FakeModem();
        (var stream, _port) = FakePort.Create(_modem.Receive);
        // The shipped settings ignore rejected commands, because modems reject the ones for logs and passwords.
        _manager = new QcdmManager(new HdlcSerial(stream, 1000, false), true, _logger);
        _manager.Open();
    }

    [TestCleanup]
    public void Close()
    {
        _manager.Dispose();
        Directory.Delete(_folder, true);
    }

    [TestMethod]
    public void LibrarySplitsPacketAtTheEndOfItsBuffer()
    {
        var received = new List<int>();
        var (stream, _) = FakePort.Create(data =>
        {
            lock (received)
            {
                received.Add(data.Length);
            }

            return [];
        });
        using (stream)
        {
            stream.Open();
            for (var i = 0; i < 33; ++i)
            {
                stream.Write(new byte[4100], 0, 4100);
                stream.Flush();
            }

            SpinWait.SpinUntil(() => { lock (received) { return received.Sum() == 33 * 4100; } }, 1000);
        }

        // 31 packets fit into 131072 bytes and the 32nd leaves as two transfers.
        CollectionAssert.AreEqual(new[] { 4100, 3972, 128, 4100 }, received[30..]);
    }

    [TestMethod]
    [DataRow(141643)]
    [DataRow(BufferSize * 3)]
    public void LargeFileArrivesWhole(int size)
    {
        var data = Add("policyman/large.xml", size);
        _port.CompletionDelay = TimeSpan.FromMilliseconds(1);

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        CollectionAssert.AreEqual(data, _modem.Files["/policyman/large.xml"]);
        Assert.IsGreaterThan(BufferSize, _port.Transfers.Sum());
        Assert.IsFalse(_port.IsInterrupted);
    }

    [TestMethod]
    public void EveryPacketAlignmentArrivesWhole()
    {
        for (var i = 0; i < 40; ++i)
        {
            Add($"nv/item_{i}", 12000 + i * 37);
        }

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        Assert.AreEqual(0, Verify());
        Assert.HasCount(40, _modem.Files);
    }

    [TestMethod]
    [DataRow(QcdmEfsCommand.EfsOpen)]
    [DataRow(QcdmEfsCommand.EfsWrite)]
    [DataRow(QcdmEfsCommand.EfsClose)]
    public void RejectedFileCommandIsAnError(object command)
    {
        Add("large", 20000);
        _modem.Rejects = (current, number) => current == (QcdmEfsCommand) command && number == 1;

        Upload();

        Assert.IsTrue(_logger.HasErrors);
        StringAssert.Contains(_output.ToString(), "Error on upload file '/large'. Bad params");
    }

    [TestMethod]
    public void RejectedSyncIsNotAnError()
    {
        Add("file", 100);
        _modem.Rejects = (command, _) => command == QcdmEfsCommand.EfsSyncNoWait;

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
    }

    [TestMethod]
    public void RestOfAShortWriteIsSentAgain()
    {
        var data = Add("file", 10000);
        _modem.Stores = count => Math.Min(count, 1500);

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        CollectionAssert.AreEqual(data, _modem.Files["/file"]);
        Assert.AreEqual(8, _modem.WriteCount); // 4096 = 1500 + 1500 + 1096, twice, and 1808 = 1500 + 308
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(5000)]
    public void ImpossibleWrittenSizeIsAnError(int stored)
    {
        Add("file", 4096);
        _modem.Stores = _ => stored;

        Upload();

        Assert.IsTrue(_logger.HasErrors);
    }

    [TestMethod]
    public void EmptyFileIsCreated()
    {
        Add("empty", 0);

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        Assert.HasCount(0, _modem.Files["/empty"]);
        Assert.AreEqual(0, Verify());
    }

    [TestMethod]
    public void AnswerMayArriveInPiecesOrWithOtherData()
    {
        Add("file", 9000);
        Upload();
        _modem.Delivers = answer => [answer[..1], answer[1..(answer.Length / 2)], [.. answer[(answer.Length / 2)..], 0x7E]];

        Assert.AreEqual(0, Verify());
        Assert.IsFalse(_logger.HasErrors, _output.ToString());
    }

    [TestMethod]
    public void VerificationReportsAChangedFile()
    {
        Add("first", 5000);
        Add("second", 200);
        Upload();
        _modem.Files["/first"][4321] ^= 1;

        Assert.AreEqual(1, Verify());
        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        StringAssert.Contains(_output.ToString(),
            "File '/first' differs after upload. Expected 5000 bytes, read 5000 bytes, first difference at 4321");
        StringAssert.Contains(_output.ToString(), "Verified 2 files, 1 different");
    }

    [TestMethod]
    [DataRow(4096)]
    [DataRow(6000)]
    public void VerificationReportsAnotherSize(int size)
    {
        Add("file", 5000);
        Upload();
        var data = _modem.Files["/file"];
        Array.Resize(ref data, size);
        _modem.Files["/file"] = data;

        Assert.AreEqual(1, Verify());
    }

    [TestMethod]
    public void VerificationOfAMissingFileIsAnError()
    {
        Add("file", 10);
        Upload();
        _modem.Files.Clear();

        Assert.AreEqual(0, Verify());
        Assert.IsTrue(_logger.HasErrors);
    }

    [TestMethod]
    public void RejectedNvItemIsOnlyAWarning()
    {
        Add("NvItem__00000071", 1);
        Add("NvItem__00000562", 4);
        _modem.NvStatus = id => id == 71 ? (ushort) 5 : (ushort) 0;

        NvItemUtils.PhoneUploadNvItems(_manager, _folder, _logger);

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        StringAssert.Contains(_output.ToString(), "NV item 71 was not written. Status 5");
        Assert.HasCount(1, _modem.NvItems);
        Assert.AreEqual(0, Verify());
        StringAssert.Contains(_output.ToString(), "NV item 71 could not be read back");
        Assert.DoesNotContain("NV item 562", _output.ToString());
    }

    [TestMethod]
    [DataRow(QcdmCommand.BadCmd)]
    [DataRow(QcdmCommand.BadParm)]
    [DataRow(QcdmCommand.BadLen)]
    public void RejectedNvCommandIsOnlyAWarning(object answer)
    {
        Add("NvItem__00000071", 1);
        _modem.NvRejection = (QcdmCommand) answer;

        NvItemUtils.PhoneUploadNvItems(_manager, _folder, _logger);
        Verify();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        StringAssert.Contains(_output.ToString(), "NV item 71 was not written");
        StringAssert.Contains(_output.ToString(), "NV item 71 could not be read back");
    }

    [TestMethod]
    public void VerificationReportsAChangedNvItem()
    {
        Add("NvItem__00000071", 1);
        NvItemUtils.PhoneUploadNvItems(_manager, _folder, _logger);
        _modem.NvItems[71][0] ^= 1;

        Assert.AreEqual(0, Verify());
        StringAssert.Contains(_output.ToString(), "NV item 71 differs after upload");
    }

    [TestMethod]
    public void NamesOfDownloadedFilesTellTheKindOfFile()
    {
        var item = Add("nv/item__1FF_F", 300);
        var file = Add("nv/file__1FF_0", 300);

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        CollectionAssert.AreEqual(item, _modem.Files["/nv/item"]);
        CollectionAssert.AreEqual(file, _modem.Files["/nv/file"]);
        Assert.AreEqual(1, _modem.WriteCount); // the item is written with one EfsPut
        Assert.AreEqual(0, Verify());
        StringAssert.Contains(_output.ToString(), "Verified 2 files, 0 different");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void FailedItemFileIsAnError(bool isRejected)
    {
        Add("item__1FF_F", 10);
        _modem.Rejects = (command, _) => isRejected && command == QcdmEfsCommand.EfsPut;
        _modem.PutError = QcdmEfsErrors.PermissionDenided;

        Upload();

        Assert.IsTrue(_logger.HasErrors);
        StringAssert.Contains(_output.ToString(), "Error on upload file '/item'");
    }

    [TestMethod]
    public void VerificationRunsAfterAnUploadError()
    {
        Add("changed", 10);
        Add("refused__1FF_F", 10);
        _modem.Rejects = (command, _) => command == QcdmEfsCommand.EfsPut;
        var isFirstRead = true;
        _modem.Delivers = answer =>
        {
            if (isFirstRead && _modem.Files.TryGetValue("/changed", out var data) && data.Length == 10 &&
                _output.ToString().Contains("Verifying"))
            {
                isFirstRead = false;
                data[5] ^= 1;
            }

            return [answer];
        };

        var different = global::EfsTools.EfsTools.UploadDirectory(_manager, _folder, "/", false, true, true, _logger);

        Assert.AreEqual(1, different);
        Assert.IsTrue(_logger.HasErrors);
        Assert.AreEqual(1, Program.GetExitCode(_logger.HasErrors, different));
    }

    [TestMethod]
    public void LateAnswerToAnotherCommandIsSkipped()
    {
        for (var i = 0; i < 4; ++i)
        {
            Add($"f{i}", 300);
        }

        var commands = new List<QcdmEfsCommand>();
        _modem.Rejects = (command, _) =>
        {
            commands.Add(command);
            return false;
        };
        byte[]? late = null;
        _modem.Delivers = answer =>
        {
            var command = commands.LastOrDefault();
            if (command == QcdmEfsCommand.EfsWrite && _modem.WriteCount == 1)
            {
                late = answer;
                return [];
            }

            if (late == null || command != QcdmEfsCommand.EfsOpen)
            {
                return [answer];
            }

            // The answer to the first write arrives when the next file is opened.
            var first = late;
            late = null;
            return [first, answer];
        };

        Upload();

        StringAssert.Contains(_output.ToString(), "Error on upload file '/f0'");
        Assert.AreEqual(1, _output.ToString().Split("Error on").Length - 1, _output.ToString());
        for (var i = 1; i < 4; ++i)
        {
            Assert.HasCount(300, _modem.Files[$"/f{i}"]);
        }
    }

    [TestMethod]
    public void LateAnswerIsDroppedBeforeTheNextCommand()
    {
        _modem.NvItems[71] = [1];
        _modem.NvItems[562] = [2];
        _modem.Delivers = answer =>
        {
            Thread.Sleep(1300); // longer than the read timeout
            return [answer];
        };
        Assert.ThrowsExactly<QcdmManagerException>(() => _manager.Nv.ReadRequired(71));
        _modem.Delivers = answer => [answer];
        Thread.Sleep(600);

        Assert.AreEqual(2, _manager.Nv.ReadRequired(562)[0]);
    }

    [TestMethod]
    public void LateNvAnswerIsNotTakenForAnotherItem()
    {
        _modem.NvItems[71] = [1];
        _modem.NvItems[562] = [2];
        byte[] late = [];
        _modem.Delivers = answer =>
        {
            late = answer;
            return [];
        };
        Assert.ThrowsExactly<QcdmManagerException>(() => _manager.Nv.ReadRequired(71));
        _modem.Delivers = answer => [late, answer];

        Assert.AreEqual(2, _manager.Nv.ReadRequired(562)[0]);
    }

    [TestMethod]
    public void CommandsAreSentOnceWhileLogsArrive()
    {
        _modem.NvItems[71] = [1];
        var log = HdlcEncoder.Encode([(byte) QcdmCommand.ExtMsg, .. new byte[60]], false);
        _modem.Delivers = answer => [log, answer, log, log[..25]]; // the next command is sent inside a frame
        var isFirst = true;
        var deliver = _modem.Delivers;
        _modem.Delivers = answer =>
        {
            var pieces = deliver(answer).ToList();
            if (!isFirst)
            {
                pieces.Insert(0, log[25..]);
            }

            isFirst = false;
            return pieces;
        };
        _port.Transfers.Clear();

        for (var i = 0; i < 50; ++i)
        {
            Assert.AreEqual(1, _manager.Nv.ReadRequired(71)[0]);
            Thread.Sleep(5);
        }

        Assert.HasCount(50, _port.Transfers);
    }

    [TestMethod]
    [DataRow(new byte[] { 0x60, 0, 0 })]
    [DataRow(new byte[] { 0x60, 0x14, 0, 1, 2, 3, 4, 5, 6 })]
    public void EventReportWithoutEventsIsSkipped(byte[] frame)
    {
        _modem.NvItems[71] = [1];
        _modem.Delivers = answer => [HdlcEncoder.Encode(frame, false), answer];

        Assert.AreEqual(1, _manager.Nv.ReadRequired(71)[0]);
    }

    [TestMethod]
    public void ModemConfigContinuesAfterARejectedItem()
    {
        var items = ItemsFactory.SupportedEfsFilePaths.Select(ItemsFactory.GetEfsFileType)
            .Where(type => EfsFileAttributeUtils.Get(type)?.IsItemFile == true).Take(3).ToList();
        items.Add(ItemsFactory.GetNvItemType(ItemsFactory.SupportedNvItemIds.First()));
        _modem.Rejects = (command, number) => command == QcdmEfsCommand.EfsPut && number == 1;

        NvItemUtils.PhoneSaveItems(_manager, 0, items.ToDictionary(type => type.Name, type => Activator.CreateInstance(type)!),
            _logger, false);

        Assert.IsTrue(_logger.HasErrors);
        Assert.HasCount(2, _modem.Files);
        Assert.HasCount(1, _modem.NvItems);
    }

    [TestMethod]
    [DataRow(40, (byte) QcdmCommand.ExtMsg)]
    [DataRow(10, (byte) 0x99)]
    public void QueuedLogsDoNotFailACommand(int count, byte kind)
    {
        Add("file", 100);
        var log = HdlcEncoder.Encode([kind, .. new byte[40]], false);
        _modem.Delivers = answer => [Enumerable.Repeat(log, count).SelectMany(frame => frame).ToArray(), answer];

        Upload();

        Assert.IsFalse(_logger.HasErrors, _output.ToString());
        Assert.HasCount(100, _modem.Files["/file"]);
    }

    [TestMethod]
    public void ReadsDoNotStopWhenTheBufferIsUsedUp()
    {
        _modem.NvItems[71] = [1];
        for (var i = 0; i < 1200; ++i)
        {
            Assert.AreEqual(1, _manager.Nv.Read(71)[0]);
        }
    }

    private byte[] Add(string path, int size)
    {
        var data = new byte[size];
        new Random(size).NextBytes(data);
        if (size > 0)
        {
            data[0] |= 1;
        }

        var target = Path.Combine(_folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllBytes(target, data);
        return data;
    }

    private void Upload()
    {
        FileUtils.PhoneUploadDirectory(_manager, _folder, "/", false, _logger);
    }

    private int Verify()
    {
        return new UploadVerifier(_manager, _logger).Verify(_folder, "/", true);
    }
}
