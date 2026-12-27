namespace Huskety.App.Application.Abstractions;

/// <summary>Art eines fehlgeschlagenen Serveraufrufs, abgeleitet aus Status und Problem-<c>type</c>.</summary>
public enum ApiFailure
{
    None,
    Network,
    Unauthorized,
    InvalidCredentials,
    Locked,
    Validation,
    NotFound,

    /// <summary>Der Server verlangt zuerst einen Passwortwechsel (403 mit eigenem Problem-<c>type</c>).</summary>
    PasswordChangeRequired,
    Other,
}
