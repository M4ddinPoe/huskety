namespace Huskety.App.Application.Abstractions;

/// <summary>Die Version dieser App (AssemblyInformationalVersion).</summary>
public interface IAppVersionProvider
{
    string Current { get; }
}
