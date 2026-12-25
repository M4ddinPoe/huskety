using System.Reflection;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>Die App-Version aus <c>AssemblyInformationalVersion</c> (zentral als Version in Directory.Build.props).</summary>
internal sealed class AssemblyAppVersion : IAppVersionProvider
{
    public string Current { get; } =
        typeof(AssemblyAppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.0";
}
