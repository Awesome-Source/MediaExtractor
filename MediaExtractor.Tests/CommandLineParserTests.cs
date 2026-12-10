using MediaExtractor.Cli;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class CommandLineParserTests
{
    [TestMethod]
    public void NoArguments_IsHelp()
    {
        Assert.AreEqual(CommandKind.Help, CommandLineParser.Parse([]).Kind);
    }

    [TestMethod]
    public void RunWithProfileAndOptions_IsParsed()
    {
        ParsedCommand command = CommandLineParser.Parse(["run", "phone", "--dry-run", "--parallelism", "4"]);

        Assert.AreEqual(CommandKind.Run, command.Kind);
        Assert.AreEqual("phone", command.Profile);
        Assert.IsTrue(command.DryRun);
        Assert.AreEqual(4, command.Parallelism);
    }

    [TestMethod]
    public void RunOptionsBeforeProfile_AreParsed()
    {
        ParsedCommand command = CommandLineParser.Parse(["run", "--dry-run", "phone"]);

        Assert.AreEqual("phone", command.Profile);
        Assert.IsTrue(command.DryRun);
        Assert.AreEqual(1, command.Parallelism);
    }

    [TestMethod]
    public void InitWithProfile_IsParsed()
    {
        ParsedCommand command = CommandLineParser.Parse(["init", "phone"]);

        Assert.AreEqual(CommandKind.Init, command.Kind);
        Assert.AreEqual("phone", command.Profile);
    }

    [TestMethod]
    public void Help_IsParsed()
    {
        Assert.AreEqual(CommandKind.Help, CommandLineParser.Parse(["--help"]).Kind);
    }

    [TestMethod]
    public void Register_TakesProfileAndDirectory()
    {
        ParsedCommand command = CommandLineParser.Parse(["register", "phone", "D:/Archive"]);

        Assert.AreEqual(CommandKind.Register, command.Kind);
        Assert.AreEqual("phone", command.Profile);
        Assert.AreEqual("D:/Archive", command.RegisterDirectory);
    }

    [TestMethod]
    public void InvalidArguments_Throw()
    {
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["init"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["init", "phone", "pc"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["init", "--unknown"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["register"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["register", "phone"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["register", "phone", "a", "b"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["run"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["run", "--dry-run"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["run", "phone", "pc"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["run", "phone", "--unknown"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["run", "phone", "--parallelism", "0"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["--dry-run"]));
        Assert.ThrowsExactly<CommandLineException>(() => CommandLineParser.Parse(["delete"]));
    }
}
