namespace Huskety.App.Application.Abstractions;

/// <summary>Nicht geheime Kontodaten dieses Geraets: Serveradresse, Name und ob die Anmeldung abgelaufen ist.</summary>
public interface IAccountSettings
{
    /// <summary>Adresse des Servers; null im lokalen Modus.</summary>
    string? ServerAddress { get; }

    string? UserName { get; }

    /// <summary>Das Token wurde vom Server abgelehnt; die App arbeitet offline weiter und bittet um neue Anmeldung.</summary>
    bool SessionExpired { get; }

    void SaveAccount(string serverAddress, string userName);

    void SetSessionExpired(bool expired);

    void Clear();
}
