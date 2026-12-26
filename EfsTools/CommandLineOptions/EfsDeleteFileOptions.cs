using CommandLine;

namespace EfsTools.CommandLineOptions
{
    [Verb("deleteFile", HelpText = "Delete EFS file")]
    internal class EfsDeleteFileOptions : DeviceOptions
    {
        [Option('p', "path", Required = true, HelpText = "File path")]
        public string Path { get; set; }
    }
}