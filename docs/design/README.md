# Huskety Design: Schneefeld

Verbindliche Vorgabe fuer die Oberflaeche. Weiche weisse Karten auf eisblauem Grund,
Listen mit farbigen Symbolen im Mittelpunkt, Eisblau als einzige Akzentfarbe.

Referenzbilder in diesem Ordner:

- `C-Smartphone.png`: Listenuebersicht (Kacheln, Ordner, Scan-Karte, Tab-Leiste, Plus-Knopf)
- `C-Desktop.png`: "Heute" nach Listen gruppiert, Details einer ueberfaelligen Aufgabe

Bei Abweichungen zwischen Bild und diesem Text gilt der Text.

## Farben (helles Thema)

Alle Werte gehoeren nach `App/Styles/Colors.axaml`, jeweils als `…Color` und `…Brush`.

| Schluessel          | Wert      | Verwendung                                              |
|---------------------|-----------|---------------------------------------------------------|
| `Background`        | `#EAF3F9` | Fenster- und Seitenhintergrund                          |
| `Surface`           | `#FFFFFF` | Karten, Paneele, Tab-Leiste                             |
| `SurfaceSubtle`     | `#EAF3F9` | Eingabefelder und Notizen auf weissen Karten            |
| `TextPrimary`       | `#16263D` | Text, Titel, dunkle Scan-Karte                          |
| `TextSecondary`     | `#56677A` | Metadaten, Abschnittstitel, Zaehler                     |
| `Divider`           | `#E5EDF3` | Trennlinien in Karten                                   |
| `CheckboxBorder`    | `#7F91A5` | Rand offener Checkboxen                                 |
| `Accent`            | `#5CC8F2` | Plus-Knopf, Scan-Symbol, erledigte Checkbox (Flaeche)   |
| `AccentSubtle`      | `#D4EEFA` | Aktiver Menuepunkt, aktiver Tab, ausgewaehlte Aufgabe   |
| `AccentText`        | `#0E5A80` | Text und Symbole auf `AccentSubtle`                     |
| `Danger`            | `#B3362F` | Ueberfaellig (immer mit Symbol und Text)                |
| `DangerSubtle`      | `#FDECEA` | Hinweis "Ueberfaellig" in den Details                   |
| `TodaySubtle`       | `#FFF1D6` | Kachel "Heute", Hintergrund des Symbols                 |
| `TodayText`         | `#9A5B00` | Kachel "Heute", Symbol                                  |
| `OnDark`            | `#FFFFFF` | Text auf `TextPrimary`-Flaechen                         |
| `OnDarkSecondary`   | `#C9D6E3` | Untertitel auf `TextPrimary`-Flaechen                   |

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

Alle Textkombinationen muessen in beiden Themen mindestens 4,5 : 1 Kontrast haben.

## Schrift

Nunito (SIL Open Font License), als eingebettete Schrift in der App mitgeliefert, nicht aus dem Netz geladen.
Werte nach `App/Styles/Typography.axaml`.

| Klasse         | Groesse | Gewicht | Verwendung                                   |
|----------------|---------|---------|----------------------------------------------|
| `headline`     | 30      | 800     | Seitentitel Desktop ("Heute", Listenname)    |
| `headlinePhone`| 28      | 800     | Seitentitel Smartphone                       |
| `title`        | 22      | 800     | Aufgabentitel in den Details                 |
| `tileNumber`   | 26      | 800     | Zahl in den Kacheln                          |
| `itemTitle`    | 16      | 700     | Aufgabe, Liste, Kachel                       |
| `body`         | 15      | 400     | Notiz, Eingabefeld, Feldwerte (600)          |
| `sectionTitle` | 14      | 800     | Ordner und Gruppen, Farbe `TextSecondary`    |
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
- Symbole: Linien, Strichstaerke 2, runde Enden, 20 Standard, 14 in Metadaten

## Bausteine

Nach `App/Styles/Controls.axaml` und `Layout.axaml`. Namen sind die Style-Klassen.

- `panel`: weisse Karte, Radius 24 (Desktop) bzw. 20 (Smartphone), kein Schatten, kein Rand.
- `appBanner`: Leiste ganz oben ueber die volle Breite, Hintergrund `TextPrimary`, Hoehe 64.
  Links App-Symbol (36 × 36) und "Huskety" (20, 800, `OnDark`), rechts Zahnrad-Knopf 44 × 44
  (Radius 12, Hintergrund Weiss mit 10 % Deckkraft) zu den Einstellungen.
- `syncIndicator`: Knopf 44 × 44 im `appBanner` links vom Zahnrad, nur mit angemeldetem Konto.
  Lucide-Symbole in 20: `cloud-check` (abgeglichen, `OnDarkSecondary`), `cloud-upload` (ausstehend, `Accent`),
  `cloud-alert` (Fehler, `#FF8A80`). Keine Animation. `aria-label` nennt den Zustand. Antippen zeigt letzte
  Abgleichzeit und gegebenenfalls den Fehler.
- `smartTile`: Kachel fuer "Heute" und "Eingang" in einer Zeile: farbiges Symbol 36 × 36 (Radius 12),
  Name, Zahl rechts.
- `scanCard`: dunkle Karte (`TextPrimary`) mit Kamera-Symbol auf `Accent`, Titel und Untertitel.
  Am Desktop als dunkler Knopf unten in der Seitenleiste.
- `listRow`: Listensymbol, Name, Zaehler, Pfeil. Mindesthoehe 52, Trennlinie ausser bei der letzten Zeile.
- `taskRow`: Checkbox, Titel, darunter Metadaten. Ausgewaehlt: Hintergrund `AccentSubtle`, Radius 14.
- `groupHeader`: kleines Listensymbol und Listenname ueber den Aufgaben einer Liste.
- `detailField`: Symbol, Bezeichnung (Breite 92, `TextSecondary`), Wert (600).
- `overdueBanner`: `DangerSubtle` mit Warnsymbol und Text in `Danger`, Radius 12.
- `fab`: Plus-Knopf 58 × 58, Radius 20, `Accent`, leichter Schatten. Nur Smartphone.
- `tabBar`: weiss, drei Tabs "Heute", "Listen", "Scannen"; aktiver Tab mit `AccentSubtle`, Radius 16.
- Keine Verlaeufe, keine farbigen Seitenstreifen an Karten, keine Emojis.

## Aufbau

**Smartphone:** `appBanner` oben, darunter Seitentitel und Datum. Inhalt scrollt, unten
die Tab-Leiste, darueber rechts der Plus-Knopf. Listen, Aufgaben und Details oeffnen sich nacheinander.

**Desktop:** `appBanner` oben ueber die volle Breite. Darunter auf `Background` mit Abstand 20
rundum und zwischen drei Paneelen:
Seitenleiste (ca. 230, ohne Logo), Aufgaben (fuellt), Details (ca. 300). Unter 900 Breite werden die Details
zum ueberlagerten Bereich.
