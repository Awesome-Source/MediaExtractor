using System.Runtime.InteropServices;

namespace MediaExtractor.Devices;

// COM declarations of the Windows Shell interfaces used to browse the "This PC" namespace.
// Only the methods MediaExtractor calls are typed precisely; the others keep their vtable slot.

/// <summary>SIGDN: the forms of an item's name returned by IShellItem.GetDisplayName.</summary>
internal enum Sigdn : uint
{
    NormalDisplay = 0x00000000,
}

/// <summary>PROPERTYKEY: identifies a shell property such as System.Size.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly struct PropertyKey(Guid formatId, uint propertyId)
{
    public readonly Guid FormatId = formatId;
    public readonly uint PropertyId = propertyId;
}

/// <summary>IShellItem2, including the IShellItem methods it inherits (in vtable order).</summary>
[ComImport]
[Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem2
{
    // IShellItem
    void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);

    void GetParent(out IntPtr ppsi);

    void GetDisplayName(Sigdn sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);

    void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);

    void Compare(IntPtr psi, uint hint, out int piOrder);

    // IShellItem2
    void GetPropertyStore(int flags, ref Guid riid, out IntPtr ppv);

    void GetPropertyStoreWithCreateObject(int flags, IntPtr punkCreateObject, ref Guid riid, out IntPtr ppv);

    void GetPropertyStoreForKeys(IntPtr rgKeys, uint cKeys, int flags, ref Guid riid, out IntPtr ppv);

    void GetPropertyDescriptionList(ref PropertyKey keyType, ref Guid riid, out IntPtr ppv);

    void Update(IntPtr pbc);

    void GetProperty(ref PropertyKey key, IntPtr ppropvar);

    void GetCLSID(ref PropertyKey key, out Guid pclsid);

    [PreserveSig]
    int GetFileTime(ref PropertyKey key, out long pft);

    [PreserveSig]
    int GetInt32(ref PropertyKey key, out int pi);

    [PreserveSig]
    int GetString(ref PropertyKey key, [MarshalAs(UnmanagedType.LPWStr)] out string? ppsz);

    [PreserveSig]
    int GetUInt32(ref PropertyKey key, out uint pui);

    [PreserveSig]
    int GetUInt64(ref PropertyKey key, out ulong pull);

    [PreserveSig]
    int GetBool(ref PropertyKey key, out int pf);
}

/// <summary>IEnumShellItems: enumerates the children of a shell folder.</summary>
[ComImport]
[Guid("70629033-e363-4a28-a567-0db78006e6d7")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEnumShellItems
{
    [PreserveSig]
    int Next(uint celt, [MarshalAs(UnmanagedType.Interface)] out object? rgelt, out uint pceltFetched);

    void Skip(uint celt);

    void Reset();

    void Clone(out IntPtr ppenum);
}
