using Huskety.Contracts;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ai;

/// <summary>Ergebnis von PUT /api/v1/account/ai: abgelehnt, weil der Admin eigene Zugaenge abgeschaltet hat, sonst <see cref="Saved"/>.</summary>
public sealed record AccountAiPutResult(bool OwnDisabled, TodoResult<AccountAiResponse>? Saved)
{
    public static AccountAiPutResult Disabled { get; } = new(OwnDisabled: true, Saved: null);

    public static AccountAiPutResult From(TodoResult<AccountAiResponse> saved) => new(OwnDisabled: false, saved);
}
