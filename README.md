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

## Release erstellen

Einmalig einen Signaturschluessel fuer Android anlegen, sicher aufbewahren und als Secrets hinterlegen.
`keytool` und `gh secret set` fragen das Passwort ab:

```sh
keytool -genkeypair -keystore ~/huskety-release.p12 -storetype PKCS12 -alias huskety \
    -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=Huskety"
base64 < ~/huskety-release.p12 | gh secret set ANDROID_KEYSTORE_BASE64
gh secret set ANDROID_KEYSTORE_PASSWORD
```

Danach genuegt ein Tag auf `main`. Vorabversionen heissen `v1.2.3-rc.1`.

```sh
git tag v1.2.3
git push origin v1.2.3
```

Ein Probelauf ohne Veroeffentlichung startet mit `gh workflow run release.yml`.

## Lizenz

Copyright (C) Martin Nommensen

Huskety steht unter der GNU Affero General Public License Version 3 (AGPL-3.0), siehe [LICENSE](LICENSE).
