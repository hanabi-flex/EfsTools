using System.Reflection;
using CommandLine;
using EfsTools.CommandLineOptions;

namespace EfsTools.Tests;

/// <summary>The port is only chosen, never opened: the computer may have a real one.</summary>
[TestClass]
public sealed class SerialPortTests
{
    [TestInitialize]
    public void Initialize()
    {
        Console.SetOut(new StringWriter());
    }

    [TestMethod]
    [DataRow("COM_TEST", "COM_TEST")]
    [DataRow("COM7", null)]
    [DataRow("COM7", "")]
    public void OptionComesBeforeTheConfiguration(string expected, string? option)
    {
        var tools = new EfsTools(new Logger()) { SerialPort = option };
        using var manager = tools.CreateQcdmManager();
        Assert.AreEqual(expected, manager.PortName);
        Assert.IsFalse(manager.IsOpen);
    }

    [TestMethod]
    public void EveryCommandThatConnectsHasTheOption()
    {
        var verbs = typeof(DeviceOptions).Assembly.GetTypes()
            .Where(type => type.GetCustomAttribute<VerbAttribute>() != null).ToArray();
        Assert.HasCount(17, verbs);
        CollectionAssert.AreEqual(new[] { typeof(ExtractMbnOptions) },
            verbs.Where(type => !type.IsSubclassOf(typeof(DeviceOptions))).ToArray());
    }

    [TestMethod]
    public void OptionIsReadTogetherWithTheOthers()
    {
        using var parser = new Parser();
        var options = parser.ParseArguments<EfsUploadDirectoryOptions, StartWebDavServerOptions>(
            ["uploadDirectory", "-i", "folder", "-o", "/", "-v", "--verify", "--serialPort", "COM12"]).Value;
        Assert.AreEqual("COM12", ((DeviceOptions)options).SerialPort);

        options = parser.ParseArguments<EfsUploadDirectoryOptions, StartWebDavServerOptions>(
            ["webDavServer", "-p", "8888", "--serialPort", "COM12"]).Value;
        Assert.AreEqual((8888, "COM12"),
            (((StartWebDavServerOptions)options).Port, ((DeviceOptions)options).SerialPort));
    }
}
