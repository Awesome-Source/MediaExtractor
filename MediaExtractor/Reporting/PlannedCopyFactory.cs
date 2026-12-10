using MediaExtractor.Classification;
using MediaExtractor.Configuration;
using MediaExtractor.Copying;
using MediaExtractor.Scanning;
using MediaExtractor.State;

namespace MediaExtractor.Reporting;

/// <summary>Builds the report entries of the copy plan, with the metadata that explains each file's classification.</summary>
public static class PlannedCopyFactory
{
    public static IEnumerable<PlannedCopy> Create(CopyPlan plan, FileStateIndex state) =>
        plan.Jobs.Select(job => Create(job, state));

    private static PlannedCopy Create(CopyJob job, FileStateIndex state)
    {
        ScannedFile file = job.Source.File;
        return new PlannedCopy(
            TargetDirectories.ConfigName(job.Category),
            file.FullPath,
            job.PlannedPath,
            new FileMetadata(file.FileName, file.Size, file.CreatedUtc, file.ModifiedUtc, job.Source.Sha256),
            ClassificationReason.Describe(job.Category, state.LastRunUtc),
            state.KnownEntriesWithFileName(file.FileName)
                .Select(entry => new FileMetadata(entry.FileName, entry.Size, entry.CreatedUtc, entry.ModifiedUtc, entry.Sha256))
                .ToList());
    }
}
