# Gemeinsame Festlegungen

Diese Festlegungen gelten fuer alle Stories ab US-401 und gehen im Zweifel der einzelnen Story vor.
Widerspricht ein Issue diesem Dokument: nachfragen, nicht raten.

Aenderungen an diesem Dokument nur per eigenem Pull Request, nie nebenbei in einer Story.

Punkte mit **(vorlaeufig)** sind noch nicht bestaetigt. Sie gelten, bis sie bestaetigt oder geaendert
sind, und werden dann ohne den Zusatz weitergefuehrt.

## Daten

- **IDs:** UUIDv7, vom Geraet erzeugt, das den Eintrag anlegt. Der Server uebernimmt sie unveraendert.
  Einzige Ausnahme: Ein REST-POST ohne `id` (siehe "Regeln der API"), dann erzeugt der Server die UUIDv7.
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
  die alphabetisch groessere Geraete-ID, danach die groessere `changeId` (siehe "Abgleich").
- **Uhren:** Der Server begrenzt Zeitstempel, die mehr als 5 Minuten in der Zukunft liegen, auf seine
  eigene Zeit.
- **Notizen:** Die unterlegene Fassung wird 30 Tage aufgehoben und kann wiederhergestellt werden.
- **Loeschen schlaegt Aendern (vorlaeufig):** Eine geloeschte Aufgabe bleibt geloescht, auch wenn sie
  anderswo spaeter geaendert wurde. Die Aenderung ist im Papierkorb sichtbar.
- **Wiederholte Sendungen:** Jede Aenderung hat eine eigene ID. Der Server merkt sie sich 90 Tage (so
  lange wie die Aenderungsdatensaetze, siehe "Aufbewahrung") und ignoriert Wiederholungen.
- **Loeschmarkierungen:** Bleiben 90 Tage nach dem endgueltigen Entfernen (siehe "Aufbewahrung"). Ein Geraet, das laenger offline
  war, bekommt einen vollstaendigen Stand.
- **Erst lokal:** Jede Aenderung wird zuerst in SQLite gespeichert. Die Oberflaeche wartet nie auf den Server.

## Abgleich (Details)

- **Was abgeglichen wird:** Ordner, Listen, Aufgaben. Massgeblich ist das Modell in "Felder der API".
  Die App bildet ihr Modell in der Sync-Schicht darauf ab: Notiz als Feld `note` der Aufgabe, eine
  Erinnerung als `reminderAt`, Eingang als `listId = null`, Farbe und Symbol als Schluessel.
- **Nur lokal:** `Repeat` (vorgesehen, nicht gebaut), `CompletedExpanded` (Zustand je Geraet) und Eintraege,
  die es nur in der App gibt (z. B. Schritte, Listenmitglieder). Sie werden nicht gesendet.
- **Zusaetzlich abgeglichen:** `sortMode` der Liste (`manual` oder `due`), als Feld in Server und API
  (siehe Tabelle "Felder der API").
- **Aufzeichnung in der App:** Tabelle ausstehender Aenderungen, geschrieben in derselben SQLite-Transaktion
  wie die Datenaenderung. Mehrere Aenderungen desselben Feldes vor dem Senden duerfen zur neuesten
  zusammengefasst werden. Die Geraete-ID ist eine UUIDv7, einmal erzeugt und in den Einstellungen gespeichert.
- **Geraete-ID (ein ID-Raum):** In `deviceId` und den Spalten `..._device` steht immer eine UUIDv7 in
  kleingeschriebener Standardschreibweise. Bei Sync-Aenderungen ist es die Geraete-ID der App, bei Aenderungen
  ueber die REST-API die vom Server erzeugte UUIDv7 der Sitzung bzw. des Zugriffstokens. Beide Herkuenfte
  teilen sich denselben Raum und werden fuer den Tie-Break als Zeichenkette verglichen. Der Tie-Break setzt
  verschiedene Geraete-IDs voraus. Das ist nicht garantiert, aber die Kollisionswahrscheinlichkeit zufaellig
  erzeugter UUIDv7 ist vernachlaessigbar. Sind auch `deviceId` gleich (dasselbe Geraet sendet zwei Aenderungen
  desselben Feldes mit gleichem `changedAt`, etwa bei grober Zeitstempelpraezision oder durch einen Client-Fehler),
  entscheidet als letzter Tie-Break die `changeId` (als Zeichenkette verglichen, die groessere gewinnt). Sie ist je
  Aenderung eindeutig; eine Wiederholung mit derselben `changeId` wird ohnehin ignoriert. Damit ist die
  Zusammenfuehrung immer eindeutig und auf allen Geraeten und dem Server gleich. Aenderungen ueber die REST-API
  erhalten vom Server ebenfalls eine `changeId` (UUIDv7).
