using System.Runtime.InteropServices;

namespace Huskety.App.Infrastructure.Account;

/// <summary>Security.framework (macOS-Schluesselbund) per P/Invoke, ohne Zusatzpaket.</summary>
internal static partial class KeychainNative
{
    private const string _security = "/System/Library/Frameworks/Security.framework/Security";
    private const string _coreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    [LibraryImport(_security)]
    public static partial int SecKeychainAddGenericPassword(
        IntPtr keychain,
        uint serviceLength,
        [In] byte[] service,
        uint accountLength,
        [In] byte[] account,
        uint passwordLength,
        [In] byte[] password,
        out IntPtr item);

    [LibraryImport(_security)]
    public static partial int SecKeychainFindGenericPassword(
        IntPtr keychain,
        uint serviceLength,
        [In] byte[] service,
        uint accountLength,
        [In] byte[] account,
        out uint passwordLength,
        out IntPtr password,
        out IntPtr item);

    [LibraryImport(_security)]
    public static partial int SecKeychainItemFreeContent(IntPtr attributes, IntPtr data);

    [LibraryImport(_security)]
    public static partial int SecKeychainItemDelete(IntPtr item);

    [LibraryImport(_coreFoundation)]
    public static partial void CFRelease(IntPtr value);
}
