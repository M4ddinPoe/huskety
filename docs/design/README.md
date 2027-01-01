# Huskety Design: Schneefeld

Verbindliche Vorgabe fuer die Oberflaeche. Weiche weisse Karten auf eisblauem Grund,
Listen mit farbigen Symbolen im Mittelpunkt, Eisblau als einzige Akzentfarbe.

Referenzbilder in diesem Ordner:

- `C · Smartphone.png`: Listenuebersicht (Kacheln, Ordner, Scan-Karte, Tab-Leiste, Plus-Knopf)
- `C · Desktop.png`: "Heute" nach Listen gruppiert, Details einer ueberfaelligen Aufgabe

Bei Abweichungen zwischen Bild und diesem Text gilt der Text.

## Farben (helles Thema)

Alle Werte gehoeren nach `App/Styles/Colors.axaml`, jeweils als `…Color` und `…Brush`.

| Schluessel          | Wert      | Verwendung                                              |
|---------------------|-----------|---------------------------------------------------------|
| `Background`        | `#EAF3F9` | Fenster- und Seitenhintergrund                          |
| `Surface`           | `#FFFFFF` | Karten, Paneele, Tab-Leiste                             |
| `SurfaceSubtle`     | `#EAF3F9` | Eingabefelder und Notizen auf weissen Karten            |
| `TextPrimary`       | `#16263D` | Text, Titel                                             |
| `TextSecondary`     | `#56677A` | Metadaten, Abschnittstitel, Zaehler                     |
| `Divider`           | `#E5EDF3` | Trennlinien in Karten                                   |
| `CheckboxBorder`    | `#7F91A5` | Rand offener Checkboxen                                 |
| `Accent`            | `#5CC8F2` | Plus-Knopf, Scan-Symbol, erledigte Checkbox (Flaeche)   |
| `OnAccent`          | `#16263D` | Text auf `Accent` (Primaerbutton), in beiden Themen gleich |
| `Banner`            | `#16263D` | `appBanner`, in beiden Themen gleich                    |
| `ScanCard`          | `#16263D` | `scanCard`, in beiden Themen gleich (dunkel)            |
| `LogoTile`          | `#7DD3F7` | Kachel hinter dem App-Symbol, in beiden Themen gleich   |
| `AccentSubtle`      | `#D4EEFA` | Aktiver Menuepunkt, aktiver Tab, ausgewaehlte Aufgabe   |
| `AccentText`        | `#0E5A80` | Text und Symbole auf `AccentSubtle`                     |
| `Danger`            | `#B3362F` | Ueberfaellig (immer mit Symbol und Text)                |
| `DangerSubtle`      | `#FDECEA` | Hinweis "Ueberfaellig" in den Details                   |
| `TodaySubtle`       | `#FFF1D6` | Kachel "Heute", Hintergrund des Symbols                 |
| `TodayText`         | `#9A5B00` | Kachel "Heute", Symbol                                  |
| `OnDark`            | `#FFFFFF` | Text auf `Banner` und `ScanCard` (je ca. 15 : 1)        |
| `OnDarkSecondary`   | `#C9D6E3` | Untertitel auf `Banner` und `ScanCard` (ca. 11 : 1)     |
| `DangerOnDark`      | `#FF8A80` | Fehlersymbol auf `Banner`, in beiden Themen gleich      |

App-Symbol fuer Fenster, Taskleiste, Dock und Startbildschirm: Quelle ist `icon/huskety.svg` (Husky auf
`LogoTile`). Nach Aenderungen `swift docs/design/icon/generate.swift` ausfuehren (nur macOS) und
`appicon_foreground.xml` der Android-App von Hand nachziehen.

Manuelle Pruefung nach dem Neuerzeugen (Erzeugung nur auf macOS moeglich):
- `huskety.ico` in der macOS-Vorschau oeffnen: alle 9 Groessen muessen in der Seitenleiste erscheinen, nicht
  kopfstehend, ohne dunkle Raender an weichen Kanten (Un-Premultiplikation) und ohne vertauschte Farben.
  Unter Windows zusaetzlich Explorer (kleine bis extra grosse Symbole) und Titelleiste ansehen.
