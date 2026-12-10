using System.Buffers;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using IComStream = System.Runtime.InteropServices.ComTypes.IStream;

namespace MediaExtractor.Devices;

/// <summary>
/// A read-only, forward-only <see cref="Stream"/> over a COM IStream (the content of a file on
/// a device). The COM stream is only touched on the <see cref="ShellThread"/> that created it.
/// Disposing releases the COM stream at once, which frees the device handle.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class ComReadStream : Stream
{
    private readonly ShellThread shell;
    private IComStream? stream;
    private IntPtr bytesRead;

    public ComReadStream(IComStream stream, ShellThread shell)
    {
        this.stream = stream;
        this.shell = shell;
        bytesRead = Marshal.AllocHGlobal(sizeof(int));
    }

    public override bool CanRead => stream is not null;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        ValidateBufferArguments(buffer, offset, count);
        IComStream source = stream ?? throw new ObjectDisposedException(nameof(ComReadStream));
        if (count == 0)
        {
            return 0;
        }

        if (offset == 0)
        {
            return ReadInto(source, buffer, count);
        }

        // IStream.Read always fills from the start of the array.
        byte[] temporary = ArrayPool<byte>.Shared.Rent(count);
        try
        {
            int read = ReadInto(source, temporary, count);
            Buffer.BlockCopy(temporary, 0, buffer, offset, read);
            return read;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(temporary);
        }
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (stream is { } source)
        {
            stream = null;
            shell.Invoke(() => ShellNative.Release(source));
        }

        if (bytesRead != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(bytesRead);
            bytesRead = IntPtr.Zero;
        }

        base.Dispose(disposing);
    }

    private int ReadInto(IComStream source, byte[] target, int count) => shell.Invoke(() =>
    {
        try
        {
            source.Read(target, count, bytesRead);
            return Marshal.ReadInt32(bytesRead);
        }
        catch (Exception ex) when (ShellErrors.IsShellError(ex))
        {
            throw ShellErrors.ToIOException(ex);
        }
    });
}
