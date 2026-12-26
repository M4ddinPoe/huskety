using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;

namespace Huskety.App.Tests.Account;

public sealed class SecretToolStoreTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task RemoveAsync_Exit1OhneFehlerausgabe_GiltAlsErfolg()
    {
        var store = new SecretToolStore(new StubRunner(new SecretToolResult(1, string.Empty, string.Empty)));

        await store.RemoveAsync("token", _ct);
    }

    [Fact]
    public async Task RemoveAsync_Exit1MitFehlerausgabe_MeldetSecretStoreException()
    {
        var store = new SecretToolStore(new StubRunner(new SecretToolResult(1, string.Empty, "kein Dienst")));

        await Assert.ThrowsAsync<SecretStoreException>(() => store.RemoveAsync("token", _ct));
    }

    [Fact]
    public async Task LoadAsync_Exit1OhneFehlerausgabe_GibtNullZurueck()
    {
        var store = new SecretToolStore(new StubRunner(new SecretToolResult(1, string.Empty, string.Empty)));

        Assert.Null(await store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task LoadAsync_Exit1MitFehlerausgabe_MeldetSecretStoreException()
    {
        var store = new SecretToolStore(new StubRunner(new SecretToolResult(1, string.Empty, "kein Dienst")));

        await Assert.ThrowsAsync<SecretStoreException>(() => store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task LoadAsync_Erfolg_EntferntDasZeilenende()
    {
        var store = new SecretToolStore(new StubRunner(new SecretToolResult(0, "geheim\n", string.Empty)));

        Assert.Equal("geheim", await store.LoadAsync("token", _ct));
    }

    [Fact]
    public async Task StoreAsync_Exit1OhneFehlerausgabe_MeldetSecretStoreException()
    {
        var store = new SecretToolStore(new StubRunner(new SecretToolResult(1, string.Empty, string.Empty)));

        await Assert.ThrowsAsync<SecretStoreException>(() => store.StoreAsync("token", "geheim", _ct));
    }

    [Fact]
    public async Task StoreAsync_Erfolg_GibtGeheimnisUeberStandardeingabeNichtUeberArgumente()
    {
        var runner = new StubRunner(new SecretToolResult(0, string.Empty, string.Empty));
        var store = new SecretToolStore(runner);

        await store.StoreAsync("token", "geheim", _ct);

        Assert.Equal("geheim", runner.LastInput);
        Assert.DoesNotContain("geheim", runner.LastArguments!);
    }

    [Fact]
    public async Task RemoveAsync_FallbackMitTokenNurInDerDatei_MeldetKeinenFehler()
    {
        var folder = Path.Combine(Path.GetTempPath(), "huskety-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var file = new FileSecretStore(Path.Combine(folder, "secrets.json"));
            await file.StoreAsync("token", "in-der-datei", _ct);
            var store = new FallbackSecretStore(new SecretToolStore(new StubRunner(new SecretToolResult(1, string.Empty, string.Empty))), file);

            await store.RemoveAsync("token", _ct);

            Assert.Null(await file.LoadAsync("token", _ct));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private sealed class StubRunner(SecretToolResult result) : ISecretToolRunner
    {
        public string[]? LastArguments { get; private set; }

        public string? LastInput { get; private set; }

        public Task<SecretToolResult> RunAsync(string[] arguments, string? input, CancellationToken cancellationToken)
        {
            LastArguments = arguments;
            LastInput = input;
            return Task.FromResult(result);
        }
    }
}
