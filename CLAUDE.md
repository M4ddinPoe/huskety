# Huskety

Huskety is a self-hosted, open-source todo app inspired by Wunderlist (AGPL-3.0). It runs on Android, Windows, macOS and Linux, works fully offline, and syncs through an optional self-hosted server. The planned scope and user stories (US-101 to US-706) live in the implementation plan; each GitHub issue maps to one story, and its acceptance criteria define "done".

**Stack:** C# and Avalonia for all clients from one shared codebase, SQLite on devices, ASP.NET Core backend with PostgreSQL, deployed via Docker Compose.

**Principles that apply to every change:**

- **Offline first:** Every feature must work without a server unless the story says otherwise. Local data stays sync-ready: global IDs, per-field timestamps, soft deletes.
- **Sync:** Last write wins per field. For notes, the losing version is kept. Never introduce changes that silently drop user data.
- **Privacy:** AI keys and ntfy tokens live only on the server, encrypted. Scanned photos are deleted after use and never logged, and neither is recognised text. Each user can only access their own data.
- **No secrets in the repo:** no keys, tokens, real photos or personal data, including in tests and fixtures.
- **Languages:** All user-facing text lives in resource files and exists in every supported language: German, English, Spanish, French, Italian, Danish and Norwegian (Bokmål).
  Documents for users and operators (`README.md`, `docs/ai.md`, `docs/operations.md`, `docs/export/README.md`,
  `THIRD_PARTY_NOTICES.md`, `poc/**/README.md`) are in English, each with a German `*.de.md` next to it;
  change both versions together. Development documents stay German only.

Workflow: Claude Code opens one pull request per story. Mistral Vibe reviews it, and review comments are addressed in the same PR.
CI (`.github/workflows/ci.yml`) builds and tests every PR; Vibe merges only when CI is green.
The Windows and macOS desktop builds run weekly and on demand (`.github/workflows/desktop.yml`), not on every PR.
A `v*` tag on `main` builds and publishes a release (`.github/workflows/release.yml`); only the maintainer creates tags.

**Vor jedem Abschluss einer Aenderung: `./build.sh` muss gruen sein.** Das gilt fuer App und Server gleichermassen.

**Vor jeder Story `docs/festlegungen.md` lesen.** Sie gilt fuer alle Stories ab US-401 und geht
im Zweifel der Story vor. Widerspricht eine Story den Festlegungen: nachfragen, nicht raten.

**Vor jedem Pull Request den eigenen Diff mit `.github/pr-checkliste.md` pruefen** und Funde beheben.

## Befehle

| Befehl                | Zweck                                                              |
|-----------------------|--------------------------------------------------------------------|
| `./build.sh`          | Komplett: restore, Code-Style, XAML-Style, Build, alle Tests       |
| `./build.sh style`    | Nur `dotnet format --verify-no-changes` + XamlStyler               |
| `./build.sh test`     | Build + alle Tests (App und Server)                                |
| `./build.sh arch`     | Nur Architektur-/Clean-Code-/XAML-Regeltests                       |
| `./build.sh format`   | Code und XAML automatisch formatieren                              |
| `./build.sh run`      | Desktop-App starten                                                |
| `./build.sh server`   | Server mit PostgreSQL per `docker compose up` lokal starten        |
| `./build.sh android`  | Android-App bauen (APK)                                            |
| `./build.sh package <ziel> [version]` | Paket zum Verteilen nach `artifacts/release`       |

## Projektstruktur

App und Server teilen sich Domain und Vertraege, haben aber jeweils eigene Application- und
Infrastructure-Schichten.

