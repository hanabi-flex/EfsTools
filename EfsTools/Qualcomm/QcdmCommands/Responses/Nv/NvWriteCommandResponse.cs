using System;
using EfsTools.Qualcomm.QcdmCommands.Attributes;

namespace EfsTools.Qualcomm.QcdmCommands.Responses.Nv
{
    [QcdmCommand(QcdmCommand.NvWrite)]
    [QcdmMinResponseLength(3)]
    internal class NvWriteCommandResponse : BaseCommandResponse, IQcdmCommandResponse
    {
        private const int StatusOffset = 131;

        private NvWriteCommandResponse()
        {
        }

        public ushort Code { get; private set; }

        /// <summary>0 when the item was written or the response is too short to carry a status.</summary>
        public ushort Status { get; private set; }

        public static NvWriteCommandResponse Parse(byte[] data)
        {
            var result = new NvWriteCommandResponse();
            result.CheckResponse(data);
            result.Code = BitConverter.ToUInt16(data, 1);
            result.Status = data.Length >= StatusOffset + 2 ? BitConverter.ToUInt16(data, StatusOffset) : (ushort) 0;
            return result;
        }
    }
}