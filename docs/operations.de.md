# Betrieb des Huskety-Servers

[English](operations.md) · **Deutsch**

Diese Anleitung richtet sich an Admins, die einen Huskety-Server mit Docker Compose betreiben. Die erste Installation
beschreibt die [README](../README.de.md#server-installieren). Hier steht alles, was danach kommt: Einstellungen, Updates,
Sicherung und Wiederherstellung, ntfy, KI-Anbieter, Überwachung und Fehlersuche.

Alle Befehle laufen im Ordner mit `docker-compose.yml` und `.env`.

**Inhalt:** [Umgebungsvariablen](#umgebungsvariablen) · [Aktualisieren](#aktualisieren) ·
[Sichern](#sichern) · [Wiederherstellen](#wiederherstellen) · [ntfy](#ntfy) · [KI-Anbieter](#ki-anbieter) ·
[Ausgehende Verbindungen](#ausgehende-verbindungen) · [Überwachung](#überwachung) · [Fehlersuche](#fehlersuche)

## Umgebungsvariablen

Der Server prüft alle Variablen beim Start. Ist eine fehlerhaft, nennt er sie im Log (`docker compose logs server`)
und beendet sich.

### In `.env`

Diese Werte liest `docker-compose.yml` aus der Datei `.env` und reicht sie an die Container weiter. Eine Vorlage mit
Kommentaren ist [.env.example](../.env.example).

| Variable | Pflicht | Standard | Bedeutung |
|---|---|---|---|
| `POSTGRES_PASSWORD` | ja | – | Passwort der Datenbank, zum Beispiel aus `openssl rand -hex 24`. Keine Semikolons. Compose bricht ohne den Wert ab. Nach der ersten Installation nicht mehr ändern, die Datenbank behält ihr altes Passwort. |
| `HUSKETY_PUBLIC_URL` | nein | leer | Öffentliche Adresse hinter dem Reverse Proxy, etwa `https://huskety.example.org`. Nur für Links und Ausgaben, keine Host-Prüfung. Muss eine http(s)-Adresse sein. |
| `HUSKETY_DEFAULT_TIMEZONE` | nein | `UTC` | IANA-Name wie `Europe/Berlin`. Gilt für Konten ohne eigene Zeitzone, zum Beispiel für ntfy-Erinnerungen und den Filter „heute fällig“. Ein unbekannter Name beendet den Server. |
| `HUSKETY_TRUSTED_PROXIES` | nein | `172.30.0.1` | IPs und CIDR-Netze, kommagetrennt. Nur von diesen Adressen gelten `X-Forwarded-*`-Header. Der Standard ist das Gateway des Compose-Netzes, also ein Proxy auf demselben Rechner. Leer: Forwarded Headers werden ignoriert. |
| `HUSKETY_NTFY_DEFAULT_URL` | nein | leer | ntfy-Server für Konten ohne eigene Adresse, etwa `https://ntfy.sh`. Ohne Anmeldedaten, Abfrage und Fragment. Leer: jedes Konto gibt seine Adresse selbst an. |
| `HUSKETY_VERSION` | nein | `latest` | Version des Images `ghcr.io/m4ddinpoe/huskety-server`, etwa `1.2.3`. Nur für Compose, der Server selbst liest sie nicht. |

### Nur über `docker-compose.override.yml`

Diese Werte stehen nicht in `docker-compose.yml`. Ein Eintrag in `.env` allein wirkt deshalb nicht.

| Variable | Pflicht | Standard | Bedeutung |
|---|---|---|---|
| `HUSKETY_DB` | ja | von Compose gesetzt | Npgsql-Connection-String. `docker-compose.yml` baut ihn aus `POSTGRES_PASSWORD` zusammen, er muss nur bei einer eigenen Datenbank geändert werden. Fehlt er, beendet sich der Server. |
| `HUSKETY_OUTBOUND_ALLOW` | nein | leer | IPs und CIDR-Netze, kommagetrennt, die ausgehende Aufrufe trotz Sperre erreichen dürfen (siehe [Ausgehende Verbindungen](#ausgehende-verbindungen)). Leer: keine Freigaben. |

Docker Compose liest eine Datei `docker-compose.override.yml` im selben Ordner automatisch mit. Beispiel für einen
ntfy-Server im Heimnetz unter `192.168.1.20`:

```yaml
services:
  server:
    environment:
      HUSKETY_OUTBOUND_ALLOW: 192.168.1.20
```

Danach `docker compose up -d`, damit der Server mit dem neuen Wert startet. Die Datei gehört mit in die
[Sicherung](#sichern).

## Aktualisieren

Vorher [sichern](#sichern). Dann:

```sh
docker compose pull
docker compose up -d
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

Datenbankänderungen spielt der Server beim Start selbst ein. Ist `HUSKETY_VERSION` gesetzt, zuerst dort die neue
Version eintragen. Welche Version läuft, zeigt `/admin/status`.

Kommen mit einer Version neue Einstellungen hinzu, ändern sich [.env.example](../.env.example) und
[docker-compose.yml](../docker-compose.yml). Die eigene `docker-compose.yml` dann neu herunterladen. Eigene Änderungen
daran (etwa ein anderer Port) gehen dabei verloren und müssen neu eingetragen werden; Umgebungsvariablen in
`docker-compose.override.yml` bleiben erhalten.

```sh
curl -fsSLO https://raw.githubusercontent.com/M4ddinPoe/huskety/main/docker-compose.yml
```

Zurück auf eine ältere Version geht nur mit der Sicherung von vorher, weil neuere Versionen die Datenbank umbauen
können.

## Sichern

Zur Sicherung gehören drei Teile. Fehlt einer, ist die Sicherung unvollständig:

| Teil | Warum |
|---|---|
| Datenbank | Konten, Aufgaben, Listen, Einstellungen. |
| Schlüssel unter `/data/keys` (Volume `keys`) | Damit sind gespeicherte ntfy-Tokens und KI-Schlüssel verschlüsselt. Ohne sie sind diese unbrauchbar und müssen neu eingegeben werden. |
| `.env` (und `docker-compose.override.yml`, falls vorhanden) | Passwort der Datenbank und alle Einstellungen. |

Die Sicherung enthält Passwort-Hashes, Aufgaben und Schlüssel. Sie gehört an einen Ort, auf den nur der Admin
Zugriff hat.

Der Server darf dabei weiterlaufen, `pg_dump` liest einen in sich stimmigen Stand.

```sh
backup="huskety-backup-$(date +%F)"
mkdir -m 700 "$backup"
docker compose exec -T db pg_dump -U huskety -d huskety > "$backup/huskety.sql"
docker compose cp server:/data/keys/. "$backup/keys"
cp .env "$backup/"
[ -f docker-compose.override.yml ] && cp docker-compose.override.yml "$backup/"
ls -l "$backup" "$backup/keys"
```

`$backup/keys` muss mindestens eine Datei `key-….xml` enthalten, sobald ein ntfy-Token oder KI-Schlüssel gespeichert
wurde. Vorher ist der Ordner leer, das ist in Ordnung.

Zusätzlich kann jedes Konto seine Daten in der App exportieren (Format in [docs/export](export/README.de.md)). Das
ersetzt die Sicherung des Servers nicht: Konten, Passwörter und Einstellungen fehlen darin.

## Wiederherstellen

So kommt eine Sicherung in eine frische Installation, etwa auf einem neuen Rechner. Die Datenbank muss dabei leer
sein. Deshalb startet der Server erst, wenn Datenbank und Schlüssel zurückgespielt sind.

Voraussetzung: Docker mit Compose, der Ordner mit der Sicherung liegt unter `$backup` (Pfad anpassen).

```sh
backup=/pfad/zu/huskety-backup-2026-12-24
mkdir huskety && cd huskety
curl -fsSLO https://raw.githubusercontent.com/M4ddinPoe/huskety/main/docker-compose.yml
cp "$backup/.env" .env && chmod 600 .env
[ -f "$backup/docker-compose.override.yml" ] && cp "$backup/docker-compose.override.yml" .
```

Für eine exakte Wiederherstellung in `.env` dieselbe `HUSKETY_VERSION` setzen wie beim Sichern. Eine neuere Version
geht auch, sie baut die Datenbank beim Start um.

Datenbank zurückspielen (nur der Datenbank-Container läuft):

```sh
docker compose pull
docker compose up -d --wait db
docker compose exec -T db psql -U huskety -d huskety -v ON_ERROR_STOP=1 < "$backup/huskety.sql"
```

Schlüssel zurückspielen. Der Befehl kopiert sie ins Volume und gibt sie dem Benutzer, unter dem der Server läuft:

```sh
docker compose run --rm --no-deps --user root -v "$(realpath "$backup/keys"):/backup:ro" \
    --entrypoint sh server -c 'cp -a /backup/. /data/keys/ && chown -R "$APP_UID" /data/keys'
```

Server starten und prüfen:

```sh
docker compose up -d
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

`200` heißt: Server und Datenbank laufen. Danach in der Verwaltung anmelden, `/admin/status` zeigt die Zahl der
Konten. Ob die Schlüssel passen, zeigt unter `/admin/ki` „Verbindung testen“ (wenn dort ein KI-Schlüssel gespeichert
ist) oder die Testnachricht für ntfy in der App. Die Apps verbinden sich ohne neue Anmeldung, sofern die Adresse
gleich bleibt.

Ist `psql` mit einem Fehler abgebrochen, war die Datenbank nicht leer oder die Sicherung unvollständig. Dann neu
anfangen: `docker compose down -v` löscht die Volumes **dieser** Installation samt Datenbank und Schlüsseln. Nur
ausführen, wenn hier noch nichts Wichtiges liegt.

## ntfy

Mit [ntfy](https://ntfy.sh) schickt der Server Erinnerungen auch an Geräte, auf denen die App gerade nicht läuft.

- Jedes Konto trägt in der App unter Einstellungen → „Benachrichtigungen“ Server, Topic und auf Wunsch ein Token ein
  (`/api/v1/account/ntfy`). Dort gibt es auch eine Testnachricht.
- Ist `HUSKETY_NTFY_DEFAULT_URL` gesetzt, reicht für Konten das Topic.
- Tokens liegen verschlüsselt in der Datenbank, die Schlüssel unter `/data/keys`.
- Der Server stellt jede Erinnerung genau einmal zu, auch nach einem Neustart. Erinnerungen, die beim Start älter als
  eine Stunde sind, schickt er nicht mehr.
- Maßgeblich ist die Zeitzone des Kontos, ohne eigene gilt `HUSKETY_DEFAULT_TIMEZONE`.
- Ein ntfy-Server im eigenen Netz ist gesperrt, bis er freigegeben ist (siehe
  [Ausgehende Verbindungen](#ausgehende-verbindungen)).
- Wie viele Konten einen ntfy-Fehler haben, zeigt `/admin/status`.

## KI-Anbieter

Für „Zettel scannen“ ruft der Server einen OpenAI-kompatiblen Anbieter auf. Einrichtung, lokale Modelle, Datenschutz und
Fehlersuche erklärt [docs/ai.de.md](ai.de.md). Für den Betrieb wichtig:

- Unter `/admin/ki` trägt der Admin Basis-URL, Modell und Schlüssel für alle Konten ein und legt fest, ob Konten einen
  eigenen Anbieter hinterlegen dürfen. Ein eigener Zugang geht dem des Admins vor.
- „Verbindung testen“ prüft Adresse und Schlüssel, nicht das Modell. Das zeigt erst ein Scan in der App.
- KI-Schlüssel liegen verschlüsselt in der Datenbank, die Dateien zum Entschlüsseln unter `/data/keys`. Beides gehört
  in die [Sicherung](#sichern).
- Höchstens 20 Scans je Konto und Stunde. Fotos und erkannter Text werden weder gespeichert noch geloggt.
- Ein Anbieter im eigenen Netz ist gesperrt, bis er freigegeben ist (siehe
  [Ausgehende Verbindungen](#ausgehende-verbindungen)).

## Ausgehende Verbindungen

Der Server ruft nur die eingetragenen Adressen für ntfy und KI-Anbieter auf. Damit niemand über diese Einstellungen
interne Dienste erreicht, sind folgende Ziele gesperrt, auch wenn ein Name erst nach der Namensauflösung dorthin
zeigt:

- Loopback (`127.0.0.0/8`, `::1`) und „dieses Netz“ (`0.0.0.0/8`)
- Private Netze (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `fc00::/7`) und Carrier-Grade-NAT (`100.64.0.0/10`)
- Link-Local samt Metadatendiensten der Cloud (`169.254.0.0/16`, etwa `169.254.169.254`, und `fe80::/10`)
- Reservierte Netze, Multicast und Broadcast

Zeigt ein Name auch nur auf eine gesperrte Adresse, lehnt der Server den Aufruf ab. Weiterleitungen folgt er nicht,
einen Proxy aus der Umgebung nutzt er nicht. Jeder Aufruf hat 60 Sekunden Zeit.

Einzelne interne Ziele gibt `HUSKETY_OUTBOUND_ALLOW` frei, am besten als einzelne Adresse statt als ganzes Netz (siehe
[Nur über `docker-compose.override.yml`](#nur-über-docker-composeoverrideyml)). Ein Dienst auf demselben Rechner ist
aus dem Container unter dem Gateway `172.30.0.1` erreichbar; dann `172.30.0.1` freigeben und die Adresse
`http://172.30.0.1:<port>` eintragen.

## Überwachung

### `/health`

```sh
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

Ohne Anmeldung. Antwortet `200` mit `ok`, wenn Server und Datenbank laufen, sonst `503` mit `unavailable`. Keine
Version und keine Zahlen. Docker nutzt denselben Test, `docker compose ps` zeigt dann `healthy` oder `unhealthy`.
Eine externe Überwachung kann `/health` über den Reverse Proxy abfragen.

### `/admin/status`

Nur für angemeldete Admins. Zeigt Server-Version, Zahl der Konten, Größe der Datenbank, die letzte tägliche
Aufräumarbeit (Papierkorb, alte Änderungen, Notizfassungen) und die Zahl der Konten mit ntfy-Fehler. Keine Inhalte
der Konten. Die Aufräumarbeit ist erst seit dem letzten Start bekannt; direkt danach steht dort, dass sie noch nicht
gelaufen ist.

### Logs

```sh
docker compose logs --tail 200 server
```

Die Logs enthalten keine Aufgaben, Notizen, Fotos, erkannten Texte, Passwörter, Schlüssel oder Tokens.

## Fehlersuche

### Der Einrichtungscode wird abgelehnt

Der Code gilt 30 Minuten ab dem Serverstart. Danach steht im Log „Der Einrichtungscode ist abgelaufen“, und
`POST /api/v1/setup` antwortet mit `403` (`setup-code-invalid`) wie bei einem falschen Code. Ein Neustart erzeugt einen
neuen:

```sh
docker compose restart server
docker compose exec server cat /tmp/huskety-setup-code
```

Nach fünf falschen Codes ist die Quelladresse 15 Minuten gesperrt (`429`, `setup-code-locked`). Steht der Reverse
Proxy nicht in `HUSKETY_TRUSTED_PROXIES`, haben alle Anfragen seine Adresse, und die Sperre trifft alle. Auch hier hilft
ein Neustart. Antwortet der Server mit `409` (`setup-completed`), gibt es schon einen Admin; weitere Konten legt er
unter `/admin` an.

### Änderungen kommen erst verspätet auf anderen Geräten an

Meist puffert der Reverse Proxy `/api/v1/events`. Der Server schickt dort Server-Sent Events und alle 25 Sekunden ein
Lebenszeichen. Der Proxy darf diesen Pfad nicht puffern und muss ihn länger als 25 Sekunden offen halten, siehe
[deploy/nginx/huskety.conf](../deploy/nginx/huskety.conf) (`proxy_buffering off`, `proxy_read_timeout 1h`).

Prüfen mit einem Zugriffstoken (in der App unter Einstellungen → „Zugriffstokens“ anlegen):

```sh
curl -N -H 'Authorization: Bearer hky_…' https://huskety.example.org/api/v1/events
```

Alle 25 Sekunden muss `: ping` erscheinen. Kommt nichts oder alles auf einmal, puffert der Proxy. Nach 30 Minuten
beendet der Server den Strom selbst, die App verbindet sich dann neu.

### `outbound-blocked`

Die App meldet, dass die Adresse von ntfy oder KI-Anbieter gesperrt ist; die Verwaltung zeigt beim Test „Die Adresse
ist intern und gesperrt“. Die API antwortet mit `422` und dem Problem-Type
`https://huskety.app/problems/outbound-blocked`.

1. Prüfen, auf welche Adressen der Name zeigt, am besten vom Server-Rechner aus (`getent ahosts ntfy.example.org`).
2. Liegt eine davon in einem der [gesperrten Netze](#ausgehende-verbindungen) und ist das gewollt, die Adresse in
   `HUSKETY_OUTBOUND_ALLOW` eintragen und `docker compose up -d` ausführen.
3. Zeigt ein öffentlicher Name unerwartet auf eine interne Adresse (etwa durch einen DNS-Eintrag im Heimnetz), lieber
   den DNS-Eintrag prüfen als das Netz freizugeben.

### Der Server startet nicht

`docker compose logs server` nennt die fehlerhafte Variable. Meldet `/health` `503`, ist die Datenbank nicht erreichbar:
`docker compose ps` und `docker compose logs db` zeigen, ob sie läuft. Wurde `POSTGRES_PASSWORD` nach der ersten
Installation geändert, passt es nicht mehr zur Datenbank; dann den alten Wert wieder eintragen.
