# Exportformat `huskety-export`, Version 1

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

## Nicht enthalten

Papierkorb (geloeschte Eintraege und Aufgaben geloeschter Listen), Loeschmarkierungen, aufgehobene Notizfassungen,
Sitzungen, Zugriffstokens, KI- und ntfy-Einstellungen sowie die Zeitstempel und Geraete-IDs der einzelnen Felder.
