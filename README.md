# Huskety

Huskety ist eine selbst gehostete Open-Source-Aufgabenverwaltung im Stil von Wunderlist.
Sie laeuft auf Android, Windows, macOS und Linux, funktioniert vollstaendig offline und
synchronisiert ueber einen optionalen eigenen Server.

Stack: C# und Avalonia (ein gemeinsamer Code fuer alle Clients), SQLite auf den Geraeten,
ASP.NET Core mit PostgreSQL auf dem Server.

## Entwickeln

Voraussetzung ist das .NET SDK 10 (siehe `global.json`). Fuer die Android-App zusaetzlich
`dotnet workload install android`.

```sh
./build.sh          # restore, Code-Style, XAML-Style, Build, alle Tests
./build.sh run      # Desktop-App starten
./build.sh android  # Android-APK bauen
```

Weitere Regeln und die Projektstruktur stehen in [CLAUDE.md](CLAUDE.md).

## Lizenz

Copyright (C) Martin Nommensen

Huskety steht unter der GNU Affero General Public License Version 3 (AGPL-3.0), siehe [LICENSE](LICENSE).
