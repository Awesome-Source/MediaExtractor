using System.Text;
using MediaExtractor.Cli;
using MediaExtractor.Commands;
using MediaExtractor.Configuration;
using MediaExtractor.Devices;
using MediaExtractor.Infrastructure;
using MediaExtractor.Reporting;

namespace MediaExtractor;

/// <summary>Entry point: parses the command line, wires Ctrl+C and dispatches to the command.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var output = new ConsoleOutput();

        ParsedCommand command;
        try
        {
            command = CommandLineParser.Parse(args);
        }
        catch (CommandLineException ex)
        {
            output.Error(ex.Message);
            output.Info(HelpText.Text);
            return ExitCodes.Aborted;
        }

        using var cancellation = new CancellationTokenSource();
        InstallCancelHandler(cancellation, output);

        IFileSystem fileSystem = CreateFileSystem();
        TimeProvider timeProvider = TimeProvider.System;
        var progress = new ConsoleProgress(output);

        try
        {
            if (command.Kind == CommandKind.Help)
            {
                return ShowHelp(output);
            }

            AppDataPaths appData = AppDataPaths.FromEnvironment();
            return command.Kind switch
            {
                CommandKind.Init => new InitCommand(fileSystem, output).Execute(appData, command.Profile!),
                CommandKind.Register => new RegisterCommand(fileSystem, timeProvider, output, progress).Execute(
                    appData,
                    command.Profile!,
                    ResolveRegisterDirectory(command.RegisterDirectory!),
                    command.Parallelism,
                    cancellation.Token),
                _ => new RunCommand(fileSystem, timeProvider, output, progress)
                    .Execute(appData, command.Profile!, new RunOptions(command.DryRun, command.Parallelism), cancellation.Token),
            };
        }
        catch (FatalException ex)
        {
            output.Error(ex.Message);
            return ExitCodes.Aborted;
        }
    }

    /// <summary>On Windows, mtp:// paths are read from portable devices; all other paths from the file system.</summary>
    private static IFileSystem CreateFileSystem()
    {
        if (OperatingSystem.IsWindows())
        {
            return new RoutingFileSystem(new PhysicalFileSystem(), new DeviceFileSystem());
        }

        return new PhysicalFileSystem();
    }

    private static string ResolveRegisterDirectory(string directory) =>
        DevicePath.IsDevicePath(directory)
            ? DevicePath.Normalize(directory)
            : PathHelper.Resolve(directory, Environment.CurrentDirectory);

    private static int ShowHelp(IOutput output)
    {
        output.Info(HelpText.Text);
        return ExitCodes.Success;
    }

    /// <summary>
    /// First Ctrl+C: request a graceful stop (finish the current file, write summary and state).
    /// Second Ctrl+C: terminate immediately.
    /// </summary>
    private static void InstallCancelHandler(CancellationTokenSource cancellation, IOutput output)
    {
        int presses = 0;
        Console.CancelKeyPress += (_, e) =>
        {
            if (Interlocked.Increment(ref presses) > 1)
            {
                return;
            }

            e.Cancel = true;
            output.Warning("Interrupt requested: finishing the current file, then writing summary and state. Press Ctrl+C again to terminate immediately.");
            cancellation.Cancel();
        };
    }
}
