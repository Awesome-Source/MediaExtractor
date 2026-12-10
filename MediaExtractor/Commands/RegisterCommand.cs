using System.Security;
using MediaExtractor.Configuration;
using MediaExtractor.Devices;
using MediaExtractor.Hashing;
using MediaExtractor.Infrastructure;
using MediaExtractor.Reporting;
using MediaExtractor.Scanning;
using MediaExtractor.State;

namespace MediaExtractor.Commands;

/// <summary>
/// The register command: hashes every file of an existing archive and adds it to
/// known_files.json (after backing it up). Does not change last_run_utc.
/// </summary>
public sealed class RegisterCommand
{
    private const int TotalSteps = 5;
    private const string ArchiveSourceName = "archive";

    private readonly IFileSystem fileSystem;
    private readonly TimeProvider timeProvider;
    private readonly IOutput output;
    private readonly FileScanner scanner;
    private readonly HashingStage hashingStage;

    public RegisterCommand(IFileSystem fileSystem, TimeProvider timeProvider, IOutput output, IProgressSink progressSink)
    {
        this.fileSystem = fileSystem;
        this.timeProvider = timeProvider;
        this.output = output;
        scanner = new FileScanner(fileSystem);
        hashingStage = new HashingStage(new FileHasher(fileSystem), progressSink, timeProvider);
    }

    /// <summary>
    /// Registers all files below <paramref name="archive"/> (an absolute path) in the known files
    /// of <paramref name="profileName"/> and returns the exit code.
    /// </summary>
    public int Execute(AppDataPaths appData, string profileName, string archive, int parallelism, CancellationToken cancellationToken)
    {
        try
        {
            return ExecuteSteps(appData, profileName, archive, parallelism, cancellationToken);
        }
        catch (FatalException ex)
        {
            output.Error(ex.Message);
            output.Error("Register aborted.");
            return ExitCodes.Aborted;
        }
    }

    private int ExecuteSteps(AppDataPaths appData, string profileName, string archive, int parallelism, CancellationToken cancellationToken)
    {
        string timestamp = UniqueFileName.Timestamp(timeProvider.GetLocalNow());
        var steps = new StepTracker(output, timeProvider, TotalSteps);

        (ResolvedConfig config, FileStateIndex state) = steps.Run(1, "Loading configuration and known files", () => Load(appData, profileName, archive));
        string knownPath = config.State.KnownPath;
        steps.Run(2, $"Backing up {StateFiles.KnownFileName}", () => Backup(knownPath, config, timestamp));
        ScanResult scan = steps.Run(3, $"Enumerating {archive}", () => scanner.Scan(ArchiveSourceName, archive, new ExcludeFilter(config.ExcludePatterns), cancellationToken));
        HashingResult hashing = steps.Run(4, "Hashing files", () => hashingStage.Run(scan.Files, ProgressLabels.HashingRegister, config.ProgressInterval, parallelism, cancellationToken));
        int added = steps.Run(5, $"Writing {StateFiles.KnownFileName}", () => AddAndWrite(knownPath, state, hashing));

        return Summarize(scan, hashing, added, cancellationToken.IsCancellationRequested);
    }

    private (ResolvedConfig Config, FileStateIndex State) Load(AppDataPaths appData, string profileName, string archive)
    {
        ResolvedConfig config = new ConfigLoader(fileSystem, appData).Load(profileName);
        output.Info($"{StepTracker.Indent}Profile: {config.ProfileName}");
        if (!fileSystem.DirectoryExists(archive))
        {
            string message = $"Directory '{archive}' does not exist.";
            if (DevicePath.IsDevicePath(archive))
            {
                IEnumerable<string> lines = new[] { message }.Concat(new ConnectedDeviceLister(fileSystem).Describe());
                message = string.Join(Environment.NewLine, lines);
            }

            throw new FatalException(message);
        }

        KnownFilesDocument known = new StateFileReader(fileSystem).ReadKnown(config.State.KnownPath);
        return (config, new FileStateIndex(known, new IgnoredFilesDocument()));
    }

    private void Backup(string knownPath, ResolvedConfig config, string timestamp)
    {
        try
        {
            string backupPath = new StateBackup(fileSystem).Create(knownPath, config.State.BackupDirectory, timestamp);
            output.Info($"{StepTracker.Indent}Backup: {backupPath}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new FatalException($"Backup of {StateFiles.KnownFileName} failed: {ex.Message}");
        }
    }

    private int AddAndWrite(string knownPath, FileStateIndex state, HashingResult hashing)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        int added = 0;
        foreach (HashedFile file in hashing.Files)
        {
            if (state.TryAddKnown(KnownFileEntry.From(file, now)))
            {
                added++;
            }
        }

        try
        {
            // last_run_utc is deliberately kept: register is not a run.
            new StateFileWriter(fileSystem).WriteKnown(knownPath, state.ToKnownDocument(state.LastRunUtc));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new FatalException($"Writing {StateFiles.KnownFileName} failed: {ex.Message}");
        }

        return added;
    }

    private int Summarize(ScanResult scan, HashingResult hashing, int added, bool interrupted)
    {
        foreach (PathIssue issue in scan.InaccessiblePaths.Concat(hashing.Failures))
        {
            output.Warning($"Inaccessible: {issue.Path}: {issue.Message}");
        }

        output.Info($"Files found:         {DisplayFormat.Count(scan.Files.Count)} ({DisplayFormat.Bytes(scan.TotalSize)}, {DisplayFormat.Count(scan.ExcludedCount)} excluded)");
        output.Info($"Newly registered:    {DisplayFormat.Count(added)}");
        output.Info($"Already known:       {DisplayFormat.Count(hashing.Files.Count - added)}");
        output.Info($"Unreadable:          {DisplayFormat.Count(scan.InaccessiblePaths.Count + hashing.Failures.Count)}");
        if (interrupted)
        {
            output.Warning("Register was interrupted; only the files hashed so far were registered.");
        }

        bool hasWarnings = interrupted || scan.InaccessiblePaths.Count > 0 || hashing.Failures.Count > 0;
        return hasWarnings ? ExitCodes.CompletedWithWarnings : ExitCodes.Success;
    }
}
