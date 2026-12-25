using System.Buffers.Binary;
using System.Text;
using EfsTools.Qualcomm.QcdmCommands;
using EfsTools.Utils;

namespace EfsTools.Tests;

/// <summary>The part of a modem's DIAG service that an upload needs. A command split over two transfers is rejected.</summary>
internal sealed class FakeModem
{
    private const int CreateFlag = 0x40;
    private const int NvResponseSize = 133;
    private const ushort NvNotActive = 5;

    private readonly Dictionary<int, string> _open = [];
    private int _lastFile;

    public Dictionary<string, byte[]> Files { get; } = [];
    public HashSet<string> Directories { get; } = [""];
    public Dictionary<ushort, byte[]> NvItems { get; } = [];
    public int WriteCount { get; private set; }

    /// <summary>Gets an EFS command and its running number and returns true when the modem should reject it.</summary>
    public Func<QcdmEfsCommand, int, bool> Rejects { get; set; } = (_, _) => false;

    /// <summary>How many bytes of a block the modem stores.</summary>
    public Func<int, int> Stores { get; set; } = count => count;

    public QcdmEfsErrors PutError { get; set; }

    public Func<ushort, ushort> NvStatus { get; set; } = _ => 0;

    /// <summary>The answer to every NV command instead of the real one.</summary>
    public QcdmCommand? NvRejection { get; set; }

    /// <summary>Changes the encoded answer into the pieces in which it arrives.</summary>
    public Func<byte[], IEnumerable<byte[]>> Delivers { get; set; } = answer => [answer];

    private readonly Dictionary<QcdmEfsCommand, int> _counts = [];

    public IEnumerable<byte[]> Receive(byte[] transfer)
    {
        if (transfer[^1] != 0x7E)
        {
            return []; // the start of a split command
        }

        byte[] request;
        try
        {
            request = HdlcEncoder.Decode(transfer, transfer.Length);
        }
        catch (HdlcEncoderException)
        {
            return Send([(byte) QcdmCommand.BadCmd]);
        }

        return Send(Answer(request));
    }

    private IEnumerable<byte[]> Send(byte[] answer)
    {
        return Delivers(HdlcEncoder.Encode(answer, false));
    }

    private byte[] Answer(byte[] request)
    {
        switch ((QcdmCommand) request[0])
        {
            case QcdmCommand.NvWrite or QcdmCommand.NvRead when NvRejection != null:
                return [(byte) NvRejection, .. request];
            case QcdmCommand.SubsysCmd when request[1] == (byte) QcdmSubSystem.Efs:
                var command = (QcdmEfsCommand) request[2];
                var number = _counts[command] = _counts.GetValueOrDefault(command) + 1;
                return Rejects(command, number)
                    ? [(byte) QcdmCommand.BadParm, .. request]
                    : [.. request[..4], .. AnswerEfs(command, request)];
            case QcdmCommand.NvWrite:
                return WriteNv(request);
            case QcdmCommand.NvRead:
                var id = BinaryPrimitives.ReadUInt16LittleEndian(request.AsSpan(1));
                var item = new byte[NvResponseSize];
                request.AsSpan(0, 3).CopyTo(item);
                NvItems.GetValueOrDefault(id, []).CopyTo(item, 3);
                BinaryPrimitives.WriteUInt16LittleEndian(item.AsSpan(131),
                    NvItems.ContainsKey(id) ? (ushort) 0 : NvNotActive);
                return item;
            default:
                return [(byte) QcdmCommand.BadCmd, .. request];
        }
    }

