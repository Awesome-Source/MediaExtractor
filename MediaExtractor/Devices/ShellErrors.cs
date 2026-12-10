using System.Runtime.InteropServices;

namespace MediaExtractor.Devices;

/// <summary>
/// Classifies errors raised by Windows Shell calls. A failed HRESULT surfaces as COMException or,
/// for some codes, as ArgumentException, InvalidCastException and so on. They become
/// <see cref="IOException"/>, which the callers report per file instead of aborting.
/// </summary>
internal static class ShellErrors
{
    public static bool IsShellError(Exception ex) =>
        ex is COMException
            or InvalidComObjectException
            or InvalidCastException
            or ArgumentException
            or NotImplementedException;

    public static IOException ToIOException(Exception ex) => new(ex.Message, ex);
}
