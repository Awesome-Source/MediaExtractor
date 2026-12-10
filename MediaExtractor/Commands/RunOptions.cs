namespace MediaExtractor.Commands;

/// <summary>Options of the run command.</summary>
/// <param name="DryRun">Scan, hash and report, but copy nothing and write no state file.</param>
/// <param name="Parallelism">Number of files hashed concurrently (1 = sequential, best for phones).</param>
public sealed record RunOptions(bool DryRun = false, int Parallelism = 1);
