using System.Text.Json;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.State;

/// <summary>
/// Writes the state files: sorted for stable diffs and written atomically with
/// <see cref="AtomicFileWriter"/>, so a crash never leaves a half-written state file.
/// Callers must back the files up first (see <see cref="StateBackup"/>).
/// </summary>
public sealed class StateFileWriter(IFileSystem fileSystem)
{
    private readonly AtomicFileWriter writer = new(fileSystem);

    public void WriteKnown(string path, KnownFilesDocument document)
    {
        document.Files.Sort(static (a, b) => Compare(a.FirstSeenUtc, a.Sha256, b.FirstSeenUtc, b.Sha256));
        writer.Write(path, JsonSerializer.Serialize(document, JsonDefaults.Options));
    }

    public void WriteIgnored(string path, IgnoredFilesDocument document)
    {
        document.Files.Sort(static (a, b) => Compare(a.AddedUtc, a.Sha256, b.AddedUtc, b.Sha256));
        writer.Write(path, JsonSerializer.Serialize(document, JsonDefaults.Options));
    }

    private static int Compare(DateTime firstTime, string firstSha256, DateTime secondTime, string secondSha256)
    {
        int byTime = firstTime.CompareTo(secondTime);
        return byTime != 0 ? byTime : string.CompareOrdinal(firstSha256, secondSha256);
    }
}
