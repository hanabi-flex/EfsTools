using EfsTools.Qualcomm;

namespace EfsTools.Tests;

/// <summary>Only commands that do not open a serial port: the computer may have a real one.</summary>
[TestClass]
public sealed class ProgramTests
{
    [TestMethod]
    [DataRow(0, "help")]
    [DataRow(0, "help", "uploadDirectory")]
    [DataRow(0, "version")]
    [DataRow(1, "unknown")]
    [DataRow(1, "uploadDirectory", "-i", "folder")]
    [DataRow(1, "extractMbn", "-i", "missing.mbn", "-p", "output")]
    public void ExitCodeTellsWhetherTheCommandSucceeded(int expected, params string[] arguments)
    {
        Console.SetOut(new StringWriter());
        var main = typeof(Logger).Assembly.EntryPoint!;
        Assert.AreEqual(expected, main.Invoke(null, [arguments]));
    }

    [TestMethod]
    [DataRow(0, false, 0)]
    [DataRow(2, false, 3)]
    [DataRow(1, true, 0)]
    [DataRow(1, true, 3)]
    public void ErrorsComeBeforeDifferences(int expected, bool hasErrors, int differentCount)
    {
        Assert.AreEqual(expected, Program.GetExitCode(hasErrors, differentCount));
    }

    [TestMethod]
    public void OnlyAPortThatDidNotOpenHasItsOwnExitCode()
    {
        var error = new IOException("Unknown error 0xAA: COM4", 170);
        Assert.AreEqual(3, Program.GetExitCode(new QcdmPortOpenException(error)));
        Assert.AreEqual(1, Program.GetExitCode(error));
        Assert.AreEqual(1, Program.GetExitCode(new QcdmManagerException("Serial port is not open")));
    }
}
