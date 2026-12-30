using Huskety.Contracts;

namespace Huskety.Server.Application.Ai;

/// <summary>Uebersetzt das Ergebnis einer Anfrage an den KI-Anbieter in den Problem-Type der API.</summary>
public static class AiProblems
{
    /// <summary><c>null</c> nach Erfolg. Ein unlesbarer Schluessel gilt wie ein abgelehnter.</summary>
    public static string? TypeOf(AiCheckResult result) => result switch
    {
        AiCheckResult.Succeeded => null,
        AiCheckResult.Unauthorized or AiCheckResult.KeyUnreadable => ProblemTypes.AiUnauthorized,
        AiCheckResult.Blocked => ProblemTypes.OutboundBlocked,
        _ => ProblemTypes.AiUnreachable,
    };
}
