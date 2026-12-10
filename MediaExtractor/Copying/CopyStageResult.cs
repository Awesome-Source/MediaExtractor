namespace MediaExtractor.Copying;

/// <summary>The outcome of the copy step.</summary>
public sealed class CopyStageResult
{
    /// <summary>One result per copy job, in plan order.</summary>
    public List<CopyResult> Results { get; } = [];

    public List<NameCollision> NameCollisions { get; } = [];

    public IEnumerable<CopyResult> WithStatus(CopyStatus status) => Results.Where(r => r.Status == status);
}
