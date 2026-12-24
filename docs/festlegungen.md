# Gemeinsame Festlegungen

Diese Festlegungen gelten fuer alle Stories ab US-401 und gehen im Zweifel der einzelnen Story vor.
Widerspricht ein Issue diesem Dokument: nachfragen, nicht raten.

Aenderungen an diesem Dokument nur per eigenem Pull Request, nie nebenbei in einer Story.

Punkte mit **(vorlaeufig)** sind noch nicht bestaetigt. Sie gelten, bis sie bestaetigt oder geaendert
sind, und werden dann ohne den Zusatz weitergefuehrt.

## Daten

- **IDs:** UUIDv7, vom Geraet erzeugt, das den Eintrag anlegt. Der Server uebernimmt sie unveraendert.
- **Zeitpunkte:** UTC im ISO-8601-Format, z. B. `2026-12-24T11:00:00Z`.
- **Faelligkeit und Erinnerung:** Lokale Zeit ohne Zeitzone, z. B. `2026-12-24T09:00`.
  9 Uhr bleibt 9 Uhr, auch nach einem Wechsel der Zeitzone.
- **Zeitzone des Nutzers (vorlaeufig):** Steht im Konto als IANA-Name, z. B. `Europe/Berlin`.
  Die App aktualisiert sie beim Start. Der Server braucht sie fuer ntfy-Erinnerungen. Ohne Konto-Wert gilt
  `HUSKETY_DEFAULT_TIMEZONE`.
- **Grenzwerte:** Aufgabentitel hoechstens 500 Zeichen, Notiz hoechstens 20.000 Zeichen, Listen- und
  Ordnername hoechstens 100 Zeichen. Der Server prueft, die App zeigt die Grenze vorher an.
- **Listenfarbe und -symbol:** Gespeichert als Schluessel (`green`) bzw. Lucide-Name (`shopping-cart`).
  Unbekannte Werte werden behalten und weiter synchronisiert, die Oberflaeche zeigt dann `gray` bzw.
  `list-checks`.

## Sync

- **Regel:** Die letzte Aenderung gewinnt, einzeln je Feld (`Stamped<T>`). Bei gleichem Zeitstempel gewinnt
  die alphabetisch groessere Geraete-ID.
- **Uhren:** Der Server begrenzt Zeitstempel, die mehr als 5 Minuten in der Zukunft liegen, auf seine
  eigene Zeit.
- **Notizen:** Die unterlegene Fassung wird 30 Tage aufgehoben und kann wiederhergestellt werden.
- **Loeschen schlaegt Aendern (vorlaeufig):** Eine geloeschte Aufgabe bleibt geloescht, auch wenn sie
  anderswo spaeter geaendert wurde. Die Aenderung ist im Papierkorb sichtbar.
- **Wiederholte Sendungen:** Jede Aenderung hat eine eigene ID. Der Server merkt sie sich 30 Tage und
  ignoriert Wiederholungen.
- **Loeschmarkierungen:** Bleiben 90 Tage nach dem endgueltigen Loeschen. Ein Geraet, das laenger offline
  war, bekommt einen vollstaendigen Stand.
- **Erst lokal:** Jede Aenderung wird zuerst in SQLite gespeichert. Die Oberflaeche wartet nie auf den Server.

## API

- **Pfade:** Alles unter `/api/v1`, JSON in camelCase.
- **Fehler:** Problem Details nach RFC 9457 mit stabilem `type`, z. B.
  `https://huskety.app/problems/validation`. Die App uebersetzt anhand von `type`, nie anhand des Textes.
- **Fremde Daten:** Zugriff auf Eintraege anderer Nutzer ergibt 404, nicht 403.
- **Seiten:** Cursor-basiert, Standard 100, hoechstens 500 Eintraege je Abruf.
- **Aenderungen ueber die API:** Der Server setzt den Zeitstempel auf "jetzt". Geloeschtes kommt in den Papierkorb.
- **OpenAPI:** Wird aus dem Code erzeugt und liegt zusaetzlich als Datei im Repo. Ein Test vergleicht beide.

## Server

