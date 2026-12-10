namespace MediaExtractor.Devices;

/// <summary>The metadata of one shell item (a device, storage, folder or file).</summary>
/// <param name="Name">The file name including its extension; for folders the name Explorer shows.</param>
/// <param name="IsFileSystem">True for items backed by a file system path (drives, known folders); false for portable devices.</param>
/// <param name="CreatedUtc">Null when the device does not provide a creation time.</param>
internal sealed record ShellItemInfo(
    string Name,
    bool IsDirectory,
    bool IsFileSystem,
    long Size,
    DateTime? CreatedUtc,
    DateTime ModifiedUtc);
