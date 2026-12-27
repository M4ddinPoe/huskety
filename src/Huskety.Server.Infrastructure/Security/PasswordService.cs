using Huskety.Server.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace Huskety.Server.Infrastructure.Security;

/// <summary>PBKDF2 ueber den PasswordHasher von ASP.NET Core Identity.</summary>
internal sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<object> _hasher = new();
    private readonly object _subject = new();
    private readonly string _dummyHash;

    public PasswordService() =>
        _dummyHash = _hasher.HashPassword(_subject, Guid.NewGuid().ToString("N"));

    public string Hash(string password) => _hasher.HashPassword(_subject, password);

    public bool Verify(string? hash, string password)
    {
        var result = _hasher.VerifyHashedPassword(_subject, hash ?? _dummyHash, password);
        return hash is not null && result != PasswordVerificationResult.Failed;
    }
}
