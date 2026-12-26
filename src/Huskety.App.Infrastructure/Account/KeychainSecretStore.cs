using System.Runtime.InteropServices;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>macOS-Schluesselbund: ein generisches Kennwort je Schluessel. Fehler: <see cref="SecretStoreException"/>.</summary>
internal sealed class KeychainSecretStore : ISecretStore
{
    private const int _notFound = -25300;
    private static readonly byte[] _service = Encoding.UTF8.GetBytes("Huskety");

    public bool IsFileFallback => false;

    public Task<string?> LoadAsync(string key, CancellationToken cancellationToken) =>
        SecretStoreTimeout.RunAsync(() => Load(key), cancellationToken);

    public Task StoreAsync(string key, string value, CancellationToken cancellationToken) =>
        SecretStoreTimeout.RunAsync(() => Run(() => Store(key, value)), cancellationToken);

    public Task RemoveAsync(string key, CancellationToken cancellationToken) =>
        SecretStoreTimeout.RunAsync(() => Run(() => Remove(key)), cancellationToken);

    private static bool Run(Action action)
    {
        action();
        return true;
    }

    private static string? Load(string key)
    {
        var account = Encoding.UTF8.GetBytes(key);
        var status = KeychainNative.SecKeychainFindGenericPassword(
            IntPtr.Zero, (uint)_service.Length, _service, (uint)account.Length, account, out var length, out var data, out var item);
        if (status == _notFound)
        {
            return null;
        }

        Check(status);
        try
        {
            var bytes = new byte[length];
            Marshal.Copy(data, bytes, 0, bytes.Length);
            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            _ = KeychainNative.SecKeychainItemFreeContent(IntPtr.Zero, data);
            KeychainNative.CFRelease(item);
        }
    }

    private static void Store(string key, string value)
    {
        Remove(key);
        var account = Encoding.UTF8.GetBytes(key);
        var password = Encoding.UTF8.GetBytes(value);
        var status = KeychainNative.SecKeychainAddGenericPassword(
            IntPtr.Zero, (uint)_service.Length, _service, (uint)account.Length, account, (uint)password.Length, password, out var item);
        Check(status);
        if (item != IntPtr.Zero)
        {
            KeychainNative.CFRelease(item);
        }
    }

    private static void Remove(string key)
    {
        var account = Encoding.UTF8.GetBytes(key);
        var status = KeychainNative.SecKeychainFindGenericPassword(
            IntPtr.Zero, (uint)_service.Length, _service, (uint)account.Length, account, out _, out var data, out var item);
        if (status == _notFound)
        {
            return;
        }

        Check(status);
        try
        {
            _ = KeychainNative.SecKeychainItemFreeContent(IntPtr.Zero, data);
            Check(KeychainNative.SecKeychainItemDelete(item));
        }
        finally
        {
            KeychainNative.CFRelease(item);
        }
    }

    private static void Check(int status)
    {
        if (status != 0)
        {
            throw new SecretStoreException("Schluesselbund-Fehler " + status);
        }
    }
}
