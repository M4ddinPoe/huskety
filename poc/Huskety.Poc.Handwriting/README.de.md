# PoC: Handschrift-Erkennung mit Mistral

[English](README.md) · **Deutsch**

Wegwerf-Prototyp, um die Erkennung fotografierter Zettel an echter Handschrift zu sehen. Entstanden vor der
Scan-Funktion in App und Server, die [docs/ai.de.md](../../docs/ai.de.md) beschreibt. Laeuft nur lokal auf dem eigenen
Rechner und gehoert nicht zur Solution (`./build.sh` baut ihn nicht mit).

## Einrichten

1. Schluessel lokal ablegen (die Datei ist per `.gitignore` ausgeschlossen):

   ```bash
   cp appsettings.Local.example.json appsettings.Local.json
   ```

   und darin `ApiKey` setzen.
2. Etwa 10 Fotos (`.jpg`, `.png`, `.webp`, `.gif`, je hoechstens 10 MB) nach `photos/` legen.
   iPhone-Fotos im HEIC-Format vorher als JPEG exportieren.

## Starten

Aus diesem Ordner heraus:

```bash
dotnet run
```

Fuer jedes Foto entsteht `output/<foto>.json` mit den erkannten Zeilen:

```json
{
  "photo": "zettel-01.jpg",
  "model": "mistral-medium-latest",
  "durationMs": 2140,
  "lines": ["Milch", "Zahnarzt anrufen"]
}
```

Auf der Konsole stehen nur Dateinamen, Zeilenzahl und Dauer, nie der erkannte Text.

## Einstellungen

Alle Werte liegen im Abschnitt `Recognition` von `appsettings.json`; jeder davon kann in
`appsettings.Local.json` ueberschrieben werden.

| Schluessel        | Bedeutung                                                              |
|-------------------|------------------------------------------------------------------------|
| `Endpoint`        | Basisadresse einer OpenAI-kompatiblen API, `/chat/completions` wird angehaengt |
| `Model`           | Modellname, muss Bilder verstehen (z. B. `mistral-medium-latest`, `mistral-small-latest`) |
| `ApiKey`          | Schluessel, nur in `appsettings.Local.json`                            |
| `JsonMode`        | `response_format: json_object` mitschicken (bei Servern ohne Unterstuetzung auf `false`) |
| `Prompt`          | Anweisung an das Modell                                                |
| `PhotosDirectory` | Fotoordner, Standard `photos`                                          |
| `OutputDirectory` | Ausgabeordner, Standard `output`                                       |

## Tests

Parser und Einstellungen sind in `../Huskety.Poc.Handwriting.Tests` abgedeckt. Aus `poc/` heraus:

```bash
dotnet test --project Huskety.Poc.Handwriting.Tests
```

## Was nicht ins Repository darf

`appsettings.Local.json`, `photos/*` und `output/` sind ausgeschlossen. Vor einem Commit mit
`git status` pruefen, dass keine Fotos, kein erkannter Text und kein Schluessel auftauchen.
