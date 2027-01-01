<p align="center"><img src="docs/design/icon/huskety.svg" alt="Huskety icon: a husky" width="96"></p>

# Huskety

**English** · [Deutsch](README.de.md)

Huskety is a task manager in the style of Wunderlist: lists, tasks, reminders, and your data stays with you. The app
runs on Android, Windows, macOS and Linux and works fully offline. If you use several devices, they sync through a
server you run yourself. If you like, an AI reads handwritten notes and turns them into tasks. Huskety is open source
(AGPL-3.0).

![The "Today" view on the desktop, grouped by list](docs/screenshots/desktop-heute.png)

**Contents:** [Features](#features) · [Screenshots](#screenshots) · [Installing the apps](#installing-the-apps) ·
[Installing the server](#installing-the-server) · [AI integration](#ai-integration) ·
[Documentation](#documentation) · [Development](#development) · [License](#license)

## Features

**Lists and tasks**

- Lists with their own colour and icon, optionally grouped in folders
- An inbox for everything that has no list yet
- A "Today" view with due and overdue tasks from all lists
- Due dates with or without a time, dates are recognised while you type
- Notes with Markdown
- Sort by your own order or by date, completed tasks collapsed
- A trash that keeps deleted items for 30 days

**Reminders**

- Android: notifications even when the app is closed and offline, tasks can be completed right from the notification
- Desktop: notifications while the app is open, as system notifications on Linux and inside the window on Windows and
  macOS. Missed reminders are shown the next time the app starts.
- With a server, optionally also via [ntfy](https://ntfy.sh), even when the app is closed

**Sync through your own server (optional)**

- Changes appear on connected devices right away; without a connection they are sent later
- If changes conflict, the newest one wins per field. For notes, the other version is kept.
- Several accounts with an administration page, each account sees only its own data
- Documented REST API with personal access tokens, including read-only ones

**Scanning notes with AI (optional, needs a server)**

- Take a photo of a handwritten or printed list, Huskety suggests tasks from it
- Review, correct and add the suggestions to a list; nothing is saved before that
- Choose any AI provider, including a local model (see [AI integration](#ai-integration))

**Export and import**

- Back up folders, lists and tasks as a JSON file and load them again, with or without an account

**Usage**

- English, German, Spanish, French, Italian, Danish and Norwegian (Bokmål)
- Light and dark theme
- One interface for phone and desktop, with keyboard shortcuts on the desktop

## Screenshots

| List with details | Dark theme |
|---|---|
| ![The list "Ski holiday" with the details of a task](docs/screenshots/desktop-liste.png) | ![The same list in the dark theme](docs/screenshots/desktop-dunkel.png) |

| Lists | Today | Tasks |
|---|---|---|
| ![List overview on the phone](docs/screenshots/handy-listen.png) | !["Today" on the phone](docs/screenshots/handy-heute.png) | ![Shopping list on the phone](docs/screenshots/handy-liste.png) |

## Installing the apps

All packages are attached to the [latest release](https://github.com/M4ddinPoe/huskety/releases/latest). .NET does
not need to be installed. A server is not required: without signing in, all tasks stay on the device.

| System | File |
|---|---|
| Android 7.0 or later | `Huskety-<version>-android.apk` |
| Windows (x64) | `Huskety-<version>-win-x64.zip` |
| macOS with Apple chip | `Huskety-<version>-macos-arm64.zip` |
| macOS with Intel chip | `Huskety-<version>-macos-x64.zip` |
| Linux (x64) | `Huskety-<version>-linux-x64.tar.gz` |
| Linux (arm64) | `Huskety-<version>-linux-arm64.tar.gz` |

The Windows and macOS packages are not signed with a certificate from Microsoft or Apple, so both systems show a
warning on first start. To check that a file is unchanged, compare it with `SHA256SUMS` from the release.

### Android

1. Download the APK on the phone and open it.
2. Allow the browser or file manager to install apps when Android asks.
3. Allow notifications when the app asks the first time you set a reminder. If it shows a hint about delayed
   reminders, allow exact alarms for Huskety in the Android settings.

### Windows

1. Extract the ZIP into a folder of its own, for example `C:\Program Files\Huskety`.
2. Start `Huskety.App.Desktop.exe`.
3. At the warning, choose "More info" and then "Run anyway".

### macOS

1. Open the ZIP and drag `Huskety.app` into the "Applications" folder.
2. Start Huskety and close the warning.
3. In System Settings under "Privacy & Security", click "Open Anyway".

### Linux

```sh
tar -xzf Huskety-<version>-linux-x64.tar.gz
cd Huskety-<version>-linux-x64
./Huskety.App.Desktop
```

Very minimal systems may lack the ICU and Fontconfig packages, on Debian and Ubuntu for example `libicu-dev` and
`libfontconfig1`.

### Updating

Android: install the new APK over the old app. Desktop: quit the app and replace the program folder or `Huskety.app`
with the new version. Tasks and settings are stored separately and are kept.

## Installing the server

The server runs with Docker Compose and brings its own PostgreSQL. The image is available for amd64 and arm64, so it
also runs on a Raspberry Pi with a 64-bit system. You need Docker with Compose and, for access from other devices, a
reverse proxy with HTTPS.

### 1. Get the files

```sh
mkdir huskety && cd huskety
curl -fsSLO https://raw.githubusercontent.com/M4ddinPoe/huskety/main/docker-compose.yml
curl -fsSL https://raw.githubusercontent.com/M4ddinPoe/huskety/main/.env.example -o .env
chmod 600 .env
```

### 2. Adjust the settings

In `.env`, only `POSTGRES_PASSWORD` is required, for example from `openssl rand -hex 24`. Also set
`HUSKETY_PUBLIC_URL` to your own address and `HUSKETY_DEFAULT_TIMEZONE` to your time zone. All variables are explained
in the [operations guide](docs/operations.md#environment-variables).

### 3. Start

```sh
docker compose pull
docker compose up -d
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

The last command reports `200` as soon as the server is ready. On the first start this takes a few seconds. If the
database cannot be reached, it reports `503`. More on monitoring is in the
[operations guide](docs/operations.md#monitoring).

The server is only reachable on the machine itself on port 8080. If the port is taken, change the middle number of
`127.0.0.1:8080:8080` in `docker-compose.yml` and adjust it everywhere below.

### 4. Create the admin account

The setup code is valid for 30 minutes after the start. After that, `docker compose restart server` creates a new one
(see [Troubleshooting](docs/operations.md#the-setup-code-is-rejected)).

```sh
docker compose exec server cat /tmp/huskety-setup-code
```

Write the code together with a user name and password (at least 10 characters) into a file `setup.json`:

```json
{ "code": "CODE", "userName": "admin", "password": "A-LONG-PASSWORD" }
```

Then send it on the server and delete the file. If it worked, the server reports `204`.

```sh
curl -w '%{http_code}\n' -H 'Content-Type: application/json' -d @setup.json http://127.0.0.1:8080/api/v1/setup
rm setup.json
```

### 5. Set up HTTPS

The reverse proxy takes care of the certificate and HTTPS. A template for nginx is in
[deploy/nginx/huskety.conf](deploy/nginx/huskety.conf); adjust the domain and certificate paths there. With a different
proxy, `/api/v1/events` must not be buffered, otherwise changes arrive late.

### 6. Create accounts and connect the apps

1. Open `https://<your-domain>/admin` and sign in with the admin account.
2. Create an account for every other person. The one-time password is shown only once.
3. In the app, enter the server address, user name and password in Settings under "Account". With a one-time
   password, the app asks for a new one right away.

If the device already has tasks, the app asks whether to move them into the account.

If you want to scan notes, set up the [AI integration](#ai-integration) next.

### Operations

Updating, backup and restore, ntfy, AI providers, blocked outbound connections and troubleshooting are described in
the [operations guide](docs/operations.md). [Back up](docs/operations.md#backup) before every update: the database, the
keys under `/data/keys` and `.env`.

## AI integration

Huskety uses AI only for "Scan a note". Without AI, only this feature is missing. Huskety does not ship a model of its
own: the server sends the photo to a provider with an OpenAI-compatible API that you configure yourself, and the app
shows the recognised tasks for review.

**Setup:** As admin, open `https://<your-domain>/admin/ki` and save three values:

| Field | Example |
|---|---|
| Base URL | `https://api.mistral.ai/v1` (default) |
| Model | `mistral-small-latest`, it must understand images |
| Key | The provider's API key |

This applies to all accounts. Unless the admin turns it off, every account can enter its own provider instead in the
app under Settings → "AI".

**Usage:** In the app, open "Scan a note". On Android, take a photo or choose an image; on the desktop, choose an
image file. Then review the suggestions and add them. This needs an account and a connection to the server.

**Privacy:** The provider sees the whole note, but neither account names nor existing tasks. The app removes location
and other metadata first. Huskety does not store the photo on the server, and keys are stored there encrypted. With a
local model, for example via Ollama, photos stay in your own network.

The flow, local models, limits, troubleshooting and the API are explained in [docs/ai.md](docs/ai.md).

## Documentation

Documents for users and admins are available in English and German. Documents for development are in German only.

| Document | Contents |
|---|---|
| [docs/ai.md](docs/ai.md) | AI integration: setup, usage, privacy, troubleshooting |
| [docs/operations.md](docs/operations.md) | Running the server: settings, updates, backup, ntfy, monitoring |
| [docs/export/README.md](docs/export/README.md) | Format of the export file |
| [docs/openapi/v1.json](docs/openapi/v1.json) | Description of the REST API (OpenAPI) |
| [docs/festlegungen.md](docs/festlegungen.md) | Technical decisions for development (German) |
| [docs/design/README.md](docs/design/README.md) | Design guidelines for the interface (German) |
| [poc/README.md](poc/README.md) | Prototype used to try out handwriting recognition |
| [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) | Licenses of the packages used |

## Development

Huskety is written in C#: Avalonia for all apps from one shared codebase, SQLite on the devices, ASP.NET Core with
PostgreSQL on the server.

You need the .NET SDK 10 (see `global.json`). For the Android app, additionally run
`dotnet workload install android`.

```sh
./build.sh          # restore, code style, XAML style, build, all tests
./build.sh run      # start the desktop app
./build.sh android  # build the Android APK
```

Further rules and the project structure are in [CLAUDE.md](CLAUDE.md).

## Creating a release

Once, create a signing key for Android, keep it safe and store it as secrets. `keytool` and `gh secret set` prompt for
the password:

```sh
keytool -genkeypair -keystore ~/huskety-release.p12 -storetype PKCS12 -alias huskety \
    -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=Huskety"
base64 < ~/huskety-release.p12 | gh secret set ANDROID_KEYSTORE_BASE64
gh secret set ANDROID_KEYSTORE_PASSWORD
```

After that, a tag on `main` is all it takes. Pre-releases are named `v1.2.3-rc.1`.

```sh
git tag v1.2.3
git push origin v1.2.3
```

A dry run without publishing starts with `gh workflow run release.yml`.

## License

Copyright (C) Martin Nommensen

Huskety is licensed under the GNU Affero General Public License version 3 (AGPL-3.0), see [LICENSE](LICENSE).
