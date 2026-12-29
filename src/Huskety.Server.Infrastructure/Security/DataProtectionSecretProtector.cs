using System.Security.Cryptography;
using Huskety.Server.Application.Abstractions;
using Microsoft.AspNetCore.DataProtection;

namespace Huskety.Server.Infrastructure.Security;

/// <summary>Verschluesselt Geheimnisse mit ASP.NET Data Protection. Die Schluessel liegen in <see cref="SecretKeys.Directory"/>.</summary>
internal sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    // Eigener Zweck, damit diese Werte nicht mit anderen Data-Protection-Nutzern (z. B. dem Verwaltungs-Cookie) austauschbar sind.
    private const string _purpose = "Huskety.Secrets.v1";

    private readonly IDataProtector _protector = provider.CreateProtector(_purpose);

    public string Protect(string secret) => _protector.Protect(secret);

    public string? Unprotect(string protectedSecret)
    {
        try
        {
            return _protector.Unprotect(protectedSecret);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
