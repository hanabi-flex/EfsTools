using System;
using System.Text;
using EfsTools.Items;
using EfsTools.Qualcomm.QcdmCommands.Requests.Nv;
using EfsTools.Qualcomm.QcdmCommands.Responses.Nv;
using EfsTools.Resourses;

namespace EfsTools.Qualcomm.QcdmManagers
{
    internal class QcdmNvManager
    {
        private readonly WeakReference<QcdmManager> _manager;

        public QcdmNvManager(QcdmManager manager)
        {
            _manager = new WeakReference<QcdmManager>(manager);
        }

        public byte[] Read(ushort itemId)
        {
            if (_manager.TryGetTarget(out var manager))
            {
                if (manager.IsOpen)
                {
                    var request = new NvReadCommandRequest(itemId);
                    var response = manager.ExecuteQcdmCommandRequest<NvReadCommandResponse>(request);
                    if (response != null)
                    {
                        return CutToItemSize(itemId, response.Data);
                    }
                }
            }

            return new byte[0];
        }

        /// <summary>Unlike Read it throws when the device does not have the item or rejects the command.</summary>
        public byte[] ReadRequired(ushort itemId)
        {
            if (!_manager.TryGetTarget(out var manager))
            {
                throw new QcdmManagerException(Strings.QcdmSerialPortIsNotOpen);
            }

            var request = new NvReadCommandRequest(itemId);
            var response = manager.ExecuteRequiredQcdmCommandRequest<NvReadCommandResponse>(request);
            CheckStatus(response.Status);
            return CutToItemSize(itemId, response.Data);
        }

        private static byte[] CutToItemSize(ushort itemId, byte[] data)
        {
            var size = ItemsFactory.SizeOfNvItem(itemId);
            return size > 0 && size < data.Length ? data.AsSpan(0, (int) size).ToArray() : data;
        }

        private static void CheckStatus(ushort status)
        {
            if (status != 0)
            {
                throw new QcdmCommandRejectedException(string.Format(Strings.QcdmNvStatusFormat, status));
            }
        }

        public void Write(ushort itemId, byte[] data)
        {
            if (_manager.TryGetTarget(out var manager))
            {
                if (manager.IsOpen)
                {
                    var request = new NvWriteCommandRequest(itemId, data);
                    var response = manager.ExecuteRequiredQcdmCommandRequest<NvWriteCommandResponse>(request);
                    CheckStatus(response.Status);
                }
            }
        }

        public string ReadString(ushort itemId)
        {
            var bytes = Read(itemId);
            return Encoding.ASCII.GetString(bytes);
        }
    }
}