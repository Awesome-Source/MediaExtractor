namespace MediaExtractor.State;

/// <summary>The state folder of one profile: its state files and their backups.</summary>
public sealed record ProfileStatePaths(string Directory)
{
    public const string BackupFolderName = "backup";

    public string KnownPath => Path.Combine(Directory, StateFiles.KnownFileName);

    public string IgnoredPath => Path.Combine(Directory, StateFiles.IgnoredFileName);

    public string BackupDirectory => Path.Combine(Directory, BackupFolderName);
}
