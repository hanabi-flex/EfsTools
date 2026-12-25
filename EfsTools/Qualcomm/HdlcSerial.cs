using System;
using System.Reflection;
using EfsTools.Utils;
using RJCP.IO.Ports;

namespace EfsTools.Qualcomm
{
    internal class HdlcSerial : IDisposable
    {
        private const byte FrameFlag = 0x7E;

        private static readonly FieldInfo PortBuffer = typeof(SerialPortStream).GetField("m_Buffer",
            BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly MethodInfo PurgeWriteBuffer = typeof(SerialPortStream).Assembly
            .GetType("RJCP.IO.Ports.Native.ISerialBufferSerialData")?.GetMethod("Purge");

        private readonly SerialPortStream _port;

        private readonly byte[] _readBuffer = new byte[1048576];

        private readonly bool _sendControlChar;

        private int _readCount;
        private int _writePosition;

        public HdlcSerial(string port, int baudrate, int timeout, bool sendControlChar)
            : this(new SerialPortStream(port, baudrate), timeout, sendControlChar)
        {
        }

        internal HdlcSerial(SerialPortStream port, int timeout, bool sendControlChar)
        {
            _port = port;
            _port.ReadTimeout = timeout;
            _port.WriteTimeout = timeout;
            _port.ReadBufferSize = _readBuffer.Length;
            _sendControlChar = sendControlChar;
        }

        public bool IsOpen => _port.IsOpen;
        public string PortName => _port.PortName;

        public bool SendControlChar => _sendControlChar;

        public void Dispose()
        {
            _port?.Dispose();
        }

        public void Open()
        {
            _port.Open();
            _readCount = 0;
            _writePosition = 0;
        }

        public void Close()
        {
            _port.Close();
        }

        private void WriteRaw(byte[] data)
        {
            // SerialPortStream hands its circular buffer to the driver only up to the end of the array.
            // A packet that crosses the end leaves as two transfers and the modem rejects it,
            // so start again from the beginning of the buffer once everything before it has been sent.
            if (_writePosition + data.Length > _port.WriteBufferSize)
            {
                _port.Flush();
                RewindWriteBuffer();
                _writePosition = 0;
            }

            _port.Write(data, 0, data.Length);
            _writePosition += data.Length;
        }

        /// <summary>
        ///     Moves the empty write buffer back to its start. SerialPortStream.DiscardOutBuffer would do it too, but it
        ///     is not implemented on Linux and on Windows it can wait forever when the device disappears.
        /// </summary>
        private void RewindWriteBuffer()
        {
            if (PortBuffer == null || PurgeWriteBuffer == null)
            {
                throw new NotSupportedException("This version of SerialPortStream is not supported");
            }

            PurgeWriteBuffer.Invoke(PortBuffer.GetValue(_port), null);
        }

        /// <summary>
        ///     Drops the frames received so far, so that a late answer is not taken for the next one. The start of a
        ///     frame that is still arriving is kept, otherwise its rest would look like a damaged answer.
        /// </summary>
        private void DiscardReceived()
        {
            DropFrames();
            while (_port.BytesToRead > 0)
            {
                var read = _port.Read(_readBuffer, _readCount, _readBuffer.Length - _readCount);
                if (read == 0)
                {
                    break;
                }

                _readCount += read;
                DropFrames();
            }
        }

        private void DropFrames()
        {
            var end = _readBuffer.AsSpan(0, _readCount).LastIndexOf(FrameFlag) + 1;
            _readCount -= end;
            Buffer.BlockCopy(_readBuffer, end, _readBuffer, 0, _readCount);
        }

        public void Write(byte[] data)
        {
            DiscardReceived();
            var encoded = HdlcEncoder.Encode(data, _sendControlChar);
            WriteRaw(encoded);
        }

        public byte[] Read()
        {
            var searched = 0;
            while (true)
            {
                var start = 0;
                while (start < _readCount && _readBuffer[start] == FrameFlag)
                {
                    ++start;
                }

                var from = Math.Max(start, searched);
                var end = Array.IndexOf(_readBuffer, FrameFlag, from, _readCount - from);
                if (end >= 0)
                {
                    return TakeFrame(start, end - start, end + 1);
                }

                searched = _readCount;
                var read = _port.Read(_readBuffer, _readCount, _readBuffer.Length - _readCount);
                if (read == 0)
                {
                    return TakeFrame(start, _readCount - start, _readCount);
                }

                _readCount += read;
            }
        }

        private byte[] TakeFrame(int start, int count, int consumed)
        {
            var frame = new byte[count];
            Buffer.BlockCopy(_readBuffer, start, frame, 0, count);
            _readCount -= consumed;
            Buffer.BlockCopy(_readBuffer, consumed, _readBuffer, 0, _readCount);
            return HdlcEncoder.Decode(frame, count);
        }
    }
}