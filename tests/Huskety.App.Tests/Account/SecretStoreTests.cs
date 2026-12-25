using System.Security.Cryptography;
using Huskety.App.Infrastructure.Account;

namespace Huskety.App.Tests.Account;

public sealed class SecretStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "huskety-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Store_Datei_SpeichertLaedtUndEntfernt()
    {
        var store = new FileSecretStore(Path.Combine(_folder, "secrets.json"));

        store.Store("token", "geheim");
        var loaded = store.Load("token");
        store.Remove("token");

        Assert.Equal("geheim", loaded);
        Assert.Null(store.Load("token"));
    }

    [Fact]
    public void Store_DateiUnterUnix_HatNurRechteFuerDenNutzer()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var path = Path.Combine(_folder, "secrets.json");

        new FileSecretStore(path).Store("token", "geheim");

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
    }

    [Fact]
    public void Store_ProtectedStore_LegtNurVerschluesseltesAb()
    {
        var path = Path.Combine(_folder, "secrets.dpapi.json");
        var store = new ProtectedSecretStore(new FileSecretStore(path), new ReversingProtector());

        store.Store("token", "geheim");

        Assert.DoesNotContain("geheim", File.ReadAllText(path), StringComparison.Ordinal);
        Assert.Equal("geheim", store.Load("token"));
    }

    [Fact]
    public void Load_FallbackStore_WechseltBeiFehlerAufDieDateiUndMeldetEs()
    {
        var file = new FileSecretStore(Path.Combine(_folder, "secrets.json"));
        var store = new FallbackSecretStore(new BrokenStore(), file);

        store.Store("token", "geheim");

        Assert.True(store.IsFileFallback);
        Assert.Equal("geheim", store.Load("token"));
    }

    private sealed class ReversingProtector : IBlobProtector
    {
        public byte[] Protect(byte[] data) => [.. data.Reverse()];

        public byte[] Unprotect(byte[] data) => [.. data.Reverse()];
    }

    private sealed class BrokenStore : Huskety.App.Application.Abstractions.ISecretStore
    {
        public bool IsFileFallback => false;

        public string? Load(string key) => throw new SecretStoreException("kein Dienst");

        public void Store(string key, string value) => throw new SecretStoreException("kein Dienst");

        public void Remove(string key) => throw new SecretStoreException("kein Dienst");
    }
}
