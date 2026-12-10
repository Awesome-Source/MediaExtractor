namespace MediaExtractor.Cli;

/// <summary>The parsed command line.</summary>
/// <param name="Profile">The profile argument of the run, register and init commands.</param>
/// <param name="RegisterDirectory">The directory argument of the register command.</param>
public sealed record ParsedCommand(
    CommandKind Kind,
    bool DryRun = false,
    int Parallelism = 1,
    string? Profile = null,
    string? RegisterDirectory = null);