- macOS-Bundle: `./build.sh run` (baut das Bundle und startet daraus; `dotnet run` startet nicht aus dem
  Bundle, `RunCommand` wird dort nicht ausgewertet). Im Dock muessen Name "Huskety" und Symbol erscheinen;
  `ps -o command= -p <pid>` muss einen Pfad unter `bin/Debug/macOS/Huskety.app/Contents/MacOS/` zeigen.
- `huskety.ico` wird automatisch geprueft (`tests/Huskety.App.Tests/Icons/IcoFileTests.cs`: Header, Eintraege,
  Offsets, BMP-/PNG-Aufbau). Die manuelle Sichtpruefung oben bleibt fuer Aussehen und Farben noetig.

Listenfarben (Auswahl beim Anlegen einer Liste, Symbol immer weiss darauf):

| Name    | Wert      | Name    | Wert      |
|---------|-----------|---------|-----------|
| Gruen   | `#2E9E6A` | Blau    | `#3B7DD8` |
| Orange  | `#E07B39` | Violett | `#8A5CD1` |
| Oliv    | `#5E9E2F` | Petrol  | `#139A9A` |
| Grau    | `#7F91A5` |         |           |

Accent `#5CC8F2` nie als Textfarbe auf Weiss verwenden (zu wenig Kontrast), dafuer `AccentText`.

### Dunkles Thema (vorlaeufig)

Noch nicht entworfen. Bis dahin gelten diese Werte, abgeleitet aus Entwurf B:

| Schluessel      | Wert      | Schluessel     | Wert      |
|-----------------|-----------|----------------|-----------|
| `Background`    | `#0F1A2B` | `Divider`      | `#24385A` |
| `Surface`       | `#1B2C45` | `CheckboxBorder` | `#7FA3C4` |
| `SurfaceSubtle` | `#0F1A2B` | `AccentSubtle` | `#1E4766` |
| `TextPrimary`   | `#EEF4F9` | `AccentText`   | `#8FDBFA` |
| `TextSecondary` | `#A3B6CA` | `Danger`       | `#FF8A80` |

Ergaenzt mit US-303 (ebenfalls vorlaeufig): `DangerSubtle` `#3D2128`, `TodaySubtle` `#4A3A1A`,
`TodayText` `#FFD28A`; `Accent`, `Banner`, `ScanCard`, `OnDark` und `OnDarkSecondary` bleiben gleich.

Listenfarben sind nur Vorschlaege: Eine Liste kann jede Hex-Farbe (`#RRGGBB`) haben, neue Listen
bekommen zufaellig eine der sieben Farben. Listensymbole sind Lucide-Icons (Paket `Lucide.Avalonia`),
gespeichert wird der Icon-Name.

Alle Textkombinationen muessen in beiden Themen mindestens 4,5 : 1 Kontrast haben.

## Schrift

Nunito (SIL Open Font License), als eingebettete Schrift in der App mitgeliefert, nicht aus dem Netz geladen.
Werte nach `App/Styles/Typography.axaml`. Die Dateien liegen in `App/Assets/Fonts` als feste Schnitte
(400, 600, 700, 800), erzeugt aus der variablen Schrift: Avalonia zeichnet aus der variablen Datei nur das duennste Gewicht.

| Klasse         | Groesse | Gewicht | Verwendung                                   |
|----------------|---------|---------|----------------------------------------------|
| `headline`     | 30      | 800     | Seitentitel Desktop ("Heute", Listenname)    |
| `headlinePhone`| 28      | 800     | Seitentitel Smartphone                       |
| `title`        | 22      | 800     | Aufgabentitel in den Details                 |
| `tileNumber`   | 26      | 800     | Zahl in den Kacheln                          |
| `brandName`    | 20      | 800     | "Huskety" im `appBanner`, `OnDark`           |
| `itemTitle`    | 16      | 700     | Aufgabe, Liste, Kachel (Seitenleiste 15)     |
| `body`         | 15      | 400     | Notiz, Eingabefeld, Feldwerte (600)          |
| `subtitle`     | 15      | 400     | Datum unter dem Seitentitel, `TextSecondary` |
| `counter`      | 14      | 700     | Zaehler der Listen, `TextSecondary` (Smartphone 15, 400) |
| `sectionTitle` | 14      | 800     | Ordner und Gruppen, Farbe `TextSecondary`    |
| `hintText`     | 14      | 700     | Text in `noteVersionHint`, Farbe `AccentText` |
| `meta`         | 13      | 400     | Uhrzeit, Notiz-Symbol, "Erstellt am"         |
| `overdue`      | 13      | 700     | "Seit gestern", Farbe `Danger`               |
| `tabLabel`     | 12      | 800     | Beschriftung der Tab-Leiste                  |

