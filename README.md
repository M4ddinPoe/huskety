<p align="center"><img src="docs/design/icon/huskety.svg" alt="Huskety-Symbol: ein Husky" width="96"></p>

# Huskety

Huskety ist eine Aufgabenverwaltung im Stil von Wunderlist: Listen, Aufgaben, Erinnerungen, und die Daten
bleiben bei dir. Die App läuft auf Android, Windows, macOS und Linux und funktioniert vollständig offline.
Wer mehrere Geräte nutzt, gleicht sie über einen eigenen Server ab. Huskety ist Open Source (AGPL-3.0).

![Die Ansicht „Heute“ auf dem Desktop, nach Listen gruppiert](docs/screenshots/desktop-heute.png)

**Inhalt:** [Funktionen](#funktionen) · [Screenshots](#screenshots) · [Apps installieren](#apps-installieren) ·
[Server installieren](#server-installieren) · [Entwickeln](#entwickeln) · [Lizenz](#lizenz)

## Funktionen

**Listen und Aufgaben**

- Listen mit eigener Farbe und eigenem Symbol, auf Wunsch in Ordnern
- Eingang für alles, was noch keine Liste hat
- Ansicht „Heute“ mit fälligen und überfälligen Aufgaben aus allen Listen
- Fälligkeit mit oder ohne Uhrzeit, Datum wird beim Tippen erkannt
- Notizen mit Markdown
- Sortieren nach eigener Reihenfolge oder Datum, erledigte Aufgaben eingeklappt
- Papierkorb, der Gelöschtes 30 Tage aufbewahrt

**Erinnerungen**

- Android: Meldung auch bei geschlossener App und ohne Netz, Aufgaben lassen sich direkt darin abhaken
- Desktop: Meldung bei geöffneter App, unter Linux als Systemmeldung, unter Windows und macOS im Fenster.
  Verpasste Erinnerungen zeigt die App beim nächsten Start.
- Mit Server auf Wunsch zusätzlich über [ntfy](https://ntfy.sh), auch wenn die App geschlossen ist

**Abgleich über den eigenen Server (freiwillig)**

- Änderungen erscheinen auf verbundenen Geräten sofort, ohne Netz werden sie später nachgeholt
- Bei widersprüchlichen Änderungen gewinnt je Feld die neueste. Bei Notizen bleibt die andere Fassung erhalten.
- Mehrere Konten mit einer Verwaltungsseite, jedes sieht nur die eigenen Daten
- Dokumentierte REST-API mit persönlichen Zugriffstokens, auch nur zum Lesen

**Bedienung**

- Deutsch und Englisch, helles und dunkles Thema
- Eine Oberfläche für Handy und Desktop, mit Tastenkürzeln am Desktop

## Screenshots

| Liste mit Details | Dunkles Thema |
|---|---|
| ![Liste „Skiurlaub“ mit den Details einer Aufgabe](docs/screenshots/desktop-liste.png) | ![Dieselbe Liste im dunklen Thema](docs/screenshots/desktop-dunkel.png) |

| Listen | Heute | Aufgaben |
|---|---|---|
| ![Listenübersicht in der Handy-Ansicht](docs/screenshots/handy-listen.png) | ![„Heute“ in der Handy-Ansicht](docs/screenshots/handy-heute.png) | ![Einkaufsliste in der Handy-Ansicht](docs/screenshots/handy-liste.png) |

## Apps installieren

Alle Pakete liegen beim [neuesten Release](https://github.com/M4ddinPoe/huskety/releases/latest). .NET muss nicht
installiert sein. Ein Server ist nicht nötig: Ohne Anmeldung bleiben alle Aufgaben auf dem Gerät.

| System | Datei |
|---|---|
| Android ab 7.0 | `Huskety-<version>-android.apk` |
| Windows (x64) | `Huskety-<version>-win-x64.zip` |
| macOS mit Apple-Chip | `Huskety-<version>-macos-arm64.zip` |
| macOS mit Intel-Chip | `Huskety-<version>-macos-x64.zip` |
| Linux (x64) | `Huskety-<version>-linux-x64.tar.gz` |
| Linux (arm64) | `Huskety-<version>-linux-arm64.tar.gz` |

Die Pakete für Windows und macOS haben kein Zertifikat von Microsoft oder Apple. Deshalb warnen beide Systeme beim
ersten Start. Ob eine Datei unverändert ist, zeigt der Vergleich mit `SHA256SUMS` aus dem Release.

### Android

1. APK auf dem Handy herunterladen und öffnen.
2. Dem Browser oder Dateimanager erlauben, Apps zu installieren, wenn Android danach fragt.
3. Meldungen erlauben, wenn die App beim ersten Setzen einer Erinnerung fragt. Zeigt sie einen Hinweis zu
   verspäteten Erinnerungen, in den Android-Einstellungen genaue Alarme für Huskety zulassen.

### Windows

1. ZIP in einen eigenen Ordner entpacken, zum Beispiel `C:\Programme\Huskety`.
2. `Huskety.App.Desktop.exe` starten.
3. Bei der Warnung „Weitere Informationen“ und dann „Trotzdem ausführen“ wählen.

### macOS

1. ZIP öffnen und `Huskety.app` in den Ordner „Programme“ ziehen.
2. Huskety starten und die Warnung schließen.
3. In den Systemeinstellungen unter „Datenschutz & Sicherheit“ auf „Dennoch öffnen“ klicken.

### Linux

```sh
tar -xzf Huskety-<version>-linux-x64.tar.gz
cd Huskety-<version>-linux-x64
./Huskety.App.Desktop
```

Auf sehr schlanken Systemen fehlen eventuell die Pakete für ICU und Fontconfig, unter Debian und Ubuntu zum Beispiel
`libicu-dev` und `libfontconfig1`.

### Aktualisieren

Android: neues APK über die alte App installieren. Desktop: App beenden und den Programmordner oder `Huskety.app` durch
die neue Version ersetzen. Aufgaben und Einstellungen liegen getrennt davon und bleiben erhalten.

## Server installieren

Der Server läuft mit Docker Compose und bringt PostgreSQL mit. Das Image gibt es für amd64 und arm64, also auch für
einen Raspberry Pi mit 64-Bit-System. Gebraucht werden Docker mit Compose und für den Zugriff von anderen Geräten ein
Reverse Proxy mit HTTPS.

### 1. Dateien holen

```sh
mkdir huskety && cd huskety
curl -fsSLO https://raw.githubusercontent.com/M4ddinPoe/huskety/main/docker-compose.yml
curl -fsSL https://raw.githubusercontent.com/M4ddinPoe/huskety/main/.env.example -o .env
chmod 600 .env
```

### 2. Einstellungen anpassen

In der Datei `.env`:

| Variable | Bedeutung |
|---|---|
| `POSTGRES_PASSWORD` | Pflicht. Passwort der Datenbank, zum Beispiel aus `openssl rand -hex 24`. |
| `HUSKETY_PUBLIC_URL` | Öffentliche Adresse des Servers. |
| `HUSKETY_DEFAULT_TIMEZONE` | Zeitzone für Konten ohne eigene Angabe, zum Beispiel `Europe/Berlin`. |
| `HUSKETY_TRUSTED_PROXIES` | Adressen des Reverse Proxys. Der Standard passt für einen Proxy auf demselben Rechner. |
| `HUSKETY_NTFY_DEFAULT_URL` | Freiwillig. ntfy-Server für Konten ohne eigene Adresse. |
| `HUSKETY_VERSION` | Freiwillig. Feste Version statt `latest`. |

### 3. Starten

```sh
docker compose pull
docker compose up -d
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

Der letzte Befehl meldet `200`, sobald der Server bereit ist. Das dauert beim ersten Start einige Sekunden.
Ist die Datenbank nicht erreichbar, meldet er `503`, und `docker compose ps` zeigt den Server als `unhealthy`.
Weitere Angaben (Version, Zahl der Konten, Größe der Datenbank, letzte Aufräumarbeit) zeigt die Verwaltung unter
`/admin/status`.

Der Server ist nur auf dem Rechner selbst unter Port 8080 erreichbar. Ist der Port belegt, in `docker-compose.yml` die
mittlere Zahl von `127.0.0.1:8080:8080` ändern und unten überall anpassen.

### 4. Admin-Konto anlegen

Der Einrichtungscode gilt 30 Minuten ab dem Start. Danach erzeugt `docker compose restart server` einen neuen.

```sh
docker compose exec server cat /tmp/huskety-setup-code
```

Den Code mit Benutzername und Passwort (mindestens 10 Zeichen) in eine Datei `setup.json` schreiben:

```json
{ "code": "CODE", "userName": "admin", "password": "EIN-LANGES-PASSWORT" }
```

Dann auf dem Server absenden und die Datei löschen. Hat es geklappt, meldet der Server `204`.

```sh
curl -w '%{http_code}\n' -H 'Content-Type: application/json' -d @setup.json http://127.0.0.1:8080/api/v1/setup
rm setup.json
```

### 5. HTTPS einrichten

Zertifikat und HTTPS übernimmt der Reverse Proxy. Eine Vorlage für nginx liegt in
[deploy/nginx/huskety.conf](deploy/nginx/huskety.conf), dort Domain und Zertifikatspfade anpassen. Bei einem anderen
Proxy darf `/api/v1/events` nicht gepuffert werden, sonst kommen Änderungen verspätet an.

### 6. Konten anlegen und Apps verbinden

1. `https://<deine-domain>/admin` öffnen und mit dem Admin-Konto anmelden.
2. Für jede weitere Person ein Konto anlegen. Das Einmal-Passwort wird nur einmal angezeigt.
   Unter `/admin/ki` lässt sich ein KI-Anbieter für alle Konten hinterlegen (Basis-URL, Modell, Schlüssel).
   Dort lässt sich auch abschalten, dass Konten eigene KI-Zugänge verwenden (`/api/v1/account/ai`, in der App unter
   Einstellungen → „KI“). Ein eigener Zugang geht sonst dem des Admins vor. Diesen Zugang nutzt der Scan von Zetteln
   (`POST /api/v1/scan`, höchstens 20 Scans je Konto und Stunde); Fotos und erkannter Text werden weder gespeichert
   noch geloggt. In der App startet „Zettel scannen“ (Karte in der Listenübersicht bzw. Knopf in der Seitenleiste)
   den Scan: unter Android mit der Kamera-App oder dem Photo Picker, am Desktop über die Dateiauswahl.
3. In der App in den Einstellungen unter „Konto“ Serveradresse, Benutzername und Passwort eingeben. Mit einem
   Einmal-Passwort verlangt die App gleich ein neues.

Gibt es auf dem Gerät schon Aufgaben, fragt die App, ob sie ins Konto übernommen werden.

### Aktualisieren und sichern

```sh
docker compose pull
docker compose up -d
```

Vor einem Update die Daten sichern. Zur Sicherung gehören die Datenbank, die Schlüssel für gespeicherte ntfy-Tokens und
KI-Schlüssel und die Datei `.env`:

```sh
docker compose exec -T db pg_dump -U huskety huskety > huskety.sql
docker compose cp server:/data/keys ./huskety-keys
```

## Entwickeln

Huskety ist in C# geschrieben: Avalonia für alle Apps aus einem gemeinsamen Code, SQLite auf den Geräten, ASP.NET Core
mit PostgreSQL auf dem Server.

Voraussetzung ist das .NET SDK 10 (siehe `global.json`). Für die Android-App zusätzlich
`dotnet workload install android`.

```sh
./build.sh          # restore, Code-Style, XAML-Style, Build, alle Tests
./build.sh run      # Desktop-App starten
./build.sh android  # Android-APK bauen
```

Weitere Regeln und die Projektstruktur stehen in [CLAUDE.md](CLAUDE.md).

## Release erstellen

Einmalig einen Signaturschlüssel für Android anlegen, sicher aufbewahren und als Secrets hinterlegen.
`keytool` und `gh secret set` fragen das Passwort ab:

```sh
keytool -genkeypair -keystore ~/huskety-release.p12 -storetype PKCS12 -alias huskety \
    -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=Huskety"
base64 < ~/huskety-release.p12 | gh secret set ANDROID_KEYSTORE_BASE64
gh secret set ANDROID_KEYSTORE_PASSWORD
```

Danach genügt ein Tag auf `main`. Vorabversionen heißen `v1.2.3-rc.1`.

```sh
git tag v1.2.3
git push origin v1.2.3
```

Ein Probelauf ohne Veröffentlichung startet mit `gh workflow run release.yml`.

## Lizenz

Copyright (C) Martin Nommensen

Huskety steht unter der GNU Affero General Public License Version 3 (AGPL-3.0), siehe [LICENSE](LICENSE).
