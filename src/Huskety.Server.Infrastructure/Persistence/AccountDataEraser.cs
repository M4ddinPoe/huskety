using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Loescht das Konto. Alle Daten des Kontos haengen per Fremdschluessel mit Cascade daran (u. a. Sitzungen, ntfy-Anbindung).
/// Neue Tabellen mit Nutzerdaten muessen dasselbe tun oder hier ergaenzt werden.
/// </summary>
internal sealed class AccountDataEraser(HusketyDbContext db) : IAccountDataEraser
{
    public Task EraseAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.Where(user => user.Id == userId).ExecuteDeleteAsync(cancellationToken);
}
