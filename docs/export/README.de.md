# Exportformat `huskety-export`, Version 1

[English](README.md) · **Deutsch**

Ein Export enthaelt alle Ordner, Listen und Aufgaben eines Kontos als eine JSON-Datei. Das maschinenlesbare
Schema liegt in [`v1.schema.json`](v1.schema.json) (JSON Schema 2020-12). Die Datentypen dazu stehen in
`src/Huskety.Contracts/Export`, damit Server und App dasselbe Format schreiben.

## Abruf

`GET /api/v1/export` (Anmeldung noetig, Lesen reicht) liefert den Export des angemeldeten Kontos. Die Antwort kommt
als Datei `huskety-export-JJJJ-MM-TT.json`; das Datum ist der heutige Tag in der Zeitzone des Kontos.

## Aufbau

```json
{
  "format": "huskety-export",
  "formatVersion": 1,
  "exportedAt": "2026-12-24T11:00:00Z",
  "folders": [ { "id": "…", "name": "Privat", "sortOrder": 0, "createdAt": "…", "updatedAt": "…" } ],
  "lists": [
    { "id": "…", "name": "Inbox", "isInbox": true, "folderId": null, "color": null, "icon": null,
      "sortMode": "manual", "sortOrder": 0, "createdAt": "…", "updatedAt": "…" }
  ],
  "tasks": [
    { "id": "…", "listId": "…", "title": "Milch kaufen", "note": null, "dueDate": "2026-12-24", "dueTime": "09:00",
      "reminderAt": "2026-12-24T08:30", "completed": false, "completedAt": null, "sortOrder": 0,
      "createdAt": "…", "updatedAt": "…" }
  ]
}
```

| Feld | Bedeutung |
|------|-----------|
| `format`, `formatVersion` | Immer `huskety-export` und `1`. Leser pruefen beides, bevor sie den Rest lesen. |
| `exportedAt`, `createdAt`, `updatedAt`, `completedAt` | Zeitpunkte in UTC (ISO 8601 mit `Z`). |
| `id`, `folderId`, `listId` | Die IDs bleiben erhalten (UUID, kleingeschrieben). |
| `isInbox` | Genau eine Liste ist der Eingang. Aufgaben im Eingang verweisen mit `listId` auf ihn. |
| `color`, `icon` | Farbschluessel (z. B. `green`) bzw. Lucide-Name (z. B. `shopping-cart`), unbekannte Werte bleiben erhalten. |
| `sortMode` | `manual` oder `due`. |
| `sortOrder` | Reihenfolge innerhalb von Ordnern, Listen bzw. einer Liste, aufsteigend. |
| `dueDate`, `dueTime` | Faelligkeit als `YYYY-MM-DD` und `HH:mm`, lokale Zeit ohne Zeitzone. |
| `reminderAt` | Erinnerung als `YYYY-MM-DDTHH:mm`, lokale Zeit ohne Zeitzone. |
| `completedAt` | Erledigt-Zeitpunkt, nur bei `completed: true` gesetzt, sonst `null`. |

Alle Felder sind immer vorhanden, leere Werte stehen als `null`.

## Verweise

Jeder Verweis zeigt auf einen Eintrag desselben Exports: `folderId` auf einen Ordner oder `null`, `listId` immer auf
eine Liste. Liegt ein Ordner im Papierkorb, steht seine Liste ohne Ordner im Export (wie in der REST-API). Eine Aufgabe,
deren Liste fehlt, steht im Eingang.

## Import

`POST /api/v1/import` (Anmeldung noetig, Policy `write`) spielt eine Exportdatei in das angemeldete Konto ein, etwa eine
Sicherung oder den Export eines anderen Servers. Der Rumpf ist die Datei selbst als `application/json`, hoechstens 20 MB.

- **Nichts wird ueberschrieben:** Ordner, Listen und Aufgaben, deren ID es auf dem Server schon gibt, werden uebersprungen,
  auch wenn die ID einem anderen Konto gehoert, im Papierkorb liegt oder endgueltig entfernt wurde (Loeschmarkierung).
- **Eingang:** Die Liste mit `isInbox: true` wird nicht angelegt, ihre Aufgaben landen im Eingang des Kontos.
- **Verweise:** Ein Verweis zaehlt, wenn das Ziel mit demselben Import angelegt wird oder im Konto ausserhalb des
  Papierkorbs existiert. Sonst steht die Aufgabe im Eingang bzw. die Liste ohne Ordner.
- **Zeitstempel:** Angelegt wird wie ueber die REST-API: jedes Feld mit dem Zeitpunkt des Imports und der Kennung der
  Sitzung. `createdAt`, `updatedAt` und `completedAt` der Datei werden nicht uebernommen. Der Abgleich verteilt die
  importierten Eintraege danach an alle Geraete.
- **Ganz oder gar nicht:** Alles laeuft in einer Transaktion. Ist die Datei ungueltig oder scheitert etwas, ist nichts gespeichert.
- **Antwort:** `{ "folders": { "imported": 1, "skipped": 0 }, "lists": { … }, "tasks": { … } }`. Der Eingang zaehlt nicht mit.

| Status | Problem-Type | Wann |
|--------|--------------|------|
| 400 | `import-invalid` | Kein gueltiges JSON, `format` ist nicht `huskety-export`, ein Pflichtfeld fehlt oder ist `null`, ein unbekanntes Feld, ein Grenzwert ist ueberschritten, eine ID ist keine UUIDv7 oder doppelt, nicht genau ein Eingang |
| 413 | `import-too-large` | Die Datei ist groesser als 20 MB |
| 415 | `import-invalid` | Der Inhaltstyp ist nicht `application/json` |
| 422 | `import-version` | `formatVersion` ist nicht `1` |

## Import im lokalen Modus

Ohne Konto liest die App die Datei selbst ein (US-702c), mit denselben Regeln wie `POST /api/v1/import`: gleiche Pruefung
(ungueltige Datei, falsche Version, mehr als 20 MB), nichts wird ueberschrieben (auch Ids im Papierkorb gelten als vergeben),
der Eingang der Datei wird zum Eingang des Geraets, Verweise wie oben. Alles laeuft in einer SQLite-Transaktion ueber die
normalen Schreibwege; die angelegten Felder sind damit fuer den Abgleich vorgemerkt und gehen beim Uebernehmen der lokalen
Daten in ein Konto (US-409) mit. Eine `dueTime` ohne `dueDate` bleibt wie beim Server erhalten.

Der Export der App im lokalen Modus schreibt den Eingang mit einer festen UUIDv7 (dieselben Bytes wie die Kennung des
Eingangs, mit Version 7 gekennzeichnet), damit beide Importe ihn annehmen.

## Nicht enthalten

Papierkorb (geloeschte Eintraege und Aufgaben geloeschter Listen), Loeschmarkierungen, aufgehobene Notizfassungen,
Sitzungen, Zugriffstokens, KI- und ntfy-Einstellungen sowie die Zeitstempel und Geraete-IDs der einzelnen Felder.