- **Platzhalter fuer "dieses Geraet" (App):** In der App-Domain traegt ein lokal geschriebener Wert `Guid.Empty` als
  Geraete-ID (in SQLite `NULL`), damit die Domain keine Geraete-Argumente braucht. Der Platzhalter wird an genau einer
  Stelle aufgeloest: in der Sync-Schicht, vor dem Vergleich beim Zusammenfuehren und beim Senden. Nirgends sonst wird
  `Guid.Empty` als Geraete-ID gelesen. Abgeholte Werte speichern immer die echte Geraete-ID des Absenders, zum Server
  geht nie `Guid.Empty`. Bei Gleichstand ergibt ein Wert mit Platzhalter dasselbe Ergebnis, als stuende die echte ID im Feld.
- **Erinnerung ohne Uhrzeit der Faelligkeit:** Eine Erinnerung ist immer ein fester Zeitpunkt. Rechnet die Oberflaeche
  eine Schnellwahl ("30 Minuten vorher") bei einer Faelligkeit ohne Uhrzeit um, gilt 09:00
  (`DueDefaults.TimeWithoutClock` in der Domain; Dienst und Schema-Migration nutzen dieselbe Konstante).
- **Format einer Aenderung (Push):** Das Paket ist `{ "deviceId": "…", "changes": [...] }`, die Geraete-ID steht
  einmal je Paket. Eine Aenderung hat `changeId`, `kind` (`folder`, `list`, `task`), `id`, `field` (Namen wie in der
  API, dazu das reservierte `deleted`, siehe unten), `value` (JSON-Wert) und `changedAt`. Eine normale Loeschung ist
  eine Aenderung mit `field` = `"deleted"` und `value` = `true`, Wiederherstellen ist `value` = `false`; sie wird wie
  jedes Feld per Zeitstempel zusammengefuehrt. In der Pull-Antwort erscheint `deleted` ebenso. `deleted` steht in keiner
  API-Feldtabelle, die REST-API nutzt DELETE und `restore`. Die fortlaufende Nummer ist nicht Teil des Push-Formats: Sie
  wird nur vom Server vergeben und nur als `nextCursor` sichtbar, nicht je Aenderung. Eine abgeholte Aenderung hat
  `kind`, `id`, `field`, `value`, `changedAt` und `device` (die Geraete-ID des Schreibers).
- **Loeschen einer Liste in der App:** Die App sendet die Liste und jede ihrer Aufgaben ausdruecklich mit
  `deleted = true` und demselben Zeitstempel, beim Wiederherstellen ebenso. Der Abgleich des Servers kaskadiert nicht,
  er wendet nur an, was ankommt. Die Kaskade der REST-API (ein einzelnes `DELETE`) bleibt.
- **Pflichtfelder:** Ordner: `name`, `sortOrder`. Liste: `name`, `sortMode`, `sortOrder`. Aufgabe: `title`, `completed`,
  `sortOrder`. Alle anderen Felder duerfen leer (`null`) sein. Dieselben Pflichtfelder gelten in der REST-API.
- **Anlegen:** Eine Aenderung fuer eine unbekannte ID legt den Eintrag an (ausser eine Loeschmarkierung
  besteht, siehe "Aufbewahrung"). Pflichtfelder werden beim Abgleich
  nicht erzwungen, weil Felder einzeln und in mehreren Paketen ankommen koennen. Grenzwerte gelten trotzdem.
  Fehlt einem Eintrag ein Pflichtfeld, setzt der Server beim Anlegen den Standardwert (Ordner: `name` = leer,
  `sortOrder` = 0; Liste: `name` = leer, `sortMode` = `manual`, `sortOrder` = 0; Aufgabe: `title` = leer,
  `completed` = false, `sortOrder` = 0), damit er nie in einem Zustand ist, den die REST-API nicht zulaesst.
  Ein spaeteres `null` fuer ein nicht leerbares Feld wird wie in der REST-API abgelehnt (`rejected`, Grund `invalidValue`).
