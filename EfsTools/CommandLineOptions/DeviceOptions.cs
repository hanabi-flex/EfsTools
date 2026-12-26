using CommandLine;

namespace EfsTools.CommandLineOptions
{
    /// <summary>Options of the commands that connect to a device.</summary>
    internal abstract class DeviceOptions
    {
        [Option("serialPort", Required = false,
            HelpText = "Serial port of the device, such as COM4, or auto. Used instead of the port in the configuration file")]
        public string SerialPort { get; set; }
    }
}