| Projekt                          | Schicht        | Inhalt                                                         |
|----------------------------------|----------------|----------------------------------------------------------------|
| `Huskety.Domain`                 | Domain         | Entities, Value Objects, Sync-Regeln (Merge je Feld)           |
| `Huskety.Contracts`              | Domain-nah     | API-DTOs fuer `/api/v1`, von App und Server gemeinsam genutzt  |
| `Huskety.App.Application`        | Application    | Use Cases der App, Ports (`Abstractions/I*`), DTOs             |
| `Huskety.App.Infrastructure`     | Infrastructure | SQLite, Sync-Client, Benachrichtigungen, Datumserkennung       |
| `Huskety.App`                    | UI             | Gemeinsame Avalonia-Oberflaeche (Views, ViewModels, Styles)    |
| `Huskety.App.Desktop`            | Kopf           | Start fuer Windows, macOS, Linux; Composition Root             |
| `Huskety.App.Android`            | Kopf           | Start fuer Android; Composition Root, Android-Alarme           |
| `Huskety.Server.Application`     | Application    | Use Cases des Servers, Ports                                   |
| `Huskety.Server.Infrastructure`  | Infrastructure | PostgreSQL (EF Core), KI-Anbindung, ntfy, Verschluesselung     |
| `Huskety.Server.Api`             | Aussen         | ASP.NET Core: REST-API, Verwaltungsseite; Composition Root     |

## Onion-Architektur (3 Schichten, fuer App und Server)

```
        ┌───────────────────────────────────────────────────────┐
        │ Aussen: Infrastructure | App (Avalonia) | Server.Api  │
        │   ┌───────────────────────────────────────────────┐   │
        │   │ Application (Use Cases, Ports, DTOs)          │   │
        │   │   ┌───────────────────────────────────────┐   │   │
        │   │   │ Domain (Entities, Value Obj., Sync)   │   │   │
        │   │   └───────────────────────────────────────┘   │   │
        │   └───────────────────────────────────────────────┘   │
        └───────────────────────────────────────────────────────┘
```

- **Domain**: keine Abhaengigkeiten, kein IO, kein Framework. Die Merge-Regeln des Syncs liegen
  hier, damit App und Server exakt dieselbe Logik verwenden.
- **Contracts**: nur DTOs und Konstanten der API, kennt nichts ausser der BCL.
- **Application** (App und Server): kennt nur Domain und Contracts. Definiert Ports und Use Cases.
  App- und Server-Application kennen sich gegenseitig nicht.
- **Infrastructure**: implementiert Ports. Kennt keine UI und keine ASP.NET-Controller.
- **App (UI)**: MVVM mit CommunityToolkit.Mvvm. Spricht nur mit Use Cases/DTOs der Application,
  **nie direkt mit Domain**. Infrastructure nur in den Koepfen (`*.Desktop`, `*.Android`).
- **Server.Api**: Endpunkte rufen nur Use Cases auf, keine Logik und kein EF Core in Endpunkten.
  Infrastructure nur in `Server.Api/Composition`.

Erzwungen durch `tests/Huskety.ArchitectureTests/Layering` (Typ-Abhaengigkeiten via
NetArchTest + erlaubte `ProjectReference`s je csproj). Neues Projekt unter `src/`? → in
`ProjectReferenceTests.AllowedReferences` einer Schicht zuordnen.

## Clean-Code-Regeln

Build bricht bei jeder Warnung ab (`TreatWarningsAsErrors`, .NET-Analyzer, SonarAnalyzer, `.editorconfig`).

- Methoden ≤ 30 Zeilen (S138), kognitive Komplexitaet ≤ 10 (S3776), ≤ 5 Parameter (S107),
  Dateien ≤ 200 Zeilen, keine TODOs, kein auskommentierter Code, keine `#region`.
  Schwellwerte: `SonarLint.xml`.
- Ein Typ pro Datei, Dateiname = Typname, Namespace = Ordnerpfad, file-scoped namespaces.
- Domain: Klassen `sealed`, keine public setter/Felder – Zustand nur ueber Methoden aendern.
- Implementierungen von Ports/Use Cases sind `internal`, registriert per `Add*`-Extension.
- Namen: `I`-Praefix fuer Interfaces, `_camelCase` private Felder, `Async`-Suffix,
  `*ViewModel` in `App.ViewModels`, `*View`/`*Window` in `App.Views`, `*Endpoints` in `Server.Api.Endpoints`.
- Zeit nur ueber `TimeProvider`, nie `DateTime.Now`/`UtcNow` direkt – sonst sind Sync, Erinnerungen
  und Datumserkennung nicht testbar.
- Tests: `Methode_Szenario_Erwartung`, Arrange/Act/Assert.

## Server-Regeln

