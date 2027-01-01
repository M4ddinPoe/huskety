# PoC: handwriting recognition

**English** · [Deutsch](README.de.md)

This proof of concept shows how well an AI model can read photographed, handwritten notes (to-do and shopping lists).
It is a throwaway prototype for Huskety's scan feature: a small console application that sends photos from a folder
to Mistral one after another and saves the recognised lines of each photo as a JSON file.

The scan feature is now built into the app and server, with its own code and its own prompt. How it works and how to
set it up is described in [docs/ai.md](../docs/ai.md). The PoC remains as a tool for trying out models and prompts on
your own notes.

The PoC is not part of the solution; `./build.sh` does not build or test it.

| Folder                          | Contents                                           |
|---------------------------------|----------------------------------------------------|
| `Huskety.Poc.Handwriting`       | Console application, settings and photo folder     |
| `Huskety.Poc.Handwriting.Tests` | Tests, run without a key and without network access |

## Requirements

- .NET SDK 10
- An API key from Mistral (or another OpenAI-compatible API whose model understands images)

## Usage

> **Caution:** The photos are sent to the configured provider, by default `https://api.mistral.ai/v1`. Only use notes
> for which that is acceptable.

1. Change into the application folder. Settings and photos are looked up in the current folder:

   ```bash
   cd poc/Huskety.Poc.Handwriting
   ```

2. Create local settings and enter `ApiKey` there:

   ```bash
   cp appsettings.Local.example.json appsettings.Local.json
   ```

3. Put photos (`.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`, at most 10 MB each) into `photos/`.

4. Start:

   ```bash
   dotnet run
   ```

5. Look at the results: for every recognised photo there is a file `output/<photo>.json`, for example
   `output/zettel-01.jpg.json`. Running again overwrites it.

If a photo fails, the reason is printed on the console and the run continues with the next one.

The output format and all settings (model, address, prompt, folders) are described in the
[application's README](Huskety.Poc.Handwriting/README.md).

## Tests

From the `poc/` folder:

```bash
dotnet test --project Huskety.Poc.Handwriting.Tests
```

## Do not commit

Keys (`appsettings.Local.json`), photos (`photos/`) and results (`output/`) stay local and are excluded via
`.gitignore`.
