using System.Security;
using MediaExtractor.Classification;
using MediaExtractor.Configuration;
using MediaExtractor.Copying;
using MediaExtractor.Devices;
using MediaExtractor.Hashing;
using MediaExtractor.Infrastructure;
using MediaExtractor.Reporting;
using MediaExtractor.Scanning;
using MediaExtractor.State;

namespace MediaExtractor.Commands;

/// <summary>
/// The run command: finds unknown files in the source directories and copies them into
/// added_new, added_old or changed (section 6 of the specification).
/// </summary>
public sealed class RunCommand
{
    private const int TotalSteps = 9;
    private const string IgnoreSourceName = "ignore";
    private const string DirectoryMissing = "directory does not exist";

    private readonly IFileSystem fileSystem;
    private readonly TimeProvider timeProvider;
    private readonly IOutput output;
    private readonly IProgressSink progressSink;
    private readonly FileHasher hasher;
    private readonly FileScanner scanner;
    private readonly HashingStage hashingStage;

    public RunCommand(IFileSystem fileSystem, TimeProvider timeProvider, IOutput output, IProgressSink progressSink)
    {
        this.fileSystem = fileSystem;
        this.timeProvider = timeProvider;
        this.output = output;
        this.progressSink = progressSink;
        hasher = new FileHasher(fileSystem);
        scanner = new FileScanner(fileSystem);
        hashingStage = new HashingStage(hasher, progressSink, timeProvider);
    }

    /// <summary>Executes the run and returns the exit code.</summary>
    public int Execute(AppDataPaths appData, string profileName, RunOptions options, CancellationToken cancellationToken)
    {
        try
        {
            return ExecuteSteps(appData, profileName, options, cancellationToken);
        }
        catch (FatalException ex)
        {
            output.Error(ex.Message);
            output.Error("Run aborted.");
            return ExitCodes.Aborted;
        }
    }

    private int ExecuteSteps(AppDataPaths appData, string profileName, RunOptions options, CancellationToken cancellationToken)
    {
        long runStart = timeProvider.GetTimestamp();
        DateTime startedUtc = timeProvider.GetUtcNow().UtcDateTime;
        string timestamp = UniqueFileName.Timestamp(timeProvider.GetLocalNow());
        var steps = new StepTracker(output, timeProvider, TotalSteps);
        var report = new RunReport { StartedUtc = startedUtc, DryRun = options.DryRun };
        if (options.DryRun)
        {
            output.Info("Dry run: no file is copied and no state file is written.");
        }

        (ResolvedConfig config, List<ResolvedSource> sources) =
            steps.Run(1, "Loading and validating configuration", () => LoadConfiguration(appData, profileName, report));
        FileStateIndex state = steps.Run(2, "Loading state", () => LoadState(config, report));
        steps.Run(3, "Backing up state files", () => BackupState(config, timestamp));
        steps.Run(4, "Scanning ignore directory", () => ScanIgnoreDirectory(config, state, options, report, cancellationToken));
        List<ScannedFile> sourceFiles = steps.Run(5, "Enumerating source files", () => EnumerateSources(config, sources, report, cancellationToken));
        CopyPlan plan = steps.Run(6, "Matching, hashing and classifying source files", () => HashAndClassify(config, sourceFiles, state, options, report, cancellationToken));
        CopyStageResult? copied = steps.Run(7, "Copying files", () => CopyFiles(config, plan, options, cancellationToken));
        RecordCopyResults(report, plan, copied, config.Targets);

        // Ctrl+C is honoured up to here; once state writing starts the run is complete.
        report.Interrupted = cancellationToken.IsCancellationRequested;
        steps.Run(8, "Writing state", () => WriteState(config, state, startedUtc, copied, options, report));
        steps.Run(9, "Writing summary and report", () => WriteSummary(config, report, steps.Timings, runStart, timestamp));
        return report.ExitCode;
    }