- **Antwort auf Push:** Je Aenderung `accepted` oder `rejected` mit Grund, in der Reihenfolge der Anfrage. Die Gruende
  des Servers sind `unknownKind`, `unknownField`, `invalidValue`, `unknownReference` (`listId` oder `folderId` verweist
  auf einen unbekannten Eintrag; er muss vor der Referenz angelegt sein, auch innerhalb derselben Sendung), `idTaken`
  (die ID gehoert einer anderen Art oder einem anderen Konto) und `notDeleted` (`purged` auf einem Eintrag, der nicht
  im Papierkorb liegt). Ein Paket wird nie als Ganzes wegen einer einzelnen Aenderung abgelehnt. Eine Wiederholung mit
  bekannter `changeId` wird ignoriert und bestaetigt.
- **Abgelehnte Aenderungen in der App (Version 1):** Eine abgelehnte Aenderung verlaesst die Warteschlange. Die App
  holt fuer dieses Feld den Serverstand (einen Durchlauf ab Cursor 0, bei dem die abgelehnten Felder den Serverstand
  ohne Zeitvergleich uebernehmen; nach einem abgelehnten `purged` der ganze Eintrag), damit Geraet und Server nicht
  dauerhaft auseinanderlaufen. Danach erscheint einmal ein Hinweis ("Eine Aenderung an 'Titel' konnte nicht
  gespeichert werden und wurde zurueckgesetzt") mit uebersetztem Grund. Die App prueft Grenzwerte vor dem Speichern,
  Ablehnungen sollen selten sein.
- **Abbildung in der App (`App.Infrastructure/Sync`):** Titel/Name, Notiz und Erinnerung wie unter "Was abgeglichen
  wird". Eine leere Notiz geht als `null`. Der Eingang geht als `listId = null`, und `null` kommt als Eingang zurueck;
  der Eingang selbst wird nie als Liste gesendet. Listenfarbe: die sieben Farben des Designs als Schluessel
  (`green` `#2E9E6A`, `orange` `#E07B39`, `olive` `#5E9E2F`, `gray` `#7F91A5`, `blue` `#3B7DD8`, `violet` `#8A5CD1`,
  `teal` `#139A9A`), eine eigene Hex-Farbe unveraendert. Ein unbekannter Farbschluessel zeigt die Standardfarbe.
  Symbol: Lucide-Name in Kleinschreibung mit Bindestrichen (`ShoppingCart` ist `shopping-cart`).
- **Warteschlange in der App:** Ausloeser in SQLite merken jede Aenderung eines abgeglichenen Feldes in derselben
  Transaktion vor (Tabelle `sync_pending`, ein Eintrag je Eintrag und Feld, also automatisch zusammengefasst). Die
  `changeId` wird vor dem Senden vergeben und gespeichert und bleibt bis zur Bestaetigung gleich. Aendert sich das Feld
  waehrend des Sendens, bekommt es eine neue `changeId` und bleibt vorgemerkt. Gesendet wird in der Reihenfolge Ordner,
  Listen, Aufgaben, `purged` zuletzt. Abgeholte Werte werden mit gesetzter Sperre (`sync_gate`) geschrieben und nicht
  zurueckgesendet. Der Cursor und der Zeitpunkt des letzten Abgleichs stehen je Serveradresse und Konto in
  `sync_state` und werden in derselben Transaktion gespeichert wie die abgeholten Daten. Beim Abmelden wird
  `sync_state` geloescht und alle Daten werden fuer das naechste Konto zum Senden vorgemerkt. Die Geraete-ID liegt in
  `device.json` neben der Datenbank und bleibt bei Abmelden und Kontowechsel erhalten.
- **Fortlaufende Nummer:** Jede gespeicherte Aenderung erhaelt sie, egal ob aus Sync oder REST-API. Sie wird
  ausschliesslich vom Server je Nutzer streng aufsteigend vergeben, nie vom Client gesendet, und erscheint im
  Pull nur als `nextCursor` der Seite.
- **Papierkorb auf dem Server:** Geloeschte Eintraege werden 30 Tage nach dem Loeschen endgueltig entfernt
  (taeglicher Job). "Papierkorb leeren" in der App sendet das Sync-Kommando `purged = true`. Es ist kein
  Feld der API und kein Feld des Datenmodells, sondern nur ein Befehl im Abgleich (Ausnahme zu "Namen wie in
  der API"). Kodierung im Push-Paket: derselbe Rahmen wie eine Aenderung (`changeId`, `kind`, `id`, `changedAt`) mit
  dem reservierten `field` = `"purged"` und `value` = `true`. Der Server erkennt daran das Kommando, vergleicht keine
  Zeitstempel und speichert es nicht als Feld des Eintrags, aber als normalen Aenderungsdatensatz (Aufbewahrung 90 Tage
  wie jede Aenderung). Er erscheint im Pull mit `field` = `"purged"`, damit andere Geraete den Eintrag ebenfalls
  entfernen. Idempotent ist es ueber die `changeId`. Jeder andere `value` ergibt `rejected` mit Grund `invalidValue`.
  Das Kommando wirkt nur auf Eintraege im Papierkorb (`deleted` = true); fuer einen nicht geloeschten Eintrag ergibt es
  `rejected` mit Grund `notDeleted`, damit ein spaet wiederholtes Kommando nie einen neu angelegten Eintrag entfernt.
  Der Server entfernt den Eintrag dann sofort und legt eine Loeschmarkierung an. Weitere Aenderungen fuer diese ID werden
  bestaetigt und ignoriert. Das gilt ebenso fuer die Entfernung durch den 30-Tage-Job. Die App behaelt einen endgueltig
  geloeschten Eintrag lokal als Markierung (Titel leer, im Papierkorb) und sendet nur noch `deleted` und `purged`.
- **Aufbewahrung:** Der Server haelt Aenderungsdatensaetze fuer Pull 90 Tage nach dem Speichern. Die
  `changeId` (Schutz vor Wiederholungen) liegt im selben Datensatz und gilt daher ebenfalls 90 Tage; es gibt
  keinen zweiten Speicher. Loeschmarkierungen (ID, Art, Nummer) werden beim endgueltigen Entfernen eines
  Eintrags angelegt (durch den 30-Tage-Job oder `purged`) und 90 Tage ab diesem Zeitpunkt gehalten, also
  hoechstens 120 Tage nach dem Loeschen. Aenderungen fuer eine endgueltig entfernte ID werden bestaetigt und
  ignoriert. Nach Ablauf der Markierung gilt die ID als unbekannt: Eine so spaete Aenderung legt den Eintrag
  neu an, es geht dabei nichts verloren. Beim Aufraeumen merkt er sich je Nutzer die hoechste entfernte Nummer,
  egal ob Aenderung oder Markierung.
- **Vollstaendiger Stand:** Liegt der Cursor unter dieser Nummer (ein Geraet, das laenger offline war), antwortet
  Pull mit `reset: true`, leerem `changes` und `nextCursor` 0. Die App verwirft daraufhin ihren Bestand und holt
  ab Cursor 0 neu, jedes Feld mit seinem Zeitstempel und seiner Geraete-ID (`device`). Verworfen werden alle
  Eintraege ausser dem Eingang und denen mit ausstehenden Aenderungen: Die Warteschlange bleibt, und ihre Eintraege
  werden mit dem Serverstand je Feld zusammengefuehrt (neuester Zeitstempel gewinnt). Verlangt der Server im selben
  Durchlauf noch einmal einen Neuanfang, bricht die App mit einem Fehler ab, statt zu wiederholen. Nur lokale
  Daten der verworfenen Eintraege (`Repeat`, `CompletedExpanded`, Ordner `Collapsed`, Schritte) gehen dabei verloren.
- **Pull-Antwort:** `{ "changes": [...], "nextCursor": 123, "hasMore": false, "reset": false }`.
  Die App speichert den Cursor erst, wenn die abgeholten Daten lokal gespeichert sind, in derselben Transaktion.
  Eine Seite hat hoechstens 500 Aenderungen (Anfrage-Parameter `limit`, Standard 100, groesser wird abgelehnt; die App fragt mit 500).
  Dieser numerische Cursor (die fortlaufende Nummer) gilt nur fuer den Sync-Pull. Die REST-Seiten der API
  (Abschnitt "Regeln der API") nutzen davon unabhaengig einen opaken String-Cursor.
- **Rechte:** Push braucht die Policy `write`, Pull reicht Lesen. Zugriffstokens duerfen abgleichen, wenn ihr Recht passt.

## API

- **Pfade:** Alles unter `/api/v1`, JSON in camelCase.
- **Fehler:** Problem Details nach RFC 9457 mit stabilem `type`, z. B.
  `https://huskety.app/problems/validation`. Die App uebersetzt anhand von `type`, nie anhand des Textes.
- **Fremde Daten:** Zugriff auf Eintraege anderer Nutzer ergibt 404, nicht 403.
- **Aenderungen ueber die API:** Der Server setzt den Zeitstempel auf "jetzt". Geloeschtes kommt in den Papierkorb.
- **Seiten und OpenAPI:** Siehe "Regeln der API".

## Datenmodell auf dem Server

- **Tabellen:** `folders`, `lists`, `tasks`, angelegt in US-404. Der Sync (US-406) baut darauf auf.
- **Felder:** Jedes aenderbare Feld ist ein `Stamped<T>` (Wert, Zeitstempel, Geraete-ID), in EF Core als
  Owned Type auf drei Spalten abgebildet (`title_value`, `title_changed_at`, `title_device`).
  Dazu je Zeile `id` (UUIDv7), `owner_id` und `created_at`.
- **Loeschen ist ein Feld:** `deleted` als `Stamped<bool>`. Der Zeitstempel ist der Loeschzeitpunkt.
- **Eingang:** Aufgaben mit `listId = null`. Es gibt keine eigene Eingangs-Liste.
- **Geraete-ID bei API-Aenderungen:** Die UUIDv7 der Sitzung bzw. des Zugriffstokens, mit dem geaendert wurde
  (ein ID-Raum mit den Geraete-IDs der App, siehe "Abgleich").

## Felder der API

| Eintrag  | Felder                                                                                      |
|----------|---------------------------------------------------------------------------------------------|
| Ordner   | `id`, `name`, `sortOrder`, `createdAt`, `updatedAt`                                          |
| Liste    | `id`, `name`, `folderId`, `color`, `icon`, `sortMode`, `sortOrder`, `createdAt`, `updatedAt` |
| Aufgabe  | `id`, `listId`, `title`, `note`, `dueDate`, `dueTime`, `reminderAt`, `completed`, `sortOrder`, `createdAt`, `updatedAt` |

- `dueDate` als `YYYY-MM-DD`, `dueTime` als `HH:mm`, `reminderAt` als lokale Zeit `YYYY-MM-DDTHH:mm`.
- `sortMode` ist `manual` oder `due`, Pflichtfeld und nicht leerbar. Die REST-API hat dafuer keinen Standardwert
  (ein POST ohne `sortMode` ergibt 400 `validation`). Der Standard `manual` gilt nur beim Anlegen per Abgleich
  (siehe "Anlegen") und fuer neue Listen in der App.
- `sortOrder` hat denselben Typ wie in der App-Domain.
- `createdAt` und `updatedAt` sind nur lesbar. `updatedAt` ist der neueste Zeitstempel aller Felder.
- Wiederholung, Unteraufgaben, Anhaenge und Mitglieder sind nicht Teil von Version 1.

## Regeln der API

- **POST:** `id` darf mitgeschickt werden, muss dann aber eine UUIDv7 sein (sonst 400 `validation`).
  Ohne `id` erzeugt der Server eine UUIDv7 (einzige Ausnahme zu "IDs" unter "Daten", fuer Clients ohne eigene
  ID-Erzeugung).
  Eine vorhandene ID des eigenen Nutzers ergibt 409. Gehoert die ID einem anderen Nutzer, antwortet der Server
  mit 404 wie bei fremden Daten (kein 409, damit die Existenz fremder IDs nicht preisgegeben wird); der
  Eintrag wird dann nicht angelegt.
- **PATCH:** JSON Merge Patch (`application/merge-patch+json`). Fehlendes Feld heisst "nicht aendern",
  `null` heisst "leeren", nur bei Feldern, die leer sein duerfen. Unbekannte Felder ergeben 400.
  PATCH auf geloeschte Eintraege ergibt 404.
- **DELETE und Wiederherstellen:** DELETE setzt `deleted`. Geloeschtes liefert die API nie aus.
  `POST …/{id}/restore` stellt aus dem Papierkorb wieder her. Fehlt die Liste einer Aufgabe, kommt sie in den Eingang.
- **Kaskade wie in der App:** Eine geloeschte Liste nimmt ihre Aufgaben mit in den Papierkorb.
  Ein geloeschter Ordner nimmt **nichts** mit, seine Listen bekommen `folderId = null`.
- **Filter:** `due=today` (heute faellig **und** ueberfaellig, nur offene), `due=overdue`.
  Massgeblich ist die Zeitzone des Kontos.
- **Seiten:** Gilt fuer die REST-Listen, nicht fuer den Sync-Pull (der hat den numerischen Cursor und eine eigene
  Seitengroesse von hoechstens 500 Aenderungen, siehe "Pull-Antwort" unter "Abgleich"). Standard 100, hoechstens 500 Eintraege je Abruf. Antwort `{ "items": [...], "nextCursor": "…" | null }`.
  Der Cursor ist opak und sortiert nach `id` aufsteigend. Die Reihenfolge fuer die Anzeige bestimmt der Client
  ueber `sortOrder`.
- **Validierung:** 400 mit Problem-Type `validation` und `errors` je Feld, wie `ValidationProblemDetails`.
- **Konto:** `GET` und `PATCH /api/v1/account`, in Version 1 nur mit `timeZone`.
- **Rechte:** Sitzungen duerfen lesen und schreiben. Schreibende Endpunkte haengen an einer Policy `write`,
  die Zugriffstokens in US-405 einschraenken.
- **OpenAPI:** Wird aus dem Code erzeugt, liegt unter `docs/openapi/v1.json` im Repo und ist unter
  `/api/v1/openapi.json` ohne Anmeldung abrufbar. Ein Test vergleicht beide.

## Server

- **Technik:** ASP.NET Core mit Minimal APIs, EF Core mit Npgsql, Verwaltungsseite mit Razor Pages.
  Keine weiteren Frameworks ohne Rueckfrage.
- **Betrieb:** Lauscht intern per HTTP auf Port 8080, HTTPS uebernimmt der Reverse Proxy.
  Image `ghcr.io/<github-name>/huskety-server` fuer amd64 und arm64.
- **Migrationen:** Laufen beim Start, abgesichert durch eine Advisory Lock. Nur ueber EF-Core-Migrationen.
- **Geheimnisse:** KI-Schluessel und ntfy-Tokens werden mit ASP.NET Data Protection verschluesselt.
  Die Schluessel liegen im Volume `/data/keys` und muessen mitgesichert werden.
- **Logs:** Strukturiert und ohne Inhalte. Erlaubt sind IDs, Status, Dauer und Fehlerart. Nie Titel,
  Notizen, Fotos, erkannter Text, Passwoerter, Schluessel oder Tokens.

## Anmeldung und Tokens

- **Passwoerter:** Mindestens 10 Zeichen. Gespeichert mit dem `PasswordHasher` von ASP.NET Core Identity.
- **Anmeldename:** Benutzername, keine E-Mail-Adresse.
- **Sitzungen:** Opakes Bearer-Token, kein JWT und kein Cookie. Zufaellig (32 Byte), auf dem Server nur als
  SHA-256-Hash in der Tabelle `sessions`. Ein Token je Geraet, 90 Tage gueltig, bei jeder Nutzung verlaengert.
  Kein Refresh-Token. Die Verwaltungsseite (US-402) hat als einzige Ausnahme ein eigenes Cookie.
- **Persoenliche Zugriffstokens:** Praefix `hky_`, nur als Hash gespeichert. Recht "Lesen" oder
  "Lesen und Schreiben". Nie Zugriff auf Verwaltung, Token-Verwaltung oder Passwortaenderung.
  Ein Token laeuft nicht von selbst ab, kann aber jederzeit widerrufen werden (US-405) und wird bei
  Passwortwechsel, Zuruecksetzen, Sperren und Rollenwechsel des Kontos ebenfalls sofort widerrufen (siehe unten).
- **Fehlversuche:** Hoechstens 5 je Konto in 15 Minuten, danach wachsende Wartezeit (15, 30, dann hoechstens
  60 Minuten). Gezaehlt wird nur je Konto. Eine Begrenzung je IP-Adresse gibt es bewusst nicht. Dass jemand mit
  bekanntem Benutzernamen ein Konto voruebergehend sperren kann, ist in Kauf genommen.
- **Einmal-Passwoerter:** Vergibt der Server beim Anlegen eines Kontos und beim Zuruecksetzen. 16 Zeichen aus
  `ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789` (ohne die verwechselbaren `I`, `L`, `O`, `i`, `l`, `o`,
  `0`, `1`; beide Schreibweisen sind ausgeschlossen),
  erzeugt mit `RandomNumberGenerator` (Umsetzung in #65).
  Nur einmal angezeigt, nie geloggt. Danach muss das Konto sein Passwort aendern (`MustChangePassword`).
- **Ausstehender Passwortwechsel:** Der Login gelingt und liefert `mustChangePassword: true`. Bis zum Wechsel
  darf die Sitzung nur den Passwortwechsel und `POST /api/v1/auth/logout` aufrufen (Abmelden muss immer gehen).
  Alle anderen Endpunkte, auch die Sitzungsverwaltung, antworten mit 403 und Problem-Type
  `password-change-required`. In der Verwaltung fuehrt der Login zuerst auf die Seite "Passwort aendern".
- **Passwortwechsel:** `POST /api/v1/auth/change-password` mit altem und neuem Passwort. Beendet alle anderen
  Sitzungen und alle persoenlichen Zugriffstokens des Kontos und setzt `MustChangePassword` zurueck.
  Fuer Zugriffstokens nie erreichbar.
- **Sperren, Zuruecksetzen, Rollenwechsel:** Beenden sofort alle Sitzungen und widerrufen alle persoenlichen
  Zugriffstokens des Kontos (ein gestohlenes Token bleibt nach einem Zuruecksetzen nicht nutzbar). Das Verwaltungs-Cookie
  prueft bei jeder Anfrage den `SecurityStamp` des Kontos und wird bei Abweichung ungueltig.
- **Keine Hinweise auf Konten:** Falsches Passwort, gesperrtes Konto und fehlende Admin-Rolle in der
  Verwaltung ergeben dieselbe Fehlermeldung.
- **Selbstschutz:** Ein Admin kann sein eigenes Konto weder sperren noch loeschen noch herabstufen.
  Zusaetzlich gilt: Der letzte Admin bleibt immer erhalten.
- **Konto loeschen:** Laeuft ueber den Port `IAccountDataEraser`. Jede Story mit eigenen Daten pro Konto
  meldet dort ihre Loeschung an. Alles geschieht in einer Transaktion.
- **Im Geraet:** Tokens nur ueber `ISecretStore`, nie in SQLite. Desktop (Windows, macOS, Linux):
  `Devlooped.CredentialManager`. Android: eigene Umsetzung mit Android Keystore (AES-GCM) und
  SharedPreferences. Linux ohne Secret Service: Datei mit Rechten 600 und Hinweis in der App.
  Die Serveradresse ist kein Geheimnis und liegt in der normalen Einstellungsdatei.
- **Geraete:** Name wird vorbelegt (Desktop: Rechnername, Android: Geraetemodell), ist bei der Anmeldung
  aenderbar, hoechstens 100 Zeichen, leer wird zu "Unbekanntes Geraet". `GET /api/v1/auth/sessions`
  (mit `current`), `DELETE /api/v1/auth/sessions/{id}`, `POST /api/v1/auth/logout` (204).
- **App-Version:** Kommt aus `<Version>` in `Directory.Build.props`, beim Release aus dem Tag gesetzt,
  gelesen ueber `AssemblyInformationalVersion`. Die kleinste unterstuetzte App-Version ist eine Konstante
  im Server-Code und wird nur in Pull Requests geaendert, die die API inkompatibel aendern.
- **`GET /api/v1/info`:** Ohne Anmeldung. Liefert nur `serverVersion`, `minAppVersion` und `apiVersion`.
- **Serveradresse in der App:** HTTPS immer. HTTP nur nach Bestaetigung und nur, wenn die Adresse nach der
  Namensaufloesung privat ist: `127.0.0.0/8`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`,
  `100.64.0.0/10`, `::1`, `fc00::/7`. Das schliesst `localhost` und `.local`-Namen ein, wenn sie auf solche
  Adressen zeigen. Link-Local (`169.254.0.0/16`, `fe80::/10`) ist ausgenommen, weil dort Cloud-Metadatendienste
  (z. B. `169.254.169.254`) liegen und Klartext-HTTP Tokens offenlegen koennte.

## Konfiguration

| Variable                   | Pflicht | Inhalt                                                                  |
|----------------------------|---------|-------------------------------------------------------------------------|
| `HUSKETY_DB`               | ja      | Npgsql-Connection-String. Fehlt er, beendet sich der Server mit Meldung. |
| `HUSKETY_PUBLIC_URL`       | nein    | Oeffentliche Adresse, nur fuer Links und Ausgaben. Keine Host-Pruefung.  |
| `HUSKETY_TRUSTED_PROXIES`  | nein    | IPs und CIDR-Netze, kommagetrennt. Leer: keine Forwarded Headers.        |
| `HUSKETY_DEFAULT_TIMEZONE` | nein    | IANA-Name, Standard `UTC`. Ungueltiger Name: Server beendet sich.       |

- **CORS:** Aus. Die API wird nur von den eigenen Apps und von Skripten genutzt, nicht aus dem Browser.
- **Fehlerhafte Konfiguration:** Der Server prueft alle Variablen beim Start, nennt jede fehlerhafte und
  beendet sich mit einem Exit-Code ungleich 0.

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

## Ersteinrichtung

- **API:** `GET /api/v1/setup/status` (oeffentlich, liefert nur `adminRequired`), `POST /api/v1/setup` mit
  Code, Benutzername und Passwort. Ist schon ein Admin vorhanden: 409 mit Problem-Type `setup-completed`.
  Pruefen und Anlegen muessen atomar sein (eine Transaktion plus Unique-Constraint, der hoechstens einen
  Ersteinrichtungs-Admin zulaesst). Bei parallelen Aufrufen gelingt genau einer, alle anderen bekommen 409.
- **Oberflaeche:** Die HTML-Einrichtungsseite kommt mit der Verwaltungsseite in US-402.
  Bis dahin laeuft die Einrichtung ueber die API.
- **Code:** 12 Zeichen aus `ABCDEFGHJKMNPQRSTUVWXYZ23456789`, erzeugt mit `RandomNumberGenerator`.
  Er ist ein Geheimnis und die einzige begruendete Ausnahme von der Logs-Regel: Weil es bis US-402 keine
  Oberflaeche gibt, schreibt der Server ihn als `XXXX-XXXX-XXXX` einmal beim Start auf die Konsole (stdout),
  nur solange kein Admin existiert. Er gilt 30 Minuten ab Erzeugung (Serverstart); danach wird er wie ein
  falscher Code abgelehnt, der Server schreibt einen Hinweis ohne Code auf die Konsole, und ein Neustart
  erzeugt einen neuen Code. So bleibt ein in Container- oder journald-Logs gelandeter Code nicht dauerhaft
  verwendbar (Umsetzung in #65). Er gelangt in keinen anderen Log-Kanal und wird nie gespeichert (nur im
  Speicher). Eingabe ohne Bindestriche und ohne Unterscheidung von Gross- und
  Kleinschreibung erlaubt. Vergleich mit `CryptographicOperations.FixedTimeEquals`.
- **Fehlversuche:** Hoechstens 5 falsche Codes je Quelladresse (IPv6: je /64-Netz, hinter Proxy die
  weitergeleitete Client-Adresse, aber nur von konfigurierten Proxys) in 15 Minuten, danach ist diese Adresse 15 Minuten
  gesperrt. Es gibt keine globale Sperre, damit Unbefugte die Einrichtung nicht fuer alle blockieren koennen.
  Wer die Konsole liest, kennt den Code ohnehin; davor schuetzt die Sperre nicht, sondern der Zugriff auf den
  Server. Gegen verteiltes Raten schuetzt die Codelaenge (12 Zeichen aus 31, rund 59 Bit). Ein Neustart
  erzeugt einen neuen Code und setzt die Zaehler zurueck. (Umsetzung in #65)

## Tests und CI

- **Integrationstests:** Mit Testcontainers gegen echtes PostgreSQL, markiert mit `[Trait("Category", "Integration")]`.
  Sie laufen im Linux-Job der CI, wo Docker verfuegbar ist, und werden dort nie still uebersprungen.
  Auf Windows und macOS werden sie per Filter ausgelassen.
- **Workflows:** Dateien unter `.github/workflows/` aendert nur der Maintainer. Werden Aenderungen gebraucht,
  steht ein Entwurf im Text des Pull Requests.

## Veroeffentlichung

- **F-Droid frueh pruefen (vorlaeufig):** Gleich nach US-301 ein Probebau auf dem F-Droid-Buildserver.
- **Abhaengigkeiten:** Nur freie Lizenzen, keine Google Play Services, kein Firebase, kein Tracking.
- **Lizenzhinweise:** Jede neue Abhaengigkeit mit Lizenz in `THIRD_PARTY_NOTICES.md`.

## Spaeter

- **Liste "Nicht abgeglichen":** Abgelehnte Aenderungen zeigt die App in Version 1 nur einmal als Hinweis (siehe
  "Abgelehnte Aenderungen in der App"). Eine Ansicht mit Grund, "Erneut senden" und "Verwerfen" (dabei den Serverstand
  des Feldes holen) und ein dauerhafter Hinweis folgen spaeter.