## Abstaende, Radien, Groessen

Werte nach `App/Styles/Spacing.axaml`. Raster in 4er-Schritten, dazu 14 fuer Zeilen.

- Abstaende: 4, 8, 12, 14, 16, 20, 24
- Radien: Paneele Desktop 24, Karten Smartphone 20, Eingabefelder 16, Aufgabenzeilen 14,
  Knoepfe und Kachelsymbole 12, Listensymbole 10, kleine Listensymbole 7
- Mindestgroesse fuer alles Antippbare: 44 × 44
- Eingabefeld 50 hoch, Tab-Leiste 56, Plus-Knopf 58, Checkbox 24 (Rand 2)
- Listensymbole: 32 in Listen, 26 in der Seitenleiste, 24 in Gruppenkoepfen
- Symbole: Linien, Strichstaerke 2, runde Enden, 20 Standard, 18 in Listen und Menues, 14 in Metadaten
- Schatten (`#16263D` mit 20 % Deckkraft, in `Colors.axaml`) nur fuer `fab`, die gezogene Zeile, den ueberlagerten Detailbereich
  und den Dialog "Fassungen" am Desktop

## Bausteine

Nach `App/Styles/Controls.axaml` und `Layout.axaml`. Namen sind die Style-Klassen.

- `panel`: weisse Karte, Radius 24 (Desktop) bzw. 20 (Smartphone), kein Schatten, kein Rand.
- `appBanner`: Leiste ganz oben ueber die volle Breite, Hintergrund `Banner`, Hoehe 64.
  Links App-Symbol (36 × 36) und "Huskety" (20, 800, `OnDark`), rechts Zahnrad-Knopf 44 × 44
  (`bannerButton`, Radius 12, Hintergrund Weiss mit 10 % Deckkraft): oeffnet und schliesst die App-Einstellungen.
- `syncIndicator`: Knopf 44 × 44 im `appBanner` links vom Zahnrad, nur mit angemeldetem Konto.
  Lucide-Symbole in 20: `cloud-check` (abgeglichen, `OnDarkSecondary`), `cloud-upload` (ausstehend, `Accent`),
  `cloud-alert` (Fehler, `DangerOnDark`, auf `Banner` lesbar; im Paket `Lucide.Avalonia` heisst es
  `CloudExclamationPoint`). Keine Animation.
  `AutomationProperties.Name` nennt den Zustand. Antippen zeigt letzte Abgleichzeit und gegebenenfalls den Fehler.
  Der Zustand ist nie nur Farbe: jeder Zustand hat ein eigenes Symbol und der Text steht im Flyout.
- `smartTile`: Kachel fuer "Heute" und "Eingang" in einer Zeile: farbiges Symbol 36 × 36 (Radius 12),
  Name, Zahl rechts. Ein zu langer Name (z. B. "Aujourd'hui") wird kleiner dargestellt, nicht abgeschnitten.
- Papierkorb (US-313): Eintrag unten in der Seitenleiste, am Smartphone unter der Listenuebersicht, gebaut wie
  "Heute" und "Eingang" als `listRow` mit Papierkorb-Symbol (Symbol links, Name, Zahl rechts). Die Ansicht hat Titel und "Papierkorb leeren" (`secondary`) oben,
  darunter die Abschnitte "Aufgaben" und "Listen" aus `taskRow`-Zeilen: Titel, darunter Herkunft und
  Loeschdatum (`meta`), rechts zwei `iconButton`: Wiederherstellen und Endgueltig loeschen.
  Endgueltiges Loeschen und Leeren fragen ueber `confirmBanner` mit `danger`-Knopf nach.
