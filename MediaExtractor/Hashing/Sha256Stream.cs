using System.Buffers;
using System.Security.Cryptography;

namespace MediaExtractor.Hashing;

/// <summary>Streaming SHA-256 over a stream, optionally copying the bytes to a second stream.</summary>
public static class Sha256Stream
{
    public const int BufferSize = 1024 * 1024;

    /// <summary>Reads <paramref name="input"/> to the end and returns its lower-case hex SHA-256.</summary>
    /// <param name="copyTo">If set, every byte read is also written to this stream.</param>
    public static string Compute(Stream input, Stream? copyTo = null)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        try
        {
            int read;
            while ((read = input.Read(buffer, 0, BufferSize)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                copyTo?.Write(buffer, 0, read);
            }

            copyTo?.Flush();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
