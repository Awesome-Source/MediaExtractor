using MediaExtractor.Reporting;

namespace MediaExtractor.Copying;

/// <summary>
/// Executes the copy plan file by file. A failure of one file is logged and does not stop
/// the run. On cancellation the current file is finished and the remaining ones are skipped.
/// </summary>
public sealed class CopyStage(TargetPathResolver resolver, FileCopier copier, IOutput output)
{
    public CopyStageResult Run(IReadOnlyList<CopyJob> jobs, ProgressTracker progress, CancellationToken cancellationToken)
    {
        var result = new CopyStageResult();
        foreach (CopyJob job in jobs)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                result.Results.Add(new CopyResult(job, CopyStatus.NotCopied, null, "run interrupted"));
                continue;
            }

            result.Results.Add(CopyOne(job, result.NameCollisions));
            progress.FileCompleted(job.Source.File.Size);
        }

        progress.Finish();
        return result;
    }

    private CopyResult CopyOne(CopyJob job, List<NameCollision> collisions)
    {
        string sourcePath = job.Source.File.FullPath;
        string? targetPath = null;
        try
        {
            TargetResolution resolution = resolver.Resolve(job.PlannedPath, job.Source.Sha256);
            targetPath = resolution.TargetPath;
            if (!string.Equals(targetPath, job.PlannedPath, StringComparison.Ordinal))
            {
                collisions.Add(new NameCollision(sourcePath, job.PlannedPath, targetPath));
                output.Warning($"Name collision: '{job.PlannedPath}' exists with different content; using '{targetPath}'.");
            }

            if (resolution.AlreadyPresent)
            {
                return new CopyResult(job, CopyStatus.AlreadyPresent, targetPath, null);
            }

            string? error = copier.CopyVerified(job.Source.File, job.Source.Sha256, targetPath);
            if (error is null)
            {
                return new CopyResult(job, CopyStatus.Copied, targetPath, null);
            }

            output.Error($"Copy failed for '{sourcePath}': {error}");
            return new CopyResult(job, CopyStatus.Failed, targetPath, error);
        }
        catch (Exception ex)
        {
            output.Error($"Copy failed for '{sourcePath}': {ex.Message}");
            return new CopyResult(job, CopyStatus.Failed, targetPath, ex.Message);
        }
    }
}
