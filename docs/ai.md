# AI integration

**English** · [Deutsch](ai.de.md)

Huskety uses AI for exactly one feature: **scanning notes**. A photo of a handwritten or printed list becomes a set of
suggested tasks. AI is optional. Without it, only scanning is missing and everything else works as before. Recognising
dates while you type does not need AI either; it works offline with fixed rules.

Huskety does not ship a model of its own. The server calls a provider with an OpenAI-compatible API that you configure
yourself: a service such as Mistral, or a model on your own hardware.

**Contents:** [How a scan works](#how-a-scan-works) · [Requirements](#requirements) ·
[Setup for all accounts](#setup-for-all-accounts) · [Own access per account](#own-access-per-account) ·
[Local model](#local-model) · [Privacy](#privacy) · [Limits](#limits) · [Troubleshooting](#troubleshooting) ·
[Technical details and API](#technical-details-and-api)

## How a scan works

```mermaid
sequenceDiagram
    participant App
    participant Server as Huskety server
    participant AI as AI provider
    App->>App: Rotate, shrink, remove metadata
    App->>Server: Photo
    Server->>AI: Photo, instructions and model name
    AI-->>Server: Recognised tasks
    Server-->>App: Suggestions
    App->>App: Review and add
```

1. In the app, open "Scan a note": the card in the list overview or the button in the sidebar.
2. On Android, take a photo or choose an image; on the desktop, choose an image file.
3. The app prepares the photo and sends it to the Huskety server, which asks the AI provider.
4. The app shows the suggestions. Titles and dates can be changed, and single suggestions can be deselected.
5. Choose the target list and "Add tasks". Only now are tasks created. "Discard" saves nothing.

The AI can misread things, so check titles and dates before adding them. It only suggests a date if one is written on
the note. Huskety does not tell it today's date, so pay particular attention to the year for dates written without one.

## Requirements

- Your own [Huskety server](../README.md#installing-the-server), version 0.2.0 or later, and an account on it. Without
  signing in there is no scanning.
- A connection to the server. Scanning is the exception to "works offline".
- An AI provider with an OpenAI-compatible API and a model that **understands images**.

## Setup for all accounts

The admin sets up a provider that all accounts use. The other accounts then do not need a key of their own.

1. Create an API key with the provider. Costs and credit are handled directly by the provider.
2. Open `https://<your-domain>/admin/ki` and enter:

   | Field | Meaning | Example |
   |---|---|---|
   | Base URL | Address of the API without `/chat/completions` | `https://api.mistral.ai/v1` (default) |
   | Model | Required. Must be able to process images. | `mistral-small-latest` |
   | Key | API key. Leave empty if the provider does not require one. | |
   | Allow own AI access | Whether accounts may enter their own provider. On by default. | |

3. "Save", then "Test connection". The test uses the saved values.
4. Scan a note in the app. Only this shows whether the model is right: the connection test only fetches the provider's
   list of models. It checks neither the model name nor whether the model understands images.

The key is never shown again after saving. An empty field keeps it, a new entry replaces it, and "Delete key" removes
it.

## Own access per account

Every account can enter its own provider in the app under Settings → "AI", with the same fields. The page also shows
which access currently applies:

| Own access | Allowed by the admin | Applies |
|---|---|---|
| entered | yes | the account's own access |
| entered | no | the admin's access, if there is one |
| none | either | the admin's access, if there is one |

If no access applies, scanning is not possible. If a scan with the account's own access fails, Huskety does not fall
back to the admin's access.

The account's own key is also stored only on the server. The provider is always called by the server, never by the
app.

## Local model

With a model on your own hardware, photos never leave your network. You need software with an OpenAI-compatible API,
for example [Ollama](https://ollama.com), and a model that understands images.

Internal addresses are blocked for the server and have to be allowed. Example for Ollama on a machine in the home
network at `192.168.1.30`:

1. Configure Ollama so that it can be reached over the network (environment variable `OLLAMA_HOST`). It does not
   require authentication, so restrict the port to the Huskety server with a firewall and never expose it to the
   internet.
2. On the Huskety server, allow the address in `docker-compose.override.yml` and run `docker compose up -d`:

   ```yaml
   services:
     server:
       environment:
         HUSKETY_OUTBOUND_ALLOW: 192.168.1.30
   ```

3. Under `/admin/ki`, enter `http://192.168.1.30:11434/v1` as the base URL and the name of the model. Leave the key
   empty.

If the model runs on the same machine as Huskety, it is not reachable at `localhost` but at `172.30.0.1`. Everything
else is described under [Outbound connections](operations.md#outbound-connections).

The answer must arrive within 60 seconds. On weak hardware, a smaller model helps.

## Privacy

**What the provider receives:** the shrunken photo, the fixed instructions, the model name and the key. Huskety sends
no account name, no lists and no existing tasks. The provider does see everything written on the note, though. Whether
it stores requests or uses them for training is governed by its terms. If you want to rule that out, use a
[local model](#local-model).

**What happens to the photo:**

- The app re-encodes it, which drops location, device and other metadata.
- A photo taken with Huskety is kept only briefly in the app's cache and deleted after the scan, even if an error
  occurs. If that fails, the next photo clears it. Images from the gallery or from files stay unchanged.
- The server keeps it only in memory and never writes it to disk.

**What the server keeps:** neither the photo nor the recognised text, not in the database and not in the log. The log
only contains the status, duration and kind of an error. Suggestions that were added become normal tasks and sync like
all others.

**Keys** are stored encrypted in the database and are never handed out, not even to the admin. Only someone who also
has the files under `/data/keys` can decrypt them. That is why these files belong in the
[backup](operations.md#backup), and the backup belongs in a protected place.

## Limits

| Limit | Value |
|---|---|
| Scans per account | 20 in 60 minutes, also with own access. Failed requests to the provider count too. |
| Image file in the app | at most 40 MB, shrunk to 2048 pixels on the long side |
| Image sent to the server | JPEG or PNG, at most 5 MB |
| Suggestions per scan | 50 |
| Length of a title | 200 characters, longer ones are cut |
| Provider answer | within 60 seconds at most |

These values are built in. Restarting the server resets the scan count. The scan limit does not replace a spending
limit: if you want to cap costs, set that up with the provider.

## Troubleshooting

| Message in the app | Cause and fix |
|---|---|
| Scanning needs an account on a Huskety server | Sign in under "Account" in Settings. |
| No AI access is set up for your account | Neither the admin nor the account has entered a provider. If there is one, its key can no longer be decrypted, for example after a restore without `/data/keys`. Enter the key again. |
| The AI provider rejected the key | The provider answers `401` or `403`. Check the key and its permissions with the provider. |
| The AI provider could not be reached or did not answer as expected | Check the base URL, model name and credit. If the connection test works but the scan does not, usually the model name is wrong or the model does not understand images. A local model may also be too slow. |
| The Huskety server may not reach the AI provider because it is on an internal network | Allow the address with `HUSKETY_OUTBOUND_ALLOW`, see [`outbound-blocked`](operations.md#outbound-blocked). |
| You have already scanned many notes in the last hour | The limit of 20 scans has been reached. The app shows how long to wait. |
| No tasks were found in the image | Photograph the note straight, in focus and in good light, or choose a stronger model. |

The log shows the status the provider answered with (log messages are in German and start with `KI:`):

```sh
docker compose logs server | grep 'KI:'
```

`404` or `400` points to the model name or base URL, `429` to a limit at the provider.

## Technical details and API

The server needs two endpoints from the provider under the base URL:

| Call | Purpose |
|---|---|
| `GET <base URL>/models` | Connection test |
| `POST <base URL>/chat/completions` | Scan, with instructions and image (`image_url` as a `data:` URL) in one message |

If a key is stored, it is sent as `Authorization: Bearer …`. The instructions for the model are in
[ScanPrompt.txt](../src/Huskety.Server.Application/Scan/ScanPrompt.txt). They ask for plain JSON. If a model answers
with text anyway, every line becomes a suggestion. Huskety does not use `response_format` because not every provider
supports it.

The Huskety server's API can also be used from scripts with a personal access token:

| Endpoint | Purpose |
|---|---|
| `POST /api/v1/scan` | Send a photo in the `image` field and get suggestions. Does not create tasks. |
| `GET`, `PUT`, `DELETE /api/v1/account/ai` | Read (without the key), set or remove the account's own access |
| `POST /api/v1/account/ai/test` | Test the connection of the access that applies |

All except `GET` need a token with write permission. Example:

```sh
curl -H 'Authorization: Bearer hky_…' -F image=@note.jpg https://huskety.example.org/api/v1/scan
```

```json
{ "items": [ { "title": "Milk", "dueDate": null }, { "title": "Call the dentist", "dueDate": "2027-01-15" } ] }
```

Errors are returned as problem details; the type starts with `https://huskety.app/problems/`:

| Status | Type | Meaning |
|---|---|---|
| `400` | `validation` | No image in the `image` field |
| `403` | `own-ai-disabled` | Own access is turned off (only `PUT /account/ai`) |
| `409` | `ai-not-configured` | No usable access applies to the account |
| `413` | `image-too-large` | Image larger than 5 MB |
| `415` | `unsupported-image` | Neither JPEG nor PNG |
| `422` | `outbound-blocked` | The provider's address is blocked |
| `429` | `scan-limit` | Scan limit reached, `Retry-After` gives the seconds |
| `502` | `ai-unauthorized` | The provider rejected the key |
| `502` | `ai-unreachable` | Provider unreachable, error or unexpected answer |

The server provides the full description at `/api/v1/openapi.json`; in the repository it is
[docs/openapi/v1.json](openapi/v1.json).
