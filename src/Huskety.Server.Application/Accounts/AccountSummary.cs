using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Accounts;

/// <summary>Zeile der Kontenliste. Enthaelt nie Inhalte von Aufgaben.</summary>
public sealed record AccountSummary(
    Guid Id,
    string UserName,
    UserRole Role,
    bool IsLocked,
    bool MustChangePassword,
    DateTimeOffset CreatedAt);