    // Step 1
    private (ResolvedConfig Config, List<ResolvedSource> Sources) LoadConfiguration(AppDataPaths appData, string profileName, RunReport report)
    {
        ResolvedConfig config = new ConfigLoader(fileSystem, appData).Load(profileName);
        Detail($"Profile: {config.ProfileName}, processing directory: {config.ProcessingDirectory}");
        var usable = new List<ResolvedSource>();
        bool deviceSourceMissing = false;
        foreach (ResolvedSource source in config.Sources)
        {
            string? problem = CheckSourceDirectory(source.Path);
            if (problem is null)
            {
                usable.Add(source);
                continue;
            }

            output.Error($"Source '{source.Name}' ({source.Path}): {problem}");
            report.MissingSources.Add(new MissingSource(source.Name, source.Path, problem));
            deviceSourceMissing |= problem == DirectoryMissing && DevicePath.IsDevicePath(source.Path);
        }

        if (deviceSourceMissing)
        {
            foreach (string line in new ConnectedDeviceLister(fileSystem).Describe())
            {
                Detail(line);
            }
        }

        if (usable.Count == 0)
        {
            throw new FatalException("No source directory is usable.");
        }

        foreach (string directory in config.OutputDirectories)
        {
            try
            {
                fileSystem.CreateDirectory(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                throw new FatalException($"Directory '{directory}' could not be created: {ex.Message}");
            }
        }

        Detail($"{usable.Count} of {config.Sources.Count} source directories usable.");
        return (config, usable);
    }

    private string? CheckSourceDirectory(string path)
    {
        if (!fileSystem.DirectoryExists(path))
        {
            return DirectoryMissing;
        }

        try
        {
            fileSystem.EnumerateEntries(path);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return "directory is not readable: " + ex.Message;
        }
    }

    // Step 2
    private FileStateIndex LoadState(ResolvedConfig config, RunReport report)
    {
        var reader = new StateFileReader(fileSystem);
        KnownFilesDocument known = reader.ReadKnown(config.State.KnownPath);
        IgnoredFilesDocument ignored = reader.ReadIgnored(config.State.IgnoredPath);
        var state = new FileStateIndex(known, ignored);

        foreach (string sha256 in state.ConflictingHashes)
        {
            Warn(report, $"Hash {sha256} is listed in both {StateFiles.KnownFileName} and {StateFiles.IgnoredFileName}; the file is treated as ignored.");
        }

        foreach (string duplicate in state.DuplicateEntries)
        {
            Warn(report, $"Duplicate entry skipped: {duplicate}");
        }

        report.CutoffUtc = state.LastRunUtc;
        report.NewestKnownFileUtc = state.NewestKnownModifiedUtc;
        Detail($"{DisplayFormat.Count(state.KnownCount)} known files, {DisplayFormat.Count(state.IgnoredCount)} ignored files.");
        Detail($"Newest known file: {DisplayFormat.Timestamp(report.NewestKnownFileUtc)}");
        Detail(state.LastRunUtc is null
            ? "Cutoff date: none (first run: every unknown file is new)."
            : $"Cutoff date: {DisplayFormat.Timestamp(state.LastRunUtc)}.");
        return state;
    }

    // Step 3
    private void BackupState(ResolvedConfig config, string timestamp)
    {
        var backup = new StateBackup(fileSystem);
        try
        {
            Detail("Backup: " + backup.Create(config.State.KnownPath, config.State.BackupDirectory, timestamp));
            Detail("Backup: " + backup.Create(config.State.IgnoredPath, config.State.BackupDirectory, timestamp));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new FatalException($"Backup of the state files failed: {ex.Message}");
        }
    }

    // Step 4
    private void ScanIgnoreDirectory(ResolvedConfig config, FileStateIndex state, RunOptions options, RunReport report, CancellationToken cancellationToken)
    {
        ScanResult scan = scanner.Scan(IgnoreSourceName, config.IgnoreDirectory, ExcludeFilter.None, cancellationToken);
        RecordScanIssues(report, scan);
        HashingResult hashing = hashingStage.Run(scan.Files, ProgressLabels.HashingIgnoreDirectory, config.ProgressInterval, options.Parallelism, cancellationToken);
        RecordHashFailures(report, hashing);

        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        int added = 0;
        foreach (HashedFile file in hashing.Files)
        {
            if (state.TryAddIgnored(IgnoredFileEntry.From(file, now)))
            {
                added++;
            }
        }

        report.Counts.IgnoreDirectoryFiles = scan.Files.Count;
        report.Counts.NewlyIgnored = added;
        Detail($"{DisplayFormat.Count(scan.Files.Count)} files found in the ignore directory, {DisplayFormat.Count(added)} newly added to the ignored list.");
    }

    // Step 5
    private List<ScannedFile> EnumerateSources(ResolvedConfig config, IReadOnlyList<ResolvedSource> sources, RunReport report, CancellationToken cancellationToken)
    {
        var filter = new ExcludeFilter(config.ExcludePatterns);
        var files = new List<ScannedFile>();
        foreach (ResolvedSource source in sources)
        {
            ScanResult scan = scanner.Scan(source.Name, source.Path, filter, cancellationToken);
            RecordScanIssues(report, scan);
            report.Sources.Add(new SourceSummary(source.Name, source.Path, scan.Files.Count, scan.TotalSize, scan.ExcludedCount));
            Detail($"{source.Name}: {DisplayFormat.Count(scan.Files.Count)} files, {DisplayFormat.Bytes(scan.TotalSize)} ({DisplayFormat.Count(scan.ExcludedCount)} excluded)");
            files.AddRange(scan.Files);
        }

        report.Counts.FilesScanned = files.Count;
        report.NewestScannedFileUtc = files.Max(f => (DateTime?)f.ModifiedUtc);
        Detail($"Newest scanned file: {DisplayFormat.Timestamp(report.NewestScannedFileUtc)}");
        return files;
    }

    // Step 6
    private CopyPlan HashAndClassify(
        ResolvedConfig config,
        IReadOnlyList<ScannedFile> files,
        FileStateIndex state,
        RunOptions options,
        RunReport report,
        CancellationToken cancellationToken)
    {
        MetadataPrefilterResult prefilter = MetadataPrefilter.Split(files, state);
        report.Counts.MatchedByMetadata = prefilter.MatchedCount;
        Detail($"{DisplayFormat.Count(prefilter.MatchedCount)} matched by name, size and modification time; {DisplayFormat.Count(prefilter.ToHash.Count)} to hash.");

        HashingResult hashing = hashingStage.Run(prefilter.ToHash, ProgressLabels.HashingSources, config.ProgressInterval, options.Parallelism, cancellationToken);
        RecordHashFailures(report, hashing);

        CopyPlan plan = CopyPlanner.Create(hashing.Files, state, state.LastRunUtc, config.Targets);
        report.PlannedCopies.AddRange(PlannedCopyFactory.Create(plan, state));
        report.Counts.KnownFiles = plan.KnownCount + prefilter.KnownCount;
        report.Counts.IgnoredFiles = plan.IgnoredCount + prefilter.IgnoredCount;
        report.Counts.DuplicatesWithinRun = plan.Duplicates.Count;
        report.DuplicatesWithinRun.AddRange(plan.Duplicates);

        Detail($"Known: {DisplayFormat.Count(report.Counts.KnownFiles)}, ignored: {DisplayFormat.Count(report.Counts.IgnoredFiles)}, duplicates within run: {DisplayFormat.Count(plan.Duplicates.Count)}");
        Detail($"To copy: {DisplayFormat.Count(CountJobs(plan, FileCategory.New))} new, " +
            $"{DisplayFormat.Count(CountJobs(plan, FileCategory.Old))} old, " +
            $"{DisplayFormat.Count(CountJobs(plan, FileCategory.Changed))} changed " +
            $"({DisplayFormat.Bytes(plan.Jobs.Sum(j => j.Source.File.Size))})");
        return plan;
    }

    // Step 7
    private CopyStageResult? CopyFiles(ResolvedConfig config, CopyPlan plan, RunOptions options, CancellationToken cancellationToken)
    {
        if (options.DryRun)
        {
            Detail($"Dry run: {DisplayFormat.Count(plan.Jobs.Count)} files ({DisplayFormat.Bytes(plan.Jobs.Sum(j => j.Source.File.Size))}) would be copied.");
            return null;
        }

        var progress = new ProgressTracker(ProgressLabels.Copying, plan.Jobs.Count, config.ProgressInterval, progressSink, timeProvider);
        var stage = new CopyStage(new TargetPathResolver(fileSystem, hasher), new FileCopier(fileSystem, hasher), output);
        CopyStageResult result = stage.Run(plan.Jobs, progress, cancellationToken);

        Detail(
            $"Copied: {DisplayFormat.Count(result.WithStatus(CopyStatus.Copied).Count())}, " +
            $"already present: {DisplayFormat.Count(result.WithStatus(CopyStatus.AlreadyPresent).Count())}, " +
            $"failed: {DisplayFormat.Count(result.WithStatus(CopyStatus.Failed).Count())}, " +
            $"skipped (interrupted): {DisplayFormat.Count(result.WithStatus(CopyStatus.NotCopied).Count())}");
        return result;
    }

    // Step 8
    private void WriteState(
        ResolvedConfig config,
        FileStateIndex state,
        DateTime startedUtc,
        CopyStageResult? copied,
        RunOptions options,
        RunReport report)
    {
        // An interrupted run keeps the old cutoff; files it skipped must still count as "new" next time.
        DateTime? lastRunUtc = report.Interrupted ? state.LastRunUtc : TruncateToSeconds(startedUtc);
        report.LastRunUtc = lastRunUtc;
        if (report.Interrupted)
        {
            Warn(report, "The run was interrupted; last_run_utc is not updated.");
        }

        if (options.DryRun)
        {
            Detail("Skipped (dry run).");
            return;
        }

        if (config.RegisterCopiedFiles && copied is not null)
        {
            DateTime now = timeProvider.GetUtcNow().UtcDateTime;
            foreach (CopyResult result in copied.WithStatus(CopyStatus.Copied).Concat(copied.WithStatus(CopyStatus.AlreadyPresent)))
            {
                if (state.TryAddKnown(KnownFileEntry.From(result.Job.Source, now)))
                {
                    report.Counts.RegisteredAsKnown++;
                }
            }
        }

        var writer = new StateFileWriter(fileSystem);
        try
        {
            writer.WriteKnown(config.State.KnownPath, state.ToKnownDocument(lastRunUtc));
            writer.WriteIgnored(config.State.IgnoredPath, state.ToIgnoredDocument());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new FatalException($"Writing the state files failed: {ex.Message}. Backups are in '{config.State.BackupDirectory}'.");
        }

        report.LastRunUpdated = !report.Interrupted;
        Detail($"{StateFiles.KnownFileName}: {DisplayFormat.Count(state.KnownCount)} entries ({DisplayFormat.Count(report.Counts.RegisteredAsKnown)} added), last_run_utc {DisplayFormat.Timestamp(lastRunUtc)}.");
        Detail($"{StateFiles.IgnoredFileName}: {DisplayFormat.Count(state.IgnoredCount)} entries.");
    }

    // Step 9
    private void WriteSummary(ResolvedConfig config, RunReport report, IReadOnlyList<StepTiming> timings, long runStart, string timestamp)
    {
        report.Steps.AddRange(timings);
        report.FinishedUtc = timeProvider.GetUtcNow().UtcDateTime;
        report.TotalDuration = timeProvider.GetElapsedTime(runStart);
        report.ExitCode = report.HasWarnings ? ExitCodes.CompletedWithWarnings : ExitCodes.Success;

        string summary = SummaryFormatter.Format(report);
        output.Info(summary);
        try
        {
            // The planned copy actions go only into the report files, not to the console.
            string reportText = summary + SummaryFormatter.FormatPlannedCopies(report);
            (string jsonPath, string textPath) = new ReportWriter(fileSystem).Write(config.ReportDirectory, timestamp, report, reportText);
            Detail($"Report written to {jsonPath} and {textPath}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            output.Warning($"The report could not be written: {ex.Message}");
            report.ExitCode = ExitCodes.CompletedWithWarnings;
        }
    }

    private static void RecordCopyResults(RunReport report, CopyPlan plan, CopyStageResult? copied, TargetDirectories targets)
    {
        // In a dry run every planned job counts as "would be copied" to its planned path.
        List<(CopyJob Job, string TargetPath)> delivered = copied is null
            ? plan.Jobs.Select(job => (Job: job, TargetPath: job.PlannedPath)).ToList()
            : copied.WithStatus(CopyStatus.Copied).Select(result => (Job: result.Job, TargetPath: result.TargetPath ?? result.Job.PlannedPath)).ToList();

        foreach (FileCategory category in TargetDirectories.CopiedCategories)
        {
            List<ScannedFile> files = delivered.Where(d => d.Job.Category == category).Select(d => d.Job.Source.File).ToList();
            report.Targets.Add(new TargetSummary(
                TargetDirectories.ConfigName(category),
                targets.For(category),
                files.Count,
                files.Sum(f => f.Size),
                ExtensionBreakdown.Build(files)));
        }

        report.ChangedFiles.AddRange(delivered
            .Where(d => d.Job.Category == FileCategory.Changed)
            .Select(d => new ChangedFile(d.Job.Source.File.FullPath, d.TargetPath)));

        if (copied is null)
        {
            return;
        }

        report.CopyFailures.AddRange(copied.WithStatus(CopyStatus.Failed)
            .Select(r => new CopyFailure(r.Job.Source.File.FullPath, r.TargetPath, r.Error ?? "unknown error")));
        report.NameCollisions.AddRange(copied.NameCollisions);
        report.Counts.AlreadyPresent = copied.WithStatus(CopyStatus.AlreadyPresent).Count();
        report.Counts.NotCopiedDueToInterruption = copied.WithStatus(CopyStatus.NotCopied).Count();
        report.Counts.CopyFailed = report.CopyFailures.Count;
        report.Counts.NameCollisions = report.NameCollisions.Count;
    }

    private void RecordScanIssues(RunReport report, ScanResult scan)
    {
        foreach (PathIssue issue in scan.InaccessiblePaths)
        {
            output.Warning($"Inaccessible: {issue.Path}: {issue.Message}");
            report.InaccessiblePaths.Add(issue);
        }

        report.SkippedLinks.AddRange(scan.SkippedLinks);
    }

    private void RecordHashFailures(RunReport report, HashingResult hashing)
    {
        foreach (PathIssue issue in hashing.Failures)
        {
            output.Warning($"Unreadable: {issue.Path}: {issue.Message}");
            report.InaccessiblePaths.Add(issue);
        }

        report.Counts.HashFailures += hashing.Failures.Count;
    }

    private void Warn(RunReport report, string message)
    {
        output.Warning(message);
        report.Warnings.Add(message);
    }

    private void Detail(string message) => output.Info(StepTracker.Indent + message);

    private static int CountJobs(CopyPlan plan, FileCategory category) => plan.Jobs.Count(j => j.Category == category);

    private static DateTime TruncateToSeconds(DateTime value) =>
        new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
}
