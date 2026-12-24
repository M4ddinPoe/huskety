namespace Huskety.Server.Application.Setup;

/// <summary>Haelt den Einrichtungscode im Speicher. Er gilt einmal und nur bis zum Neustart.</summary>
public interface ISetupCodeGate
{
    /// <summary>Erzeugt einen neuen Code und liefert ihn als <c>XXXX-XXXX-XXXX</c>. Ein alter Code verfaellt.</summary>
    string Issue();

    /// <summary>Prueft den Code. Bei Erfolg ist er verbraucht, nach 5 Fehlversuchen ist er bis zum Neustart gesperrt.</summary>
    SetupCodeCheck Redeem(string code);

    /// <summary>Macht den zuletzt verbrauchten Code wieder gueltig, wenn das Konto nicht gespeichert werden konnte.</summary>
    void Restore();
}