- **Technik:** ASP.NET Core mit Minimal APIs, EF Core mit Npgsql, Verwaltungsseite mit Razor Pages.
  Keine weiteren Frameworks ohne Rueckfrage.
- **Betrieb:** Lauscht intern per HTTP auf Port 8080, HTTPS uebernimmt der Reverse Proxy.
  Image fuer amd64 und arm64.
- **Migrationen:** Laufen beim Start, abgesichert durch eine Advisory Lock. Nur ueber EF-Core-Migrationen.
- **Geheimnisse:** KI-Schluessel und ntfy-Tokens werden mit ASP.NET Data Protection verschluesselt.
  Die Schluessel liegen im Volume `/data/keys` und muessen mitgesichert werden.
- **Logs:** Strukturiert und ohne Inhalte. Erlaubt sind IDs, Status, Dauer und Fehlerart. Nie Titel,
  Notizen, Fotos, erkannter Text, Passwoerter, Schluessel oder Tokens.

## Anmeldung und Tokens

- **Passwoerter:** Mindestens 10 Zeichen. Gespeichert mit dem `PasswordHasher` von ASP.NET Core Identity.
- **Sitzungen:** Ein zufaelliges Token je Geraet (32 Byte), auf dem Server nur als Hash. 90 Tage gueltig,
  bei jeder Nutzung verlaengert.
- **Persoenliche Zugriffstokens:** Praefix `hky_`, nur als Hash gespeichert. Recht "Lesen" oder
  "Lesen und Schreiben". Nie Zugriff auf Verwaltung, Token-Verwaltung oder Passwortaenderung.
- **Fehlversuche:** Hoechstens 5 je Konto in 15 Minuten, danach wachsende Wartezeit.
- **Im Geraet:** Tokens nur ueber `ISecretStore` (Android Keystore, DPAPI, macOS-Schluesselbund,
  Linux Secret Service), nie in der SQLite-Datenbank.

## Ausgehende Verbindungen

- **Ziele:** Nur an konfigurierte Adressen fuer KI-Anbieter und ntfy.
- **Interne Adressen gesperrt:** Loopback, private Netze, Link-Local und Metadaten-Adressen,
  auch bei IPv6 und nach der Namensaufloesung. Weiterleitungen werden nicht verfolgt.
  Der Admin kann einzelne interne Adressen freigeben.
- **Zeitlimit:** 60 Sekunden je Aufruf.
- **Eigene KI-Anbieter (vorlaeufig):** Voreingestellt erlaubt, der Admin kann das abschalten.
- **Scan-Grenze (vorlaeufig):** 20 Scans je Nutzer und Stunde.

## Erinnerungen

- **Android:** Immer lokaler Alarm, auch offline. ntfy kommt auf Wunsch zusaetzlich dazu.
- **Desktop:** Nur bei geoeffneter App, verpasste Erinnerungen der letzten 7 Tage beim naechsten Start.
- **macOS (vorlaeufig):** In Version 1 nur ein Hinweis im Fenster, keine Systemmeldung.
- **Mehrere Geraete (vorlaeufig):** Eine Erinnerung kann auf jedem Geraet erscheinen, auch wenn sie
  anderswo schon gesehen wurde.
- **ntfy:** Jede Erinnerung genau einmal zugestellt, auch nach Neustart. Erinnerungen, die beim Start
  aelter als 1 Stunde sind, werden nicht mehr gesendet.

## Export und Import

- **Format:** `huskety-export`, Version 1, das Format samt JSON-Schema wird mit der Export-Story beschrieben.
- **Import ueberschreibt nichts (vorlaeufig):** Vorhandene IDs werden uebersprungen.
  Der Import laeuft ganz oder gar nicht.

## Veroeffentlichung

- **F-Droid frueh pruefen (vorlaeufig):** Gleich nach US-301 ein Probebau auf dem F-Droid-Buildserver.
- **Abhaengigkeiten:** Nur freie Lizenzen, keine Google Play Services, kein Firebase, kein Tracking.
- **Lizenzhinweise:** Jede neue Abhaengigkeit mit Lizenz in `THIRD_PARTY_NOTICES.md`.