- `scanCard`: dunkle Karte (Hintergrund `ScanCard`, in beiden Themen dunkel) mit Kamera-Symbol auf `Accent`,
  Titel in `OnDark` und Untertitel in `OnDarkSecondary`.
  Am Desktop als dunkler Knopf unten in der Seitenleiste.
  Genauer (US-603c): Am Smartphone unter den Kacheln "Heute" und "Eingang", Radius 20, Padding 14, ganze Breite. Links
  `tileIcon` (36 × 36, Radius 12) mit Hintergrund `Accent` und Lucide `camera` in `OnAccent`, dann Titel "Zettel scannen"
  (`itemTitle`, `OnDark`) und darunter "Handschrift wird zu Aufgaben" (`meta`, `OnDarkSecondary`), rechts Pfeil
  (`chevron`, `OnDarkSecondary`). In der Seitenleiste als `scanButton`: gleicher Hintergrund, Radius 12, 44 hoch, ganze
  Breite, Kamera-Symbol (20, `Accent`) und Titel (`OnDark`), ohne Untertitel und Pfeil, Abstand 12 zum Eingabefeld darueber und 12 ueber dem Papierkorb.
  Hover und Druck aendern den Hintergrund nicht.
- Ansicht "Zettel scannen" (US-603c): `panel` in der Inhaltsflaeche wie der Papierkorb, oben `headline` "Zettel scannen".
  Ist ein Scan moeglich, stehen darunter "Foto aufnehmen" (`primary`, nur Android) und "Bild waehlen" (`secondary`,
  am Desktop allein und `primary`). Ohne Konto, ohne Verbindung oder ohne KI-Zugang steht dort stattdessen
  "Erneut versuchen" (`secondary`) und darunter ein `noticeBanner` mit Info-Symbol und Hinweis; Fehler eines Scans
  als `noticeBanner error`. Nach dem Scan folgt die Pruefansicht (US-604).
- Pruefansicht (US-604): ersetzt die einfache Liste der Vorschlaege aus US-603c. Solange sie offen ist, stehen
  "Foto aufnehmen" und "Bild waehlen" nicht da. Oben `sectionTitle` "Vorschlaege pruefen" und ein Hinweis (`meta`), dass
  erst "Uebernehmen" speichert. Darunter "Zielliste" (`fieldLabel`) mit Auswahlfeld (`ComboBox`): alle Listen samt
  Eingang, vorgewaehlt ist die zuletzt geoeffnete Liste, sonst der Eingang. Je Vorschlag eine `taskRow` mit dem Raster
  `scanSuggestion` (Spaltenabstand 8, Zeilenabstand 4): links die Checkbox (gesetzt = wird uebernommen, Name fuer
  Screenreader "Uebernehmen"), rechts daneben der Titel als `TextBox` (hoechstens 500 Zeichen), darunter das Datum als
  `DatePicker` und rechts davon ein `iconButton` mit Lucide `x` in 20 (Tooltip und Name "Datum entfernen", nur mit Datum).
  Ohne Datum steht der `DatePicker` leer da. Unten "Uebernehmen" (`primary`) und "Verwerfen" (`secondary`) nebeneinander.
  "Uebernehmen" ist gesperrt, solange nichts gewaehlt ist oder ein gewaehlter Titel leer ist. Danach schliesst die
  Pruefansicht und ein `noticeBanner` mit `check` nennt Zahl und Zielliste ("3 Aufgaben in Einkauf uebernommen").
  Scheitert das Speichern, steht wie bei Fehlern des Scans ein `noticeBanner error` unter dem Titel; schon gespeicherte
  Vorschlaege verschwinden,
  die uebrigen bleiben stehen. "Verwerfen" schliesst die Pruefansicht ohne Nachfrage und speichert nichts.
  Ohne Vorschlaege steht statt der Pruefansicht ein `noticeBanner` mit Info-Symbol, Titel "Nichts erkannt" (`itemTitle`),
  kurzem Text (`meta`) und rechts "Neu scannen" (`secondary`).
