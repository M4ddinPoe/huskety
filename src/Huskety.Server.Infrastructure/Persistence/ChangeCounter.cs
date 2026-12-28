using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class ChangeCounter(HusketyDbContext db) : IChangeCounter
{
    public Task<long> LatestAsync(Guid ownerId, CancellationToken cancellationToken) =>
        db.Users
            .Where(user => user.Id == ownerId)
            .Select(user => EF.Property<long>(user, ChangeNumbers.Counter))
            .FirstOrDefaultAsync(cancellationToken);
}
