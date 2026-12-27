using System.Security.Cryptography;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;

namespace Huskety.App.Tests.Account;

public sealed class SecretStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "huskety-test-" + Guid.NewGuid().ToString("N"));
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public async Task StoreAsync_Datei_SpeichertLaedtUndEntfernt()
    {
        var store = new FileSecretStore(Path.Combine(_folder, "secrets.json"));

        await store.StoreAsync("token", "geheim", _ct);
        var loaded = await store.LoadAsync("token", _ct);
        await store.RemoveAsync("token", _ct);

        Assert.Equal("geheim", loaded);
        Assert.Null(await store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task StoreAsync_DateiUnterUnix_HatNurRechteFuerDenNutzer()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var path = Path.Combine(_folder, "secrets.json");

        await new FileSecretStore(path).StoreAsync("token", "geheim", _ct);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public async Task LoadAsync_BeschaedigteDatei_MeldetFehlerStattKeinToken()
    {
        var path = Path.Combine(_folder, "secrets.json");
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(path, "{ kaputt", _ct);

        await Assert.ThrowsAsync<SecretStoreException>(() => new FileSecretStore(path).LoadAsync("token", _ct));
    }

    [Fact]
    public async Task LoadAsync_BereitsAbgebrochen_WirftOperationCanceled()
    {
        var store = new FileSecretStore(Path.Combine(_folder, "secrets.json"));
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.LoadAsync("token", cancellation.Token));
    }

    [Fact]
    public async Task StoreAsync_ProtectedStore_LegtNurVerschluesseltesAb()
    {
        var path = Path.Combine(_folder, "secrets.dpapi.json");
        var store = new ProtectedSecretStore(new FileSecretStore(path), new ReversingProtector());

        await store.StoreAsync("token", "geheim", _ct);

        Assert.DoesNotContain("geheim", await File.ReadAllTextAsync(path, _ct), StringComparison.Ordinal);
        Assert.Equal("geheim", await store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task StoreAsync_ProtectedStoreMitDefektemSchutz_MeldetSecretStoreException()
    {
        var store = new ProtectedSecretStore(new FileSecretStore(Path.Combine(_folder, "s.json")), new FailingProtector());

        await Assert.ThrowsAsync<SecretStoreException>(() => store.StoreAsync("token", "geheim", _ct));
    }

    [Fact]
    public async Task StoreAsync_FallbackStoreOhnePrimary_NutztDieDateiUndMeldetEs()
    {
        var file = new FileSecretStore(Path.Combine(_folder, "secrets.json"));
        var store = new FallbackSecretStore(new SwitchableStore { Down = true }, file);

        await store.StoreAsync("token", "geheim", _ct);

        Assert.True(store.IsFileFallback);
        Assert.Equal("geheim", await store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task LoadAsync_PrimaryFaelltVoruebergehendAus_LiestDanachWiederAusDemPrimary()
    {
        var primary = new SwitchableStore();
        var store = new FallbackSecretStore(primary, new FileSecretStore(Path.Combine(_folder, "secrets.json")));
        await store.StoreAsync("token", "im-schluesselbund", _ct);

        primary.Down = true;
        var during = await store.LoadAsync("token", _ct);
        primary.Down = false;
        var after = await store.LoadAsync("token", _ct);

        Assert.Null(during);
        Assert.Equal("im-schluesselbund", after);
        Assert.False(store.IsFileFallback);
    }

    [Fact]
    public async Task LoadAsync_TokenLiegtNurInDerDatei_WirdAuchBeiGesundemPrimaryGefunden()
    {
        var primary = new SwitchableStore { Down = true };
        var store = new FallbackSecretStore(primary, new FileSecretStore(Path.Combine(_folder, "secrets.json")));
        await store.StoreAsync("token", "in-der-datei", _ct);

        primary.Down = false;

        Assert.Equal("in-der-datei", await store.LoadAsync("token", _ct));
        Assert.True(store.IsFileFallback);
    }

    [Fact]
    public async Task StoreAsync_PrimaryWiederDa_RaeumtDieKopieInDerDateiAuf()
    {
        var file = new FileSecretStore(Path.Combine(_folder, "secrets.json"));
        var primary = new SwitchableStore { Down = true };
        var store = new FallbackSecretStore(primary, file);
        await store.StoreAsync("token", "alt", _ct);

        primary.Down = false;
        await store.StoreAsync("token", "neu", _ct);

        Assert.Null(await file.LoadAsync("token", _ct));
        Assert.Equal("neu", await store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task RemoveAsync_PrimaryFaelltAus_RaeumtDieDateiAufUndMeldetDenFehler()
    {
        var file = new FileSecretStore(Path.Combine(_folder, "secrets.json"));
        var primary = new SwitchableStore();
        var store = new FallbackSecretStore(primary, file);
        await file.StoreAsync("token", "in-der-datei", _ct);
        primary.Down = true;

        await Assert.ThrowsAsync<SecretStoreException>(() => store.RemoveAsync("token", _ct));

        Assert.Null(await file.LoadAsync("token", _ct));
    }

    private sealed class ReversingProtector : IBlobProtector
    {
        public byte[] Protect(byte[] data) => [.. data.Reverse()];

        public byte[] Unprotect(byte[] data) => [.. data.Reverse()];
    }

    private sealed class FailingProtector : IBlobProtector
    {
        public byte[] Protect(byte[] data) => throw new CryptographicException("kaputt");

        public byte[] Unprotect(byte[] data) => throw new CryptographicException("kaputt");
    }

    private sealed class SwitchableStore : ISecretStore
    {
        private readonly Dictionary<string, string> _values = [];

        public bool Down { get; set; }

        public bool IsFileFallback => false;

        public Task<string?> LoadAsync(string key, CancellationToken cancellationToken) =>
            Down ? throw new SecretStoreException("kein Dienst") : Task.FromResult(_values.GetValueOrDefault(key));

        public Task StoreAsync(string key, string value, CancellationToken cancellationToken)
        {
            Check();
            _values[key] = value;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken)
        {
            Check();
            _values.Remove(key);
            return Task.CompletedTask;
        }

        private void Check()
        {
            if (Down)
            {
                throw new SecretStoreException("kein Dienst");
            }
        }
    }
}
