using MediaExtractor.Infrastructure;

namespace MediaExtractor.State;

/// <summary>Creates timestamped backup copies of state files; never overwrites an existing backup.</summary>
public sealed class StateBackup(IFileSystem fileSystem)
{
    /// <summary>
    /// Copies e.g. known_files.json to &lt;backupDirectory&gt;/known_files_&lt;timestamp&gt;.json
    /// (with _2, _3, … appended if that name is taken) and returns the backup path.
    /// </summary>
    public string Create(string stateFilePath, string backupDirectory, string timestamp)
    {
        fileSystem.CreateDirectory(backupDirectory);
        string baseName = $"{Path.GetFileNameWithoutExtension(stateFilePath)}_{timestamp}";
        string backupPath = UniqueFileName.FindFree(fileSystem, backupDirectory, baseName, ".json");
        fileSystem.CopyNoOverwrite(stateFilePath, backupPath);
        return backupPath;
    }
}