- `loadingState` (US-603c): Ladezustand fuer laengere Schritte mit Server. Zentriert untereinander mit Abstand 12: ein
  unbestimmter Fortschrittsbalken (`ProgressBar`, Breite 200, Hoehe 4, Radius 2, Fuellung `Accent`, Spur `AccentSubtle`),
  darunter der Schritt als Text (`meta`) und der Knopf "Abbrechen" (`secondary`). Keine weitere Animation.
  Der Text ist auch der Name fuer Screenreader.
- `listRow`: Listensymbol, Name, Zaehler, Pfeil. Mindesthoehe 52, Trennlinie ausser bei der letzten Zeile.
  Die Zeile fuellt immer die ganze Breite, das Symbol steht links, der Zaehler rechts. In der Seitenleiste 44 hoch,
  ohne Pfeil und Trennlinie.
- `listRow` beim Ziehen: Die Zeile hebt sich mit Schatten ab und folgt dem Zeiger, die Nachbarn ruecken in 160 ms
  zur Seite, beim Loslassen gleitet sie an ihren Platz. Escape bricht ab.
- Ordnerkopf: Name mit Pfeil klappt auf und zu, rechts ein Menue (umbenennen, loeschen).
- `taskRow`: Checkbox, Titel, darunter Metadaten. Ausgewaehlt: Hintergrund `AccentSubtle`, Radius 14.
  Ein Klick oeffnet die Details; Umbenennen, Notiz, Termine, Verschieben und Loeschen liegen dort.
  Erledigte Aufgaben: Titel in `TextSecondary` und durchgestrichen, nie nur ueber Farbe gekennzeichnet.
  Beim Umbenennen (Klick auf den Titel in den Details) wird der Titel zum Eingabefeld (Enter = uebernehmen, Escape = abbrechen).
- Eingabefeld ueber der Aufgabenliste (`entry`): Plus-Symbol links im Feld; Enter oder Plus legt an.
  Neue Listen und Ordner genauso, untereinander mit Abstand 8: am Desktop unten in der Seitenleiste, am Smartphone hinter dem `fab`.
- `settings`: Listeneinstellungen (Reihenfolge, Name, Farbe, Symbol, Ordner, Loeschen) im Detailbereich,
  geoeffnet ueber den Reglerknopf neben dem Listennamen.
- `appSettings` (US-314): App-Einstellungen (nicht die einer Liste) als `panel` ueber der gesamten Inhaltsflaeche, `headline`,
  darunter `sectionTitle` und Auswahlfeld. Aktuell nur die Sprache: "Systemsprache" plus jede vorhandene Sprache
  in ihrem eigenen Namen. Breite 420, am Smartphone volle Breite. Die Wahl wirkt sofort und gilt pro Geraet.
- `accountSection` (US-403): Bereich "Konto" in den App-Einstellungen, gebaut aus vorhandenen Bausteinen:
  `sectionTitle`, `fieldLabel`, Eingabefelder (`TextBox`), `primary`- und `secondary`-Knoepfe. Ohne Anmeldung:
  Hinweis zum lokalen Modus, Serveradresse, Name, Passwort, Geraetename, "Anmelden". Angemeldet: "Angemeldet als
  Name auf Server", Passwort aendern und die Geraeteliste (Name, zuletzt genutzt, `iconButton` zum Abmelden).
  Der lokale Modus ist ein gueltiger Zustand, beim ersten Start gibt es keinen Dialog.
  Ergebnisse stehen unter dem Formular: Erfolge ("Angemeldet", "Passwort geaendert") als `noticeBanner` mit `check`,
  Fehler als `noticeBanner error` mit kurzem Grund. Erscheint eine Meldung, scrollt die Seite zu ihr.
- Abmelden (US-410): "Abmelden" (`secondary`) und der Abmelde-Knopf beim eigenen Geraet loeschen die Daten des Kontos vom
  Geraet. Sind noch Aenderungen nicht uebertragen, steht darunter ein `confirmBanner` mit Titel (`itemTitle`), Text mit der
  Zahl der Aenderungen (`meta`) und den Knoepfen "Trotzdem abmelden" (`danger`) und "Abbrechen" (`secondary`). Ohne
  ausstehende Aenderungen meldet die App ohne Nachfrage ab.