- Alle Endpunkte unter `/api/v1`, OpenAPI wird aus dem Code erzeugt.
- Jeder Endpunkt verlangt Anmeldung. Ausnahmen, abschliessend:
  - `POST /api/v1/auth/login`
  - `GET /api/v1/setup/status` und `POST /api/v1/setup`
  - `GET /api/v1/info`
  - `GET /api/v1/openapi.json`
  - `GET /health`
  - Anmeldeseite der Verwaltung unter `/admin`

  Ein neuer Endpunkt ohne Anmeldung braucht einen Eintrag hier **und** in `docs/festlegungen.md`
  (und in der Ausnahmeliste von `AnonymousEndpointsTests`).
- Jeder Endpunkt prueft, dass Daten dem angemeldeten Nutzer gehoeren. Fuer jeden neuen Endpunkt gehoert
  ein Test dazu, der den Zugriff auf fremde Daten abweist.
- Datenbankaenderungen nur ueber EF-Core-Migrationen, nie von Hand.
- Logs enthalten keine Aufgabeninhalte, Notizen, Fotos, erkannten Text, Passwoerter, Schluessel oder Tokens.
- Ausgehende Aufrufe (KI, ntfy) nur an konfigurierte Adressen; interne Netze sind gesperrt,
  solange der Admin sie nicht freigibt.
- Integrationstests laufen gegen echtes PostgreSQL (Testcontainers), nicht gegen In-Memory-Ersatz.

## App-Regeln

- Jede Aenderung an Daten wird zuerst lokal in SQLite gespeichert, der Sync laeuft danach im Hintergrund.
  Die UI wartet nie auf den Server.
- Sync-Aenderungen brauchen Tests mit mehreren simulierten Geraeten (siehe US-407).
- Android: nur Pakete ohne Google Play Services und ohne proprietaere Abhaengigkeiten, sonst
  scheitert die Aufnahme in F-Droid.

## UI-Styles

- **Verbindliche Vorgabe: `docs/design/README.md` (Entwurf "Schneefeld") mit den Referenzbildern
  in `docs/design/`.** Vor jeder Aenderung an Views oder Styles lesen. Neue Farben, Groessen oder
  Bausteine erst dort eintragen, dann in `App/Styles/` umsetzen.
- Helles und dunkles Thema, folgt dem System oder der Wahl des Nutzers. Das dunkle Thema ist
  vorlaeufig, siehe Design-README.
- Text mindestens 4,5 : 1 Kontrast in beiden Themen; Ueberfaellig nie nur ueber Farbe kennzeichnen.
- Alles liegt in `App/Styles/`; `DesignTokens.axaml` bindet nur Colors, Typography und Spacing ein,
  `AppStyles.axaml` bindet nur Text, Controls und Layout ein.
  - `Colors.axaml`: alle Farbwerte (`…Color` + `…Brush`) fuer beide Themen – die einzige Stelle fuer Farben.
  - `Typography.axaml`: Schriftgroessen, -gewichte, -familien.
  - `Spacing.axaml`: Abstaende, Paddings, Radien, Groessen.
  - `Controls.axaml`: Standard-Controls (Button-Varianten, TextBox, CheckBox, ListBox, DatePicker).
  - `Layout.axaml`: Seitenleiste, Listenkopf, Aufgabenzeile, Detailbereich, Eingabeleiste.
  - `Text.axaml`: TextBlock-Klassen (`headline`, `title`, `sectionTitle`, `caption`, `overdue`, ...).
- Views setzen nur `Classes="..."`.
- In Views verboten: Hex-Farben, literale `Foreground/Background/FontSize/FontWeight/...`, `<Style>`,
  literale Texte (alle Texte kommen aus den Ressourcen, in allen unterstuetzten Sprachen).
- Jede View deklariert `x:DataType` (Compiled Bindings).
- Jede `{DynamicResource X}`/`{StaticResource X}` muss in `App/Styles` definiert sein.
- XAML-Formatierung: XamlStyler (`Settings.XamlStyler`), via `./build.sh format`.

Erzwungen durch `tests/Huskety.ArchitectureTests/Styles/XamlStyleRulesTests.cs`.

## Pakete

Versionen zentral in `Directory.Packages.props`, gemeinsam fuer App und Server. Restore schlaegt bei
bekannten Sicherheitsluecken fehl (NU1903 als Fehler).
