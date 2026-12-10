using System.Text;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Reporting;

/// <summary>
/// Renders a <see cref="RunReport"/> as human-readable text: <see cref="Format"/> is the summary
/// (console and .txt report), <see cref="FormatPlannedCopies"/> the extra section of the .txt report only.
/// </summary>
public static class SummaryFormatter
{
    private const int LabelWidth = 30;

    private const string ContinuationIndent = "      ";

    /// <summary>Lists every planned copy action with its source and target path, metadata and classification reason.</summary>
    public static string FormatPlannedCopies(RunReport report)
    {
        var text = new StringBuilder();
        string title = report.DryRun ? "Planned copy actions (dry run: not executed)" : "Planned copy actions";
        AppendList(text, title, report.PlannedCopies, FormatPlannedCopy, showWhenEmpty: true);
        return text.ToString();
    }

    private static string FormatPlannedCopy(PlannedCopy copy)
    {
        var lines = new List<string>
        {
            $"[{copy.Target}] {copy.SourcePath}",
            $"-> {copy.TargetPath}",
            "metadata: " + FormatMetadata(copy.Metadata),
            "reason:   " + copy.Reason,
        };
        lines.AddRange(copy.KnownFilesWithSameName.Select(known => $"known file with the same name: {known.FileName}, {FormatMetadata(known)}"));
        return string.Join(Environment.NewLine + ContinuationIndent, lines);
    }

    private static string FormatMetadata(FileMetadata metadata) =>
        $"size {DisplayFormat.Count(metadata.Size)} B, " +
        $"modified {DisplayFormat.PreciseTimestamp(metadata.ModifiedUtc)}, " +
        $"created {DisplayFormat.PreciseTimestamp(metadata.CreatedUtc)}, " +
        $"sha256 {metadata.Sha256}";

    public static string Format(RunReport report)
    {
        var text = new StringBuilder();
        text.AppendLine("==================== Summary ====================");
        AppendHeader(text, report);
        AppendSteps(text, report);
        AppendSources(text, report);
        AppendTargets(text, report);
        AppendCounts(text, report);
        AppendList(text, "Missing source directories", report.MissingSources, m => $"{m.Name}: {m.Path} ({m.Reason})", showWhenEmpty: true);
        AppendList(text, "Inaccessible paths", report.InaccessiblePaths, p => $"{p.Path}: {p.Message}", showWhenEmpty: true);
        AppendList(text, report.DryRun ? "Changed files (would be copied)" : "Changed files", report.ChangedFiles, c => $"{c.SourcePath}{Environment.NewLine}      -> {c.TargetPath}", showWhenEmpty: true);
        AppendList(text, "Copy failures", report.CopyFailures, f => $"{f.SourcePath}{Environment.NewLine}      -> {f.TargetPath ?? "(no target)"}: {f.Error}", showWhenEmpty: true);
        AppendList(text, "Name collisions", report.NameCollisions, c => $"{c.SourcePath}{Environment.NewLine}      planned {c.PlannedPath}{Environment.NewLine}      used    {c.ActualPath}", showWhenEmpty: false);
        AppendList(text, "Duplicates within run (not copied again)", report.DuplicatesWithinRun, d => $"{d.SourcePath}{Environment.NewLine}      same content as {d.FirstOccurrencePath}", showWhenEmpty: false);
        AppendList(text, "Skipped links", report.SkippedLinks, l => l, showWhenEmpty: false);
        AppendList(text, "Warnings", report.Warnings, w => w, showWhenEmpty: false);
        text.AppendLine();
        text.AppendLine($"Exit code: {report.ExitCode}");
        return text.ToString();
    }

    private static void AppendHeader(StringBuilder text, RunReport report)
    {
        string lastRun = report switch
        {
            { DryRun: true } => $"{DisplayFormat.Timestamp(report.LastRunUtc)} (dry run: not written)",
            { Interrupted: true } => $"{DisplayFormat.Timestamp(report.LastRunUtc)} (unchanged: run interrupted)",
            _ => DisplayFormat.Timestamp(report.LastRunUtc),
        };

        AppendValue(text, "Run started", DisplayFormat.Timestamp(report.StartedUtc) + (report.DryRun ? " (dry run)" : string.Empty));
        AppendValue(text, "Cutoff date", report.CutoffUtc is null ? "none (first run: every unknown file is new)" : DisplayFormat.Timestamp(report.CutoffUtc));
        AppendValue(text, "New last_run_utc", lastRun);
        AppendValue(text, "Newest known file", DisplayFormat.Timestamp(report.NewestKnownFileUtc));
        AppendValue(text, "Newest scanned file", DisplayFormat.Timestamp(report.NewestScannedFileUtc));
        AppendValue(text, "Total duration", DisplayFormat.Duration(report.TotalDuration));
        if (report.Interrupted)
        {
            text.AppendLine("The run was interrupted (Ctrl+C); remaining files were skipped.");
        }
    }

