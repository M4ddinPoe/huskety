# Export format `huskety-export`, version 1

**English** · [Deutsch](README.de.md)

An export contains all folders, lists and tasks of an account as a single JSON file. The machine-readable schema is
[`v1.schema.json`](v1.schema.json) (JSON Schema 2020-12). The matching data types are in
`src/Huskety.Contracts/Export`, so that the server and the app write the same format.

## Retrieval

`GET /api/v1/export` (sign-in required, read access is enough) returns the export of the signed-in account. The
response comes as a file `huskety-export-YYYY-MM-DD.json`; the date is today in the account's time zone.

## Structure

```json
{
  "format": "huskety-export",
  "formatVersion": 1,
  "exportedAt": "2026-12-24T11:00:00Z",
  "folders": [ { "id": "…", "name": "Personal", "sortOrder": 0, "createdAt": "…", "updatedAt": "…" } ],
  "lists": [
    { "id": "…", "name": "Inbox", "isInbox": true, "folderId": null, "color": null, "icon": null,
      "sortMode": "manual", "sortOrder": 0, "createdAt": "…", "updatedAt": "…" }
  ],
  "tasks": [
    { "id": "…", "listId": "…", "title": "Buy milk", "note": null, "dueDate": "2026-12-24", "dueTime": "09:00",
      "reminderAt": "2026-12-24T08:30", "completed": false, "completedAt": null, "sortOrder": 0,
      "createdAt": "…", "updatedAt": "…" }
  ]
}
```

| Field | Meaning |
|-------|---------|
| `format`, `formatVersion` | Always `huskety-export` and `1`. Readers check both before reading the rest. |
| `exportedAt`, `createdAt`, `updatedAt`, `completedAt` | Points in time in UTC (ISO 8601 with `Z`). |
| `id`, `folderId`, `listId` | IDs are preserved (UUID, lower case). |
| `isInbox` | Exactly one list is the inbox. Tasks in the inbox refer to it with `listId`. |
| `color`, `icon` | Colour key (e.g. `green`) or Lucide name (e.g. `shopping-cart`); unknown values are preserved. |
| `sortMode` | `manual` or `due`. |
| `sortOrder` | Order within folders, lists or a list, ascending. |
| `dueDate`, `dueTime` | Due date as `YYYY-MM-DD` and `HH:mm`, local time without time zone. |
| `reminderAt` | Reminder as `YYYY-MM-DDTHH:mm`, local time without time zone. |
| `completedAt` | Completion time, only set when `completed: true`, otherwise `null`. |

All fields are always present; empty values are written as `null`.

## References

Every reference points to an entry in the same export: `folderId` to a folder or `null`, `listId` always to a list. If
a folder is in the trash, its lists appear without a folder in the export (as in the REST API). A task whose list is
missing appears in the inbox.

## Import

`POST /api/v1/import` (sign-in required, policy `write`) loads an export file into the signed-in account, for example a
backup or the export of another server. The request body is the file itself as `application/json`, at most 20 MB.

- **Nothing is overwritten:** folders, lists and tasks whose ID already exists on the server are skipped, even if the ID
  belongs to another account, is in the trash or was permanently removed (deletion marker).
- **Inbox:** the list with `isInbox: true` is not created; its tasks go into the account's inbox.
- **References:** a reference counts if the target is created by the same import or exists in the account outside the
  trash. Otherwise the task goes into the inbox, or the list has no folder.
- **Timestamps:** entries are created as through the REST API: every field with the time of the import and the ID of
  the session. `createdAt`, `updatedAt` and `completedAt` from the file are not taken over. Sync then distributes the
  imported entries to all devices.
- **All or nothing:** everything runs in one transaction. If the file is invalid or something fails, nothing is saved.
- **Response:** `{ "folders": { "imported": 1, "skipped": 0 }, "lists": { … }, "tasks": { … } }`. The inbox is not
  counted.

| Status | Problem type | When |
|--------|--------------|------|
| 400 | `import-invalid` | Not valid JSON, `format` is not `huskety-export`, a required field is missing or `null`, an unknown field, a limit is exceeded, an ID is not a UUIDv7 or is duplicated, not exactly one inbox |
| 413 | `import-too-large` | The file is larger than 20 MB |
| 415 | `import-invalid` | The content type is not `application/json` |
| 422 | `import-version` | `formatVersion` is not `1` |

## Import in local mode

Without an account, the app reads the file itself (US-702c), with the same rules as `POST /api/v1/import`: the same
checks (invalid file, wrong version, more than 20 MB), nothing is overwritten (IDs in the trash count as taken too), the
file's inbox becomes the device's inbox, and references work as above. Everything runs in one SQLite transaction
through the normal write paths; the created fields are therefore marked for sync and are included when the local data
is moved into an account (US-409). A `dueTime` without a `dueDate` is kept, as on the server.

In local mode, the app's export writes the inbox with a fixed UUIDv7 (the same bytes as the inbox ID, marked as
version 7), so that both imports accept it.

## Not included

The trash (deleted entries and tasks of deleted lists), deletion markers, kept note versions, sessions, access tokens,
AI and ntfy settings, and the per-field timestamps and device IDs.
