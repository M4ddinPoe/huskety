# KI-Anbindung

[English](ai.md) · **Deutsch**

Huskety nutzt KI für genau eine Funktion: **Zettel scannen**. Aus dem Foto einer handgeschriebenen oder gedruckten Liste
werden Vorschläge für Aufgaben. Die KI ist freiwillig. Ohne sie fehlt nur der Scan, alles andere funktioniert
unverändert. Auch die Datumserkennung beim Tippen kommt ohne KI aus, sie arbeitet offline mit festen Regeln.

Huskety bringt kein eigenes Modell mit. Der Server ruft einen Anbieter mit OpenAI-kompatibler API auf, den du selbst
einträgst: einen Dienst wie Mistral oder ein Modell auf eigener Hardware.

**Inhalt:** [So läuft ein Scan ab](#so-läuft-ein-scan-ab) · [Voraussetzungen](#voraussetzungen) ·
[Einrichten für alle Konten](#einrichten-für-alle-konten) · [Eigener Zugang je Konto](#eigener-zugang-je-konto) ·
[Lokales Modell](#lokales-modell) · [Datenschutz](#datenschutz) · [Grenzen](#grenzen) ·
[Fehlersuche](#fehlersuche) · [Technik und API](#technik-und-api)

## So läuft ein Scan ab

```mermaid
sequenceDiagram
    participant App
    participant Server as Huskety-Server
    participant KI as KI-Anbieter
    App->>App: Foto drehen, verkleinern, Metadaten entfernen
    App->>Server: Foto
    Server->>KI: Foto, Anweisung und Modellname
    KI-->>Server: Erkannte Aufgaben
    Server-->>App: Vorschläge
    App->>App: Prüfen und übernehmen
```

1. In der App „Zettel scannen“ öffnen: die Karte in der Listenübersicht oder der Knopf in der Seitenleiste.
2. Unter Android ein Foto aufnehmen oder ein Bild wählen, am Desktop eine Bilddatei wählen.
3. Die App bereitet das Foto vor und schickt es an den Huskety-Server. Der fragt den KI-Anbieter.
4. Die App zeigt die Vorschläge. Titel und Datum lassen sich ändern, einzelne Vorschläge abwählen.
5. Zielliste wählen und „Übernehmen“. Erst jetzt entstehen Aufgaben. „Verwerfen“ speichert nichts.

Die KI kann sich verlesen. Vor dem Übernehmen lohnt ein Blick auf Titel und Datum. Ein Datum schlägt sie nur vor, wenn
auf dem Zettel eines steht. Das heutige Datum teilt Huskety ihr nicht mit, deshalb bei Angaben ohne Jahr besonders auf
das Jahr achten.

## Voraussetzungen

- Ein eigener [Huskety-Server](../README.de.md#server-installieren) ab Version 0.2.0 und ein Konto darauf. Ohne
  Anmeldung gibt es keinen Scan.
- Eine Verbindung zum Server. Der Scan ist die Ausnahme von „funktioniert offline“.
- Ein KI-Anbieter mit OpenAI-kompatibler API und einem Modell, das **Bilder versteht**.

## Einrichten für alle Konten

Der Admin hinterlegt einen Anbieter, den alle Konten nutzen. Die anderen brauchen dann keinen eigenen Schlüssel.

1. Beim Anbieter einen API-Schlüssel anlegen. Kosten und Guthaben laufen direkt über den Anbieter.
2. `https://<deine-domain>/admin/ki` öffnen und eintragen:

   | Feld | Bedeutung | Beispiel |
   |---|---|---|
   | Basis-URL | Adresse der API ohne `/chat/completions` | `https://api.mistral.ai/v1` (Vorgabe) |
   | Modell | Pflicht. Muss Bilder verarbeiten können. | `mistral-small-latest` |
   | Schlüssel | API-Schlüssel. Leer, wenn der Anbieter keinen verlangt. | |
   | Eigene KI-Zugänge erlauben | Ob Konten einen eigenen Anbieter eintragen dürfen. Voreingestellt an. | |

3. „Speichern“, danach „Verbindung testen“. Der Test nutzt die gespeicherten Angaben.
4. In der App einen Zettel scannen. Erst das zeigt, ob das Modell stimmt: Der Verbindungstest ruft nur die Modellliste
   des Anbieters ab. Er prüft weder den Modellnamen noch, ob das Modell Bilder versteht.

Der Schlüssel wird nach dem Speichern nie wieder angezeigt. Ein leeres Feld behält ihn, ein neuer Eintrag ersetzt ihn,
„Schlüssel löschen“ entfernt ihn.

## Eigener Zugang je Konto

Jedes Konto kann in der App unter Einstellungen → „KI“ einen eigenen Anbieter eintragen, mit denselben Feldern. Dort
steht auch, welcher Zugang gerade gilt:

| Eigener Zugang | Vom Admin erlaubt | Es gilt |
|---|---|---|
| eingetragen | ja | der eigene Zugang |
| eingetragen | nein | der Zugang des Admins, falls vorhanden |
| keiner | egal | der Zugang des Admins, falls vorhanden |

Gilt kein Zugang, ist der Scan nicht möglich. Scheitert ein Scan über den eigenen Zugang, weicht Huskety nicht auf den
des Admins aus.

Auch der eigene Schlüssel liegt nur auf dem Server. Aufgerufen wird der Anbieter immer vom Server, nie von der App.

## Lokales Modell

Mit einem Modell auf eigener Hardware verlassen die Fotos das eigene Netz nicht. Nötig ist eine Software mit
OpenAI-kompatibler API, zum Beispiel [Ollama](https://ollama.com), und ein Modell, das Bilder versteht.

Interne Adressen sind für den Server gesperrt und müssen freigegeben werden. Beispiel für Ollama auf einem Rechner im
Heimnetz unter `192.168.1.30`:

1. Ollama so einstellen, dass es im Netz erreichbar ist (Umgebungsvariable `OLLAMA_HOST`). Es verlangt keine Anmeldung,
   deshalb den Port per Firewall auf den Huskety-Server beschränken und nie ins Internet öffnen.
2. Auf dem Huskety-Server die Adresse in `docker-compose.override.yml` freigeben und `docker compose up -d` ausführen:

   ```yaml
   services:
     server:
       environment:
         HUSKETY_OUTBOUND_ALLOW: 192.168.1.30
   ```

3. Unter `/admin/ki` als Basis-URL `http://192.168.1.30:11434/v1` und den Namen des Modells eintragen. Der Schlüssel
   bleibt leer.

Läuft das Modell auf demselben Rechner wie Huskety, ist es nicht unter `localhost` erreichbar, sondern unter
`172.30.0.1`. Alles Weitere steht unter [Ausgehende Verbindungen](operations.de.md#ausgehende-verbindungen).

Die Antwort muss innerhalb von 60 Sekunden da sein. Auf schwacher Hardware hilft ein kleineres Modell.

## Datenschutz

**Was der Anbieter bekommt:** das verkleinerte Foto, die feste Anweisung, den Modellnamen und den Schlüssel. Huskety
schickt keinen Kontonamen, keine Listen und keine vorhandenen Aufgaben mit. Was auf dem Zettel steht, sieht der Anbieter
aber vollständig. Ob er Anfragen speichert oder zum Training verwendet, regeln seine Bedingungen. Wer das ausschließen
will, nutzt ein [lokales Modell](#lokales-modell).

**Was mit dem Foto passiert:**

- Die App kodiert es neu. Ort, Gerät und andere Metadaten fallen dabei weg.
- Ein mit Huskety aufgenommenes Foto liegt nur kurz im Cache der App und wird nach dem Scan gelöscht, auch bei einem
  Fehler. Gelingt das nicht, räumt die nächste Aufnahme es weg. Bilder aus Galerie oder Dateien bleiben unverändert.
- Der Server hält es nur im Arbeitsspeicher und schreibt es nie auf die Platte.

**Was der Server behält:** Foto und erkannten Text weder in der Datenbank noch im Log. Im Log stehen nur Status, Dauer
und Art eines Fehlers. Übernommene Vorschläge sind danach normale Aufgaben und werden wie alle anderen abgeglichen.

**Schlüssel** liegen verschlüsselt in der Datenbank und werden nie ausgeliefert, auch nicht an den Admin. Entschlüsseln
kann sie nur, wer auch die Dateien unter `/data/keys` hat. Deshalb gehören diese zur [Sicherung](operations.de.md#sichern)
und die Sicherung an einen geschützten Ort.

## Grenzen

| Grenze | Wert |
|---|---|
| Scans je Konto | 20 in 60 Minuten, auch mit eigenem Zugang. Fehlgeschlagene Anfragen an den Anbieter zählen mit. |
| Bilddatei in der App | höchstens 40 MB, wird auf 2048 Pixel an der langen Seite verkleinert |
| Bild an den Server | JPEG oder PNG, höchstens 5 MB |
| Vorschläge je Scan | 50 |
| Länge eines Titels | 200 Zeichen, längere werden gekürzt |
| Antwort des Anbieters | nach höchstens 60 Sekunden |

Die Werte sind fest eingebaut. Ein Neustart des Servers setzt die Zählung der Scans zurück. Die Scan-Grenze ersetzt kein
Ausgabenlimit: Wer Kosten deckeln will, stellt das beim Anbieter ein.

## Fehlersuche

| Meldung in der App | Ursache und Abhilfe |
|---|---|
| Scannen geht nur mit einem Konto | In den Einstellungen unter „Konto“ anmelden. |
| Kein KI-Zugang eingerichtet | Weder Admin noch Konto haben einen Anbieter eingetragen. Gibt es doch einen, lässt sich sein Schlüssel nicht mehr entschlüsseln, etwa nach einer Wiederherstellung ohne `/data/keys`. Dann den Schlüssel neu eintragen. |
| Der KI-Anbieter hat den Schlüssel abgelehnt | Der Anbieter antwortet mit `401` oder `403`. Schlüssel und Berechtigungen beim Anbieter prüfen. |
| Der KI-Anbieter war nicht erreichbar oder hat nicht passend geantwortet | Basis-URL, Modellname und Guthaben prüfen. Klappt der Verbindungstest, der Scan aber nicht, stimmt meist der Modellname nicht oder das Modell versteht keine Bilder. Ein lokales Modell kann auch zu langsam sein. |
| Der KI-Anbieter liegt in einem internen Netz | Adresse mit `HUSKETY_OUTBOUND_ALLOW` freigeben, siehe [`outbound-blocked`](operations.de.md#outbound-blocked). |
| Schon viele Zettel gescannt | Die Grenze von 20 Scans ist erreicht. Die App nennt die Wartezeit. |
| Auf dem Bild wurden keine Aufgaben erkannt | Den Zettel gerade, scharf und bei gutem Licht fotografieren oder ein stärkeres Modell wählen. |

Den Status, mit dem der Anbieter geantwortet hat, nennt das Log:

```sh
docker compose logs server | grep 'KI:'
```

`404` oder `400` deutet auf Modellname oder Basis-URL hin, `429` auf ein Limit beim Anbieter.

## Technik und API

Der Server braucht vom Anbieter zwei Endpunkte unter der Basis-URL:

| Aufruf | Zweck |
|---|---|
| `GET <Basis-URL>/models` | Verbindungstest |
| `POST <Basis-URL>/chat/completions` | Scan, mit Anweisung und Bild (`image_url` als `data:`-URL) in einer Nachricht |

Ist ein Schlüssel gespeichert, geht er als `Authorization: Bearer …` mit. Die Anweisung an das Modell steht in
[ScanPrompt.txt](../src/Huskety.Server.Application/Scan/ScanPrompt.txt). Sie verlangt reines JSON. Antwortet ein Modell
trotzdem mit Text, wird jede Zeile ein Vorschlag. Auf `response_format` verzichtet Huskety, weil nicht jeder Anbieter es
kennt.

Die API des Huskety-Servers lässt sich mit einem persönlichen Zugriffstoken auch aus Skripten nutzen:

| Endpunkt | Zweck |
|---|---|
| `POST /api/v1/scan` | Foto im Feld `image` schicken, Vorschläge erhalten. Legt keine Aufgaben an. |
| `GET`, `PUT`, `DELETE /api/v1/account/ai` | Eigenen Zugang lesen (ohne Schlüssel), setzen, entfernen |
| `POST /api/v1/account/ai/test` | Verbindung des geltenden Zugangs testen |

Alle außer `GET` brauchen ein Token mit Schreibrecht. Beispiel:

```sh
curl -H 'Authorization: Bearer hky_…' -F image=@zettel.jpg https://huskety.example.org/api/v1/scan
```

```json
{ "items": [ { "title": "Milch", "dueDate": null }, { "title": "Zahnarzt anrufen", "dueDate": "2027-01-15" } ] }
```

Fehler kommen als Problem Details, der Typ beginnt mit `https://huskety.app/problems/`:

| Status | Typ | Bedeutung |
|---|---|---|
| `400` | `validation` | Kein Bild im Feld `image` |
| `403` | `own-ai-disabled` | Eigene Zugänge sind abgeschaltet (nur `PUT /account/ai`) |
| `409` | `ai-not-configured` | Für das Konto gilt kein nutzbarer Zugang |
| `413` | `image-too-large` | Bild größer als 5 MB |
| `415` | `unsupported-image` | Weder JPEG noch PNG |
| `422` | `outbound-blocked` | Adresse des Anbieters ist gesperrt |
| `429` | `scan-limit` | Scan-Grenze erreicht, `Retry-After` nennt die Sekunden |
| `502` | `ai-unauthorized` | Anbieter hat den Schlüssel abgelehnt |
| `502` | `ai-unreachable` | Anbieter nicht erreichbar, Fehler oder unpassende Antwort |

Die vollständige Beschreibung liefert der Server unter `/api/v1/openapi.json`, im Repository liegt sie in
[docs/openapi/v1.json](openapi/v1.json).