    private static void AppendSteps(StringBuilder text, RunReport report)
    {
        text.AppendLine();
        text.AppendLine("Step durations:");
        foreach (StepTiming step in report.Steps)
        {
            text.AppendLine($"  [{step.Number}] {step.Title.PadRight(LabelWidth + 10)} {DisplayFormat.Duration(step.Duration)}");
        }
    }

    private static void AppendSources(StringBuilder text, RunReport report)
    {
        text.AppendLine();
        text.AppendLine("Files scanned per source:");
        foreach (SourceSummary source in report.Sources)
        {
            text.AppendLine($"  {source.Name.PadRight(20)} {DisplayFormat.Count(source.FileCount),10} files  {DisplayFormat.Bytes(source.TotalSize),10}  ({DisplayFormat.Count(source.ExcludedCount)} excluded)");
        }
    }

    private static void AppendTargets(StringBuilder text, RunReport report)
    {
        text.AppendLine();
        text.AppendLine(report.DryRun ? "Files that would be copied (dry run):" : "Files copied:");
        foreach (TargetSummary target in report.Targets)
        {
            text.AppendLine($"  {target.Target.PadRight(20)} {DisplayFormat.Count(target.FileCount),10} files  {DisplayFormat.Bytes(target.TotalSize),10}");
            foreach (ExtensionCount extension in target.ByExtension)
            {
                string name = extension.Extension.Length == 0 ? "(none)" : extension.Extension;
                text.AppendLine($"      {name.PadRight(16)} {DisplayFormat.Count(extension.Count),10} files  {DisplayFormat.Bytes(extension.TotalSize),10}");
            }
        }
    }

    private static void AppendCounts(StringBuilder text, RunReport report)
    {
        ReportCounts counts = report.Counts;
        text.AppendLine();
        text.AppendLine("Counts:");
        AppendCount(text, "Source files scanned", counts.FilesScanned);
        AppendCount(text, "Known (skipped)", counts.KnownFiles);
        AppendCount(text, "Ignored (skipped)", counts.IgnoredFiles);
        AppendCount(text, "Matched by metadata (not hashed)", counts.MatchedByMetadata);
        AppendCount(text, "Files in ignore directory", counts.IgnoreDirectoryFiles);
        AppendCount(text, "Newly ignored", counts.NewlyIgnored);
        AppendCount(text, "Already present in target", counts.AlreadyPresent);
        AppendCount(text, "Duplicates within run", counts.DuplicatesWithinRun);
        AppendCount(text, "Registered as known", counts.RegisteredAsKnown);
        AppendCount(text, "Unreadable files", counts.HashFailures);
        AppendCount(text, "Copy failures", counts.CopyFailed);
        AppendCount(text, "Name collisions", counts.NameCollisions);
        AppendCount(text, "Not copied (interrupted)", counts.NotCopiedDueToInterruption);
    }

    private static void AppendList<T>(StringBuilder text, string title, IReadOnlyList<T> items, Func<T, string> format, bool showWhenEmpty)
    {
        if (items.Count == 0 && !showWhenEmpty)
        {
            return;
        }

        text.AppendLine();
        text.AppendLine($"{title} ({DisplayFormat.Count(items.Count)}):");
        if (items.Count == 0)
        {
            text.AppendLine("  none");
            return;
        }

        foreach (T item in items)
        {
            text.AppendLine("  " + format(item));
        }
    }

    private static void AppendValue(StringBuilder text, string label, string value) =>
        text.AppendLine($"{(label + ":").PadRight(LabelWidth)}{value}");

    private static void AppendCount(StringBuilder text, string label, int value) =>
        text.AppendLine($"  {(label + ":").PadRight(LabelWidth)}{DisplayFormat.Count(value),10}");
}