- Passwortfelder (`TextBox.password`): Rechts im Feld ein Augen-Knopf (`revealToggle`, 44 × 44, Radius 12, transparent,
  Symbol `TextSecondary`), Lucide `eye` bzw. `eye-off` in 20. Antippen zeigt das Passwort im Klartext, erneutes Antippen
  verdeckt es wieder; aktiv mit `AccentSubtle` und `AccentText`. Tooltip und Name fuer Screenreader "Passwort anzeigen".
  Gilt fuer alle verdeckten Felder (Passwort, Passwort aendern, ntfy-Token).
- `noticeBanner` (US-403): Hinweisleiste mit Symbol, Text und optionaler Aktion, Radius 12. Hintergrund `AccentSubtle`
  fuer Hinweise, mit `error` `DangerSubtle` fuer Fehler. Unter dem `appBanner` zeigt sie "Bitte erneut anmelden"
  mit Knopf zu den Einstellungen, wenn das Token abgelaufen ist. Im Konto-Bereich zeigt sie Meldungen und den Hinweis
  auf die Dateiablage des Tokens (Linux ohne Secret Service).
- Bereich "Benachrichtigungen" (US-503c): Im Konto-Bereich unter den Zugriffstokens, nur angemeldet, gebaut aus
  vorhandenen Bausteinen. `sectionTitle`, kurze Erklaerung (`meta`), eine `noticeBanner` mit Info-Symbol und dem Hinweis,
  dass sich ein Handy mit ntfy und Huskety doppelt meldet, bei einem letzten Fehler des Versands eine `noticeBanner error`.
  Darunter Felder (`fieldLabel` und `TextBox`) fuer Server (Platzhalter: Standardadresse des Servers), Topic und Token
  (verdeckt, Platzhalter "Token gespeichert" bzw. "Optional"), "Token entfernen" (`secondary`, nur mit Token), die
  Checkbox "Titel ausblenden", dann "Speichern" (`primary`) und "Testnachricht senden" (`secondary`) nebeneinander und
  "ntfy ausschalten" (`secondary`, nur eingerichtet). Ergebnisse als `noticeBanner` (Erfolg mit `check`) bzw.
  `noticeBanner error`.
- Ungenaue Erinnerungen (US-501b): Nur Android ohne Berechtigung fuer genaue Alarme. In den App-Einstellungen unter
  "Darstellung" eine `noticeBanner` mit Info-Symbol, Titel "Erinnerungen koennen sich verspaeten" (`itemTitle`) und
  Erklaerung mit dem Weg in die Android-Einstellungen (`meta`).
- Bereich "Daten" (US-701b): In den App-Einstellungen unter "Darstellung" und vor "Konto", gebaut aus vorhandenen
  Bausteinen: `sectionTitle`, kurze Erklaerung (`meta`) und "Daten exportieren" (`secondary`), waehrend des Ladens
  deaktiviert. Der Knopf oeffnet den Speichern-Dialog des Systems. Ergebnisse darunter als `noticeBanner` mit `check`
  (gespeichert) bzw. `noticeBanner error` (keine Verbindung, Anmeldung abgelaufen, Fehler). Abbrechen zeigt nichts.
- Import (US-702b, US-702c): Im Bereich "Daten" unter dem Export, mit Konto und im lokalen Modus mit demselben Ablauf; nur
  Erklaerung, Nachfragetext und die Meldung zur unbekannten Version nennen "dieses Geraet" bzw. "diese App" statt Konto und
  Server. Kurze Erklaerung (`meta`) und "Daten importieren" (`secondary`), waehrend der Arbeit deaktiviert. Der Knopf oeffnet die Dateiauswahl des
  Systems. Danach ein `confirmBanner` mit Titel "Daten importieren?" (`itemTitle`), Text mit der Zahl der Listen und
  Aufgaben aus der Datei (`meta`) und den Knoepfen "Importieren" (`primary`, nichts wird ueberschrieben) und "Abbrechen"
  (`secondary`). Ergebnis darunter als `noticeBanner` mit `check` (importierte und uebersprungene Zahlen) bzw.
  `noticeBanner error` (Datei ungueltig, falsche Version, zu gross, keine Verbindung, Anmeldung abgelaufen, Fehler).
  Abbrechen in Dateiauswahl oder Nachfrage zeigt nichts.
