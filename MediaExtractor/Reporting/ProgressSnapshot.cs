namespace MediaExtractor.Reporting;

/// <summary>The state of a file operation at one point in time.</summary>
/// <param name="Label">What is being done, see <see cref="ProgressLabels"/>.</param>
/// <param name="Done">Files processed so far.</param>
/// <param name="Total">Files to process in total.</param>
/// <param name="Bytes">Bytes processed so far.</param>
/// <param name="IsFinal">True for the last report of the operation.</param>
public readonly record struct ProgressSnapshot(string Label, long Done, long Total, long Bytes, TimeSpan Elapsed, bool IsFinal);
