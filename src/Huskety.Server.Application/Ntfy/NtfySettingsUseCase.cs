using Huskety.Contracts;
using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ntfy;

internal sealed class NtfySettingsUseCase(
    INtfySettingsStore store, ISecretProtector protector, INtfyClient client, HusketySettings settings, TimeProvider time)
    : INtfySettingsUseCase
{
    public async Task<TodoResult<NtfySettingsResponse>> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        await store.FindAsync(userId, cancellationToken) is { } found
            ? TodoResults.Ok(ToResponse(found))
            : TodoResults.NotFound<NtfySettingsResponse>();

    public async Task<TodoResult<NtfySettingsResponse>> PutAsync(
        Guid userId, NtfySettingsRequest request, CancellationToken cancellationToken)
    {
        var errors = NtfySettingsRules.Validate(request, settings.NtfyDefaultUrl is not null);
        if (errors.Any)
        {
            return errors.ToResult<NtfySettingsResponse>();
        }

        var topic = request.Topic!;
        var hideTitle = request.HideTitle ?? false;
        var now = time.GetUtcNow();
        var entry = await store.FindAsync(userId, cancellationToken)
            ?? NtfySettings.Create(userId, request.ServerUrl, topic, hideTitle, now);
        entry.Change(request.ServerUrl, topic, hideTitle, now);
        if (request.Token is { } token)
        {
            entry.ChangeToken(token.Length == 0 ? null : protector.Protect(token));
        }

        await store.UpsertAsync(entry, keepToken: request.Token is null, cancellationToken);
        return TodoResults.Ok(ToResponse(entry));
    }

    public async Task<TodoOutcome> DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        await store.DeleteAsync(userId, cancellationToken) ? TodoOutcome.Ok : TodoOutcome.NotFound;

    public async Task<NtfyTestOutcome> TestAsync(Guid userId, NtfyText text, CancellationToken cancellationToken)
    {
        if (await store.FindAsync(userId, cancellationToken) is not { } found)
        {
            return NtfyTestOutcome.NotFound;
        }

        if (EffectiveUrl(found) is not { } url)
        {
            return NtfyTestOutcome.NoServerUrl;
        }

        var result = await SendAsync(found, new NtfyMessage(url, found.Topic, null, text.Title, text.Body), cancellationToken);
        await store.RecordErrorAsync(userId, ErrorOf(result), cancellationToken);
        return result switch
        {
            NtfySendResult.Sent => NtfyTestOutcome.Sent,
            NtfySendResult.Unauthorized => NtfyTestOutcome.Unauthorized,
            NtfySendResult.Blocked => NtfyTestOutcome.Blocked,
            _ => NtfyTestOutcome.Unreachable,
        };
    }

    // Laesst sich ein gespeichertes Token nicht mehr entschluesseln (Schluessel verloren), wird nichts ohne Token gesendet.
    private Task<NtfySendResult> SendAsync(NtfySettings found, NtfyMessage message, CancellationToken cancellationToken)
    {
        if (found.ProtectedToken is not { } protectedToken)
        {
            return client.SendAsync(message, cancellationToken);
        }

        return protector.Unprotect(protectedToken) is { } token
            ? client.SendAsync(message with { Token = token }, cancellationToken)
            : Task.FromResult(NtfySendResult.Unauthorized);
    }

    private static string? ErrorOf(NtfySendResult result) => result switch
    {
        NtfySendResult.Sent => null,
        NtfySendResult.Unauthorized => ProblemTypes.NtfyUnauthorized,
        NtfySendResult.Blocked => ProblemTypes.OutboundBlocked,
        _ => ProblemTypes.NtfyUnreachable,
    };

    private Uri? EffectiveUrl(NtfySettings found) =>
        found.ServerUrl is { } own ? new Uri(own, UriKind.Absolute) : settings.NtfyDefaultUrl;

    private NtfySettingsResponse ToResponse(NtfySettings found) => new(
        found.ServerUrl,
        EffectiveUrl(found)?.OriginalString,
        found.Topic,
        found.ProtectedToken is not null,
        found.HideTitle,
        found.LastError);
}
