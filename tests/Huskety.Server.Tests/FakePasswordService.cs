using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests;

/// <summary>Schneller Ersatz fuer PBKDF2.</summary>
internal sealed class FakePasswordService : IPasswordService
{
    public string Hash(string password) => "hash:" + password;

    public bool Verify(string? hash, string password) => hash == Hash(password);
}
