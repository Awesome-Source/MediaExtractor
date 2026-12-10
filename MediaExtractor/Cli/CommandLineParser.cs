using System.Globalization;

namespace MediaExtractor.Cli;

/// <summary>
/// Parses the command line:
/// <c>run &lt;profile&gt; [--dry-run] [--parallelism n]</c>, <c>init &lt;profile&gt;</c>,
/// <c>register &lt;profile&gt; &lt;dir&gt; [--parallelism n]</c>, <c>--help</c>.
/// Without arguments the help is shown.
/// </summary>
public static class CommandLineParser
{
    private const string DryRunOption = "--dry-run";
    private const string ParallelismOption = "--parallelism";

    public static ParsedCommand Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
        {
            return new ParsedCommand(CommandKind.Help);
        }

        string command = args[0];
        if (IsHelp(command))
        {
            return new ParsedCommand(CommandKind.Help);
        }

        return command switch
        {
            "init" => ParseInit(args),
            "register" => ParseRegister(args),
            "run" => ParseRun(args),
            _ => throw new CommandLineException($"Unknown command '{command}'."),
        };
    }

    private static ParsedCommand ParseInit(IReadOnlyList<string> args)
    {
        if (args.Count != 2 || args[1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new CommandLineException("init expects a profile: mediaextractor init <profile>");
        }

        return new ParsedCommand(CommandKind.Init, Profile: args[1]);
    }

    private static ParsedCommand ParseRegister(IReadOnlyList<string> args)
    {
        var positionals = new List<string>();
        int parallelism = 1;
        for (int i = 1; i < args.Count; i++)
        {
            if (args[i] == ParallelismOption)
            {
                parallelism = ParseParallelism(args, ref i);
            }
            else if (args[i].StartsWith("--", StringComparison.Ordinal))
            {
                throw new CommandLineException($"Unknown option '{args[i]}' for register.");
            }
            else
            {
                positionals.Add(args[i]);
            }
        }

        if (positionals.Count != 2)
        {
            throw new CommandLineException("register expects a profile and a directory: mediaextractor register <profile> <directory>");
        }

        return new ParsedCommand(CommandKind.Register, Parallelism: parallelism, Profile: positionals[0], RegisterDirectory: positionals[1]);
    }

    private static ParsedCommand ParseRun(IReadOnlyList<string> args)
    {
        string? profile = null;
        bool dryRun = false;
        int parallelism = 1;
        for (int i = 1; i < args.Count; i++)
        {
            if (args[i] == DryRunOption)
            {
                dryRun = true;
            }
            else if (args[i] == ParallelismOption)
            {
                parallelism = ParseParallelism(args, ref i);
            }
            else if (args[i].StartsWith("--", StringComparison.Ordinal) || profile is not null)
            {
                throw new CommandLineException($"Unknown argument '{args[i]}' for run.");
            }
            else
            {
                profile = args[i];
            }
        }

        if (profile is null)
        {
            throw new CommandLineException("run expects a profile: mediaextractor run <profile>");
        }

        return new ParsedCommand(CommandKind.Run, dryRun, parallelism, Profile: profile);
    }

    private static int ParseParallelism(IReadOnlyList<string> args, ref int index)
    {
        if (index + 1 >= args.Count
            || !int.TryParse(args[index + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int value)
            || value < 1)
        {
            throw new CommandLineException($"{ParallelismOption} expects a positive number.");
        }

        index++;
        return value;
    }

    private static bool IsHelp(string argument) =>
        argument is "--help" or "-h" or "-?" or "/?" or "help";
}
