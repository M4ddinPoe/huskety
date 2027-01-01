# PoC: Handschrift-Erkennung

[English](README.md) · **Deutsch**

Dieser Proof of Concept zeigt, wie gut ein KI-Modell fotografierte, handgeschriebene Zettel
(Aufgaben- und Einkaufslisten) lesen kann. Er ist ein Wegwerf-Prototyp fuer die Scan-Funktion
von Huskety: eine kleine Konsolenanwendung, die Fotos aus einem Ordner nacheinander an Mistral
schickt und die erkannten Zeilen je Foto als JSON-Datei speichert.

Die Scan-Funktion ist inzwischen in App und Server eingebaut, mit eigenem Code und eigenem Prompt. Wie sie funktioniert
und eingerichtet wird, steht in [docs/ai.de.md](../docs/ai.de.md). Der PoC bleibt als Werkzeug, um Modelle und Prompts an
eigenen Zetteln auszuprobieren.

Der PoC gehoert nicht zur Solution, `./build.sh` baut und testet ihn nicht mit.

| Ordner                          | Inhalt                                             |
|---------------------------------|----------------------------------------------------|
| `Huskety.Poc.Handwriting`       | Konsolenanwendung, Einstellungen und Fotoordner    |
| `Huskety.Poc.Handwriting.Tests` | Tests, laufen ohne Schluessel und ohne Netzzugriff |

## Voraussetzungen

- .NET SDK 10
- API-Schluessel von Mistral (oder einer anderen OpenAI-kompatiblen API, deren Modell Bilder versteht)

## Verwenden

> **Achtung:** Die Fotos werden an den eingestellten Anbieter uebertragen, standardmaessig
> `https://api.mistral.ai/v1`. Nur Zettel verwenden, bei denen das in Ordnung ist.

1. In den Ordner der Anwendung wechseln. Einstellungen und Fotos werden im aktuellen Ordner gesucht:

   ```bash
   cd poc/Huskety.Poc.Handwriting
   ```

2. Lokale Einstellungen anlegen und darin `ApiKey` eintragen:

   ```bash
   cp appsettings.Local.example.json appsettings.Local.json
   ```

3. Fotos (`.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`, je hoechstens 10 MB) nach `photos/` legen.

4. Starten:

   ```bash
   dotnet run
   ```

5. Ergebnisse ansehen: Fuer jedes erkannte Foto liegt eine Datei `output/<foto>.json` bereit, zum
   Beispiel `output/zettel-01.jpg.json`. Ein erneuter Lauf ueberschreibt sie.

Schlaegt ein Foto fehl, steht der Grund auf der Konsole und der Lauf geht mit dem naechsten weiter.

Ausgabeformat und alle Einstellungen (Modell, Adresse, Prompt, Ordner) beschreibt die
[README der Anwendung](Huskety.Poc.Handwriting/README.de.md).

## Tests

Aus dem Ordner `poc/` heraus:

```bash
dotnet test --project Huskety.Poc.Handwriting.Tests
```

## Nicht einchecken

Schluessel (`appsettings.Local.json`), Fotos (`photos/`) und Ergebnisse (`output/`) bleiben lokal
und sind per `.gitignore` ausgeschlossen.
