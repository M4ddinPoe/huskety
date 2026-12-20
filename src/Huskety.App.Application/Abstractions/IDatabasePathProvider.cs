namespace Huskety.App.Application.Abstractions;

/// <summary>Liefert den Ort der lokalen Datenbankdatei; jeder Kopf (Desktop, Android) darf ihn festlegen.</summary>
public interface IDatabasePathProvider
{
    string DatabasePath { get; }
}