    private byte[] WriteNv(byte[] request)
    {
        var id = BinaryPrimitives.ReadUInt16LittleEndian(request.AsSpan(1));
        var status = NvStatus(id);
        if (status == 0)
        {
            NvItems[id] = request[3..];
        }

        var answer = new byte[NvResponseSize];
        request.CopyTo(answer, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(answer.AsSpan(131), status);
        return answer;
    }

    private byte[] AnswerEfs(QcdmEfsCommand command, byte[] request)
    {
        switch (command)
        {
            case QcdmEfsCommand.EfsHello:
                return new byte[40];
            case QcdmEfsCommand.EfsStat:
                return Stat(Text(request, 4));
            case QcdmEfsCommand.EfsFstat:
                return Stat(_open[Number(request, 4)]);
            case QcdmEfsCommand.EfsMkdir:
                Directories.Add(Text(request, 6));
                return Numbers(0);
            case QcdmEfsCommand.EfsUnlink:
                Files.Remove(Text(request, 4));
                return Numbers(0);
            case QcdmEfsCommand.EfsOpen:
                return Open(Text(request, 12), Number(request, 4));
            case QcdmEfsCommand.EfsClose:
                return Numbers(_open.Remove(Number(request, 4)) ? 0 : (int) QcdmEfsErrors.BadFileNumber);
            case QcdmEfsCommand.EfsWrite:
                return Write(request);
            case QcdmEfsCommand.EfsRead:
                return Read(request);
            case QcdmEfsCommand.EfsPut:
                return Put(request);
            case QcdmEfsCommand.EfsSyncNoWait:
                return new byte[10];
            default:
                throw new NotSupportedException(command.ToString());
        }
    }

    private byte[] Stat(string path)
    {
        var size = Files.TryGetValue(path, out var data) ? data.Length : 0;
        var links = data != null || Directories.Contains(path) ? 1 : 0;
        return Numbers(links == 0 ? (int) QcdmEfsErrors.NoEntry : 0, 0, size, links, 0, 0, 0);
    }

    private byte[] Open(string path, int flags)
    {
        if ((flags & CreateFlag) != 0 && Directories.Contains(path[..path.LastIndexOf('/')]))
        {
            Files.TryAdd(path, []);
        }

        if (!Files.ContainsKey(path))
        {
            return Numbers(-1, (int) QcdmEfsErrors.NoEntry);
        }

        _open[++_lastFile] = path;
        return Numbers(_lastFile, 0);
    }

    private byte[] Write(byte[] request)
    {
        ++WriteCount;
        var (file, offset) = (Number(request, 4), Number(request, 8));
        if (!_open.TryGetValue(file, out var path))
        {
            return Numbers(file, offset, -1, (int) QcdmEfsErrors.BadFileNumber);
        }

        var block = request[12..];
        var stored = Stores(block.Length);
        if (stored > 0)
        {
            var data = Files[path];
            Array.Resize(ref data, Math.Max(data.Length, offset + stored));
            Array.Copy(block, 0, data, offset, Math.Min(stored, block.Length));
            Files[path] = data;
        }

        return Numbers(file, offset, stored, 0);
    }

    private byte[] Put(byte[] request)
    {
        var size = BinaryPrimitives.ReadUInt16LittleEndian(request.AsSpan(4));
        var path = Encoding.ASCII.GetString(request.AsSpan(14 + size)).TrimEnd('\0');
        if (PutError == 0)
        {
            Files[path] = request[14..(14 + size)];
        }

        return new short[] { 0, (short) PutError, (short) size }.SelectMany(BitConverter.GetBytes).ToArray();
    }

    private byte[] Read(byte[] request)
    {
        var (file, size, offset) = (Number(request, 4), Number(request, 8), Number(request, 12));
        var block = Files[_open[file]].Skip(offset).Take(size).ToArray();
        return [.. Numbers(file, offset, block.Length, 0), .. block];
    }

    private static int Number(byte[] data, int offset)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset));
    }

    private static string Text(byte[] data, int offset)
    {
        return Encoding.ASCII.GetString(data, offset, data.Length - offset - 1);
    }

    private static byte[] Numbers(params int[] values)
    {
        return values.SelectMany(BitConverter.GetBytes).ToArray();
    }
}
