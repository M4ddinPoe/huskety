namespace Huskety.Server.Application.Auth;

/// <summary>Ausgang eines Passwortwechsels.</summary>
public enum PasswordChangeOutcome
{
    Changed,
    NewPasswordInvalid,
    CurrentPasswordWrong,
    TooManyAttempts,
}
