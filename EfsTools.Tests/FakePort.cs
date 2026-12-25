using System.Reflection;
using RJCP.IO.Ports;

namespace EfsTools.Tests;

/// <summary>
///     A real SerialPortStream with its real buffers on top of a driver that only exists in memory. The driver takes
///     data from the write buffer the way CommOverlappedIo.DoWriteEvent does: one transfer up to the end of the array.
/// </summary>
public class FakePort : DispatchProxy
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Assembly Library = typeof(SerialPortStream).Assembly;
    private static readonly Type SerialBuffer = Library.GetType("RJCP.IO.Ports.Native.SerialBuffer", true)!;

    private static readonly Type SerialData =
        Library.GetType("RJCP.IO.Ports.Native.ISerialBufferSerialData", true)!;

    private readonly Dictionary<string, object?> _properties = [];
    private readonly ManualResetEvent _stop = new(false);

    private object _buffer = null!;
    private Func<byte[], IEnumerable<byte[]>> _device = null!;
    private object _readBuffer = null!;
    private Thread? _thread;
    private object _writeBuffer = null!;
    private object _writeLock = null!;

    /// <summary>The sizes of the transfers that the driver received.</summary>
    public List<int> Transfers { get; } = [];

    /// <summary>How long the driver keeps the data after the device already has it.</summary>
    public TimeSpan CompletionDelay { get; set; }

    /// <summary>True if the write buffer was reset while the driver still used it.</summary>
    public bool IsInterrupted { get; private set; }

    /// <summary>The errors of the next attempts to open the port. The last one can repeat.</summary>
    public Queue<Exception> OpenErrors { get; } = [];

    /// <summary>Keeps the last of <see cref="OpenErrors" /> for all later attempts.</summary>
    public bool RepeatsLastError { get; set; }

    public int OpenCount { get; private set; }

    public bool IsDisposed { get; private set; }

    /// <param name="device">Gets one transfer and returns the pieces in which the answer arrives.</param>
    public static (SerialPortStream Stream, FakePort Port) Create(Func<byte[], IEnumerable<byte[]>> device)
    {
        var native = DispatchProxy.Create(Library.GetType("RJCP.IO.Ports.Native.INativeSerial", true)!,
            typeof(FakePort));
        var port = (FakePort) native;
        port._device = device;
        var stream = new SerialPortStream();
        typeof(SerialPortStream).GetField("m_NativeSerial", Any)!.SetValue(stream, native);
        return (stream, port);
    }

    protected override object? Invoke(MethodInfo? method, object?[]? arguments)
    {
        var name = method!.Name;
        switch (name)
        {
            case "Open":
                ++OpenCount;
                if (OpenErrors.Count > 0)
                {
                    throw RepeatsLastError && OpenErrors.Count == 1 ? OpenErrors.Peek() : OpenErrors.Dequeue();
                }

                _properties["IsOpen"] = true;
                return null;
            case "Close":
            case "Dispose":
                IsDisposed |= name == "Dispose";
                Stop();
                return null;
            case "CreateSerialBuffer":
                return Activator.CreateInstance(SerialBuffer, arguments![0], arguments[1], true);
            case "StartMonitor":
                Start(arguments![0]!);
                return null;
            case "DiscardOutBuffer":
                throw new NotImplementedException(); // as on Linux
        }

        if (name.StartsWith("set_"))
        {
            _properties[name[4..]] = arguments![0];
            return null;
        }

        if (name.StartsWith("get_") && _properties.TryGetValue(name[4..], out var value))
        {
            return value;
        }

        return method.ReturnType.IsValueType && method.ReturnType != typeof(void)
            ? Activator.CreateInstance(method.ReturnType)
            : null;
    }

    private void Start(object buffer)
    {
        _buffer = buffer;
        _readBuffer = Get("ReadBuffer");
        _writeBuffer = Get("WriteBuffer");
        _writeLock = SerialBuffer.GetProperty("WriteLock")!.GetValue(buffer)!;
        _properties["IsRunning"] = true;
        _thread = new Thread(Run) { IsBackground = true };
        _thread.Start();
    }

    private void Stop()
    {
        _stop.Set();
        if (_thread != Thread.CurrentThread)
        {
            _thread?.Join();
        }

        _properties["IsOpen"] = false;
        _properties["IsRunning"] = false;
    }

    private void Run()
    {
        var hasData = (WaitHandle) Get("WriteBufferNotEmpty");
        while (WaitHandle.WaitAny([_stop, hasData]) != 0)
        {
            byte[] transfer;
            int start;
            lock (_writeLock)
            {
                start = Number(_writeBuffer, "Start");
                transfer = new byte[Number(_writeBuffer, "ReadLength")];
                Array.Copy(Bytes(_writeBuffer), start, transfer, 0, transfer.Length);
            }

            Transfers.Add(transfer.Length);
            foreach (var piece in _device(transfer))
            {
                Receive(piece);
            }

            // The driver finishes the write only now, so the answer can be there before the buffer is empty.
            if (CompletionDelay > TimeSpan.Zero)
            {
                Thread.Sleep(CompletionDelay);
            }

            lock (_writeLock)
            {
                if (Number(_writeBuffer, "Start") != start || Number(_writeBuffer, "Length") < transfer.Length)
                {
                    IsInterrupted = true;
                    return;
                }

                Call("WriteBufferConsume", transfer.Length);
                Call("TxEmptyEvent");
            }
        }
    }

    private void Receive(byte[] data)
    {
        var offset = 0;
        while (offset < data.Length)
        {
            var count = Math.Min(data.Length - offset, Number(_readBuffer, "WriteLength"));
            Array.Copy(data, offset, Bytes(_readBuffer), Number(_readBuffer, "End"), count);
            Call("ReadBufferProduce", count);
            offset += count;
        }
    }

    private object Get(string property)
    {
        return SerialData.GetProperty(property)!.GetValue(_buffer)!;
    }

    private void Call(string method, params object[] arguments)
    {
        SerialData.GetMethod(method)!.Invoke(_buffer, arguments);
    }

    private static int Number(object circularBuffer, string property)
    {
        return (int) circularBuffer.GetType().GetProperty(property)!.GetValue(circularBuffer)!;
    }

    private static byte[] Bytes(object circularBuffer)
    {
        return (byte[]) circularBuffer.GetType().GetProperty("Array")!.GetValue(circularBuffer)!;
    }
}
