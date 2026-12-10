using MediaExtractor.Devices;

namespace MediaExtractor.Infrastructure;

/// <summary>
/// Sends each call to <paramref name="device"/> for <c>mtp://</c> paths and to <paramref name="local"/>
/// for all other paths. Operations with two paths are routed by their source path.
/// </summary>
public sealed class RoutingFileSystem(IFileSystem local, IFileSystem device) : IFileSystem
{
    public bool FileExists(string path) => For(path).FileExists(path);

    public bool DirectoryExists(string path) => For(path).DirectoryExists(path);

    public void CreateDirectory(string path) => For(path).CreateDirectory(path);

    public Stream OpenRead(string path) => For(path).OpenRead(path);

    public Stream CreateNew(string path) => For(path).CreateNew(path);

    public void CopyNoOverwrite(string sourcePath, string destinationPath) =>
        For(sourcePath).CopyNoOverwrite(sourcePath, destinationPath);

    public void Replace(string sourcePath, string destinationPath) =>
        For(sourcePath).Replace(sourcePath, destinationPath);

    public string ReadAllText(string path) => For(path).ReadAllText(path);

    public IReadOnlyList<FileSystemEntry> EnumerateEntries(string directory) => For(directory).EnumerateEntries(directory);

    public void SetCreationTimeUtc(string path, DateTime creationTimeUtc) => For(path).SetCreationTimeUtc(path, creationTimeUtc);

    public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) => For(path).SetLastWriteTimeUtc(path, lastWriteTimeUtc);

    private IFileSystem For(string path) => DevicePath.IsDevicePath(path) ? device : local;
}
