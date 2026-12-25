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
    Other,
}
