namespace Huskety.Poc.Handwriting;

/// <summary>Einstellungen des PoC aus dem Abschnitt "Recognition" der AppSettings.</summary>
internal sealed record PocSettings(
    Uri Endpoint,
    string Model,
    string ApiKey,
    string Prompt,
    bool JsonMode,
    string PhotosDirectory,
    string OutputDirectory);
