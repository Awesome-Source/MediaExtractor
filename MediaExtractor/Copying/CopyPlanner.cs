using MediaExtractor.Classification;
using MediaExtractor.Configuration;
using MediaExtractor.Hashing;

namespace MediaExtractor.Copying;

/// <summary>
/// Classifies hashed source files and builds the copy plan. Unknown content that occurs more
/// than once is copied only once: the first occurrence wins, the others are listed as duplicates.
/// </summary>
public static class CopyPlanner
{
    public static CopyPlan Create(
        IEnumerable<HashedFile> files,
        IClassificationLookup lookup,
        DateTime? cutoffUtc,
        TargetDirectories targets)
    {
        var plan = new CopyPlan();
        var firstOccurrences = new Dictionary<string, HashedFile>(StringComparer.Ordinal);

        foreach (HashedFile file in files)
        {
            FileCategory category = FileClassifier.Classify(file.Sha256, file.File.FileName, file.File.ModifiedUtc, lookup, cutoffUtc);
            if (category == FileCategory.Ignored)
            {
                plan.IgnoredCount++;
                continue;
            }

            if (category == FileCategory.Known)
            {
                plan.KnownCount++;
                continue;
            }

            if (firstOccurrences.TryGetValue(file.Sha256, out HashedFile? first))
            {
                plan.Duplicates.Add(new DuplicateFile(file.File.FullPath, first.File.FullPath, file.Sha256));
                continue;
            }

            firstOccurrences.Add(file.Sha256, file);
            string plannedPath = Path.Combine(targets.For(category), file.File.SourceName, file.File.RelativePath);
            plan.Jobs.Add(new CopyJob(file, category, plannedPath));
        }

        return plan;
    }
}
