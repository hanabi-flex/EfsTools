using System.Reflection;
using CommandLine;
using EfsTools.CommandLineOptions;

namespace EfsTools.Tests;

[TestClass]
public sealed class SerialPortTests
{
    [TestInitialize]
    public void Initialize()
    {
        Console.SetOut(new StringWriter());
    }

    [TestMethod]
    [DataRow("COM_TEST")]
    [DataRow("auto")]
    public void OptionComesBeforeTheConfiguration(string port)
    {
        var tools = new EfsTools(new Logger());
        var configured = tools.GetRequestedPort();
        Assert.IsFalse(string.IsNullOrEmpty(configured));
        Assert.AreNotEqual("COM_TEST", configured);

        tools.SerialPort = port;
        Assert.AreEqual(port, tools.GetRequestedPort());
    }

    [TestMethod]
    [DataRow("targetInfo", "--serialPort")]
    [DataRow("targetInfo", "--serialPort", "")]
    [DataRow("targetInfo", "--serialPort", " ")]
    [DataRow("targetInfo", "--serialPort=")]
    public void OptionWithoutAValueIsAnError(params string[] arguments)
    {
        using var parser = new Parser();
        parser.ParseArguments<GetTargetInfoOptions, GetEfsInfoOptions>(arguments).WithParsed<DeviceOptions>(options =>
            Assert.ThrowsExactly<ArgumentException>(() => Program.GetSerialPort(arguments, options)));
    }

    [TestMethod]
    public void OptionIsNotRequired()
    {
        Assert.IsNull(Program.GetSerialPort(["targetInfo"], new GetTargetInfoOptions()));
        Assert.AreEqual("COM4", Program.GetSerialPort(["targetInfo", "--serialPort=COM4"],
            new GetTargetInfoOptions { SerialPort = "COM4" }));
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
