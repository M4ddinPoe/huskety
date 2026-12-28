namespace Huskety.Server.Application.Abstractions;

/// <summary>Hoert auf neu gespeicherte Aenderungen in der Datenbank und gibt sie an <see cref="IChangeFeed"/> weiter.</summary>
public interface IChangeListener
{
    /// <summary>Laeuft bis zum Abbruch und verbindet sich nach einer Unterbrechung selbst wieder.</summary>
    Task RunAsync(CancellationToken cancellationToken);
}