- Erinnerungsmeldung (US-501c): Nur Android, Systemmeldung im Kanal "Erinnerungen". Ueberschrift ist der Aufgabentitel,
  darunter der Listenname (Eingang in der Sprache der App), eine Aktion "Erledigt". Symbol in der Statusleiste ist der
  einfarbig weisse Umriss des Kopfes aus `docs/design/icon/huskety.svg` (`ic_stat_reminder`), sonst gestaltet Android.
- `noticeBanner` Variante "Erinnerung" (US-502a): Am Desktop unter dem `appBanner`, auf Windows und macOS immer, auf Linux
  nur ohne Benachrichtigungsdienst (sonst Systemmeldung mit Aufgabentitel und Listenname). Hintergrund `AccentSubtle`,
  links Lucide `bell` in 20, dann Aufgabentitel (`itemTitle`) und darunter der Listenname (`meta`, Eingang in der
  Sprache der App), rechts die Knoepfe "Oeffnen" (`primary`, oeffnet die Aufgabe und schliesst die Leiste) und
  "Schliessen" (`secondary`). Hoechstens 3 Leisten untereinander, Abstand 8; weitere warten und ruecken nach, sobald
  eine geschlossen wird. Eine Aufgabe steht hoechstens einmal da. Die Leisten bleiben bis zum Schliessen stehen.
- `noticeBanner` Variante "Verpasste Erinnerungen" (US-502b): Am Desktop beim Start unter dem `appBanner`, auf allen
  Desktop-Systemen im Fenster, nur fuer Erinnerungen der letzten 7 Tage vor dem Start. Hintergrund `AccentSubtle`, links
  Lucide `bell` in 20, dann "3 verpasste Erinnerungen" bzw. "1 verpasste Erinnerung" (`itemTitle`), rechts "Anzeigen"
  (`primary`) und "Schliessen" (`secondary`). "Anzeigen" oeffnet ein Flyout (`missedReminders`, Breite 320, Abstand 8)
  mit `sectionTitle` "Verpasste Erinnerungen" und je Aufgabe einer Zeile: Checkbox zum Abhaken, Aufgabentitel (`itemTitle`)
  und Listenname (`meta`), rechts "Oeffnen" (`secondary`). Abgehakte und geoeffnete Aufgaben verschwinden aus dem Flyout,
  "Oeffnen" schliesst es. Ist keine Aufgabe mehr uebrig, verschwindet die Leiste.
- Lokale Aufgaben uebernehmen (US-409): Nach der ersten Anmeldung eines Kontos mit lokalen Eintraegen steht unter dem
  `appBanner` eine `noticeBanner` mit Info-Symbol, Titel (`itemTitle`), Text mit der Zahl der Aufgaben (`meta`) und den
  Knoepfen "Uebernehmen" (`primary`) und "Verwerfen" (`secondary`). "Verwerfen" fragt in derselben Leiste ueber ein
  `confirmBanner` mit `danger`-Knopf und "Abbrechen" (`secondary`) nach. Bis zur Wahl gleicht die App nicht ab.
- `noteVersionHint` (US-407): In den Details direkt unter der Notiz, nur wenn der Server andere Fassungen aufhebt
  (Sync-Feld `noteVersionCount`, auch offline). Hintergrund `AccentSubtle`, Radius 12, Padding wie `noticeBanner`.
  Links Lucide `history` in 18 (im Paket `Lucide.Avalonia` heisst es `RotateCcwClock`), dann der Text "Es gibt 1 andere
  Fassung" bzw. "Es gibt 2 andere Fassungen" (14, 700, `AccentText`), rechts der Knopf "Ansehen" (`secondary`).
