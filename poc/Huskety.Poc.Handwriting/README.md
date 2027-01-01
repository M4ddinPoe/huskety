# PoC: handwriting recognition with Mistral

**English** · [Deutsch](README.de.md)

A throwaway prototype for seeing how well photographed notes with real handwriting are recognised. It was created
before the scan feature in the app and server, which is described in [docs/ai.md](../../docs/ai.md). It only runs
locally on your own machine and is not part of the solution (`./build.sh` does not build it).

## Setup

1. Store the key locally (the file is excluded via `.gitignore`):

   ```bash
   cp appsettings.Local.example.json appsettings.Local.json
   ```

   and set `ApiKey` in it.
2. Put about 10 photos (`.jpg`, `.png`, `.webp`, `.gif`, at most 10 MB each) into `photos/`.
   Export iPhone photos in HEIC format as JPEG first.

## Running

From this folder:

```bash
dotnet run
```

For every photo, `output/<photo>.json` is created with the recognised lines:

```json
{
  "photo": "note-01.jpg",
  "model": "mistral-medium-latest",
  "durationMs": 2140,
  "lines": ["Milk", "Call the dentist"]
}
```

The console only shows file names, line counts and durations, never the recognised text.

## Settings

All values are in the `Recognition` section of `appsettings.json`; each of them can be overridden in
`appsettings.Local.json`.

| Key               | Meaning                                                                |
|-------------------|------------------------------------------------------------------------|
| `Endpoint`        | Base address of an OpenAI-compatible API; `/chat/completions` is appended |
| `Model`           | Model name, must understand images (e.g. `mistral-medium-latest`, `mistral-small-latest`) |
| `ApiKey`          | Key, only in `appsettings.Local.json`                                  |
| `JsonMode`        | Send `response_format: json_object` (set to `false` for servers that do not support it) |
| `Prompt`          | Instructions for the model                                             |
| `PhotosDirectory` | Photo folder, default `photos`                                         |
| `OutputDirectory` | Output folder, default `output`                                        |

## Tests

The parser and settings are covered in `../Huskety.Poc.Handwriting.Tests`. From `poc/`:

```bash
dotnet test --project Huskety.Poc.Handwriting.Tests
```

## What must not go into the repository

`appsettings.Local.json`, `photos/*` and `output/` are excluded. Before committing, check with `git status` that no
photos, no recognised text and no key show up.
