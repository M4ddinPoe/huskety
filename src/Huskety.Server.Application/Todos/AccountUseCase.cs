using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;

namespace Huskety.Server.Application.Todos;

internal sealed class AccountUseCase(IUserRepository users, HusketySettings settings, TimeProvider time) : IAccountUseCase
{
    private const int _zoneNameMax = 100;
    private static readonly string[] _fields = ["timeZone"];

    public async Task<TodoResult<AccountResponse>> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        await users.FindByIdAsync(userId, cancellationToken) is { } user
            ? TodoResults.Ok(ToResponse(user))
            : TodoResults.NotFound<AccountResponse>();

    public async Task<TodoResult<AccountResponse>> PatchAsync(Guid userId, JsonElement patch, CancellationToken cancellationToken)
    {
        if (await users.FindByIdAsync(userId, cancellationToken) is not { } user)
        {
            return TodoResults.NotFound<AccountResponse>();
        }

        var errors = new FieldErrors();
        var zone = new PatchReader(patch, _fields, errors).Text("timeZone");
        if (zone.Present && !IsValid(zone.Value))
        {
            errors.Add("timeZone", "Must be an IANA time zone name like Europe/Berlin.");
        }

        if (errors.Any)
        {
            return errors.ToResult<AccountResponse>();
        }

        if (zone.Present)
        {
            user.ChangeTimeZone(zone.Value, time.GetUtcNow());
            await users.SaveAsync(cancellationToken);
        }

        return TodoResults.Ok(ToResponse(user));
    }

    private static bool IsValid(string? zone) => zone is null || (zone.Length <= _zoneNameMax && TimeZones.Find(zone) is not null);

    private AccountResponse ToResponse(User user) =>
        new(user.TimeZone, TimeZones.Effective(user.TimeZone, settings.DefaultTimeZone).Id);
}
