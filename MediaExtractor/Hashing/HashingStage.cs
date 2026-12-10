using System.Security;
using MediaExtractor.Infrastructure;
using MediaExtractor.Reporting;
using MediaExtractor.Scanning;

namespace MediaExtractor.Hashing;

/// <summary>
/// Hashes a list of files with progress reporting. Sequential by default (phones over MTP get
/// slower with parallel access); with parallelism &gt; 1 files are hashed concurrently, but the
/// result keeps the input order so "first occurrence wins" stays deterministic.
/// Stops after the current file(s) when cancellation is requested.
/// </summary>
public sealed class HashingStage(FileHasher hasher, IProgressSink progressSink, TimeProvider timeProvider)
{
    public HashingResult Run(
        IReadOnlyList<ScannedFile> files,
        string progressLabel,
        int progressInterval,
        int parallelism,
        CancellationToken cancellationToken)
    {
        var progress = new ProgressTracker(progressLabel, files.Count, progressInterval, progressSink, timeProvider);
        var hashes = new string?[files.Count];
        var errors = new string?[files.Count];

        if (parallelism <= 1)
        {
            for (int i = 0; i < files.Count && !cancellationToken.IsCancellationRequested; i++)
            {
                HashOne(files[i], i, hashes, errors, progress);
            }
        }
        else
        {
            var options = new ParallelOptions { MaxDegreeOfParallelism = parallelism };
            Parallel.For(0, files.Count, options, (i, state) =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    state.Stop();
                    return;
                }

                HashOne(files[i], i, hashes, errors, progress);
            });
        }

        progress.Finish();

        var hashed = new List<HashedFile>();
        var failures = new List<PathIssue>();
        for (int i = 0; i < files.Count; i++)
        {
            if (hashes[i] is { } sha256)
            {
                hashed.Add(new HashedFile(files[i], sha256));
            }
            else if (errors[i] is { } error)
            {
                failures.Add(new PathIssue(files[i].FullPath, error));
            }
        }

        return new HashingResult { Files = hashed, Failures = failures };
    }

    private void HashOne(ScannedFile file, int index, string?[] hashes, string?[] errors, ProgressTracker progress)
    {
        try
        {
            hashes[index] = hasher.ComputeSha256(file.FullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            errors[index] = ex.Message;
        }

        progress.FileCompleted(file.Size);
    }
}