- Ansicht "Fassungen" (US-407): `panel` ueber der Inhaltsflaeche. Am Desktop ein Dialog (Breite 640, zentriert,
  Abstand 20 oben und unten, Schatten wie der ueberlagerte Detailbereich), am Smartphone eine eigene Seite ueber die
  volle Breite ohne Schatten. Oben `headline` "Fassungen", darunter die Liste der Fassungen (hoechstens 200 hoch,
  scrollt): je Zeile Geraet (`itemTitle`), Datum (`meta`) und erste Zeile (`body`, gekuerzt); ausgewaehlt mit
  `AccentSubtle`, Radius 14. Darunter der Vergleich der gewaehlten Fassung: am Desktop nebeneinander, am Smartphone
  untereinander, links bzw. oben jeweils "Aktuell"; je Seite `sectionTitle` und der Text in einer `noteCard`.
  Unten "Diese Fassung wiederherstellen" (`primary`) und "Schliessen" (`secondary`). Offline, bei Fehlern oder ohne
  Fassungen steht statt Liste und Vergleich ein Hinweis (`meta`), offline "Fassungen sind nur mit Verbindung abrufbar".
- `groupHeader`: kleines Listensymbol und Listenname ueber den Aufgaben einer Liste.
- `detailField`: Symbol, Bezeichnung (Breite 92, `TextSecondary`), Wert (600).
- `fieldLabel` in Formularen: steht ueber dem Feld, linksbuendig und ohne feste Breite.
- `overdueBanner`: `DangerSubtle` mit Warnsymbol und Text in `Danger`, Radius 12.
- `fab`: Plus-Knopf 58 × 58, Radius 20, `Accent`, leichter Schatten. Nur Smartphone.
- `tabBar`: weiss, drei Tabs "Heute", "Listen", "Scannen" (Lucide `camera`; "Scannen" nur, wenn das Geraet scannen
  kann, sonst zwei Tabs); aktiver Tab mit `AccentSubtle`, Radius 16. Solange die App-Einstellungen offen sind, ist
  die Tab-Leiste ausgeblendet; zurueck geht es ueber das Zahnrad.
- Keine Verlaeufe, keine farbigen Seitenstreifen an Karten, keine Emojis.

## Aufbau

**Smartphone:** `appBanner` oben, darunter Seitentitel und Datum. Inhalt scrollt, unten
die Tab-Leiste, darueber rechts der Plus-Knopf. Listen, Aufgaben und Details oeffnen sich nacheinander.

**Desktop:** `appBanner` oben ueber die volle Breite. Darunter auf `Background` mit Abstand 20
rundum und zwischen drei Paneelen:
Seitenleiste (ca. 230, ohne Logo), Aufgaben (fuellt), Details (ca. 300). Unter 900 Breite werden die Details
zum ueberlagerten Bereich, unter 720 gilt der Smartphone-Aufbau.

## Sortierung der Aufgaben

Im Listenkopf sitzt rechts neben dem Titel der `sortButton` (Hintergrund `SurfaceSubtle`, Radius 12) mit Symbol
(Pfeile bzw. Kalender, mit Tooltip) und aktueller Sortierung ("Eigene Reihenfolge" oder "Nach Datum", 14, 700).
Ein Klick schaltet um. Am Smartphone entfaellt der Text zugunsten des Listennamens, das Symbol bleibt.
In der eigenen Reihenfolge lassen sich Zeilen ziehen (Maus und Stift sofort, Finger nach langem Druck).
Dabei verhaelt sich die `taskRow` wie die `listRow` beim Ziehen: Sie hebt sich mit Schatten ab (Hintergrund `Surface`,
leicht vergroessert) und folgt dem Zeiger, die anderen Aufgaben ruecken in 160 ms zur Seite und zeigen so die Luecke, in
der sie beim Loslassen landet. Mit dem Finger hebt sich die Zeile ab, sobald der lange Druck erkannt ist, noch bevor sie
bewegt wird; so ist der Ziehmodus sichtbar.
Nach Datum ist das Ziehen gesperrt. Die Wahl gilt je Liste.
