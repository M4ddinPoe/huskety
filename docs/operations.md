# Operating the Huskety server

**English** · [Deutsch](operations.de.md)

This guide is for admins who run a Huskety server with Docker Compose. The first installation is described in the
[README](../README.md#installing-the-server). This guide covers everything after that: settings, updates, backup and
restore, ntfy, AI providers, monitoring and troubleshooting.

All commands run in the folder with `docker-compose.yml` and `.env`.

**Contents:** [Environment variables](#environment-variables) · [Updating](#updating) · [Backup](#backup) ·
[Restore](#restore) · [ntfy](#ntfy) · [AI providers](#ai-providers) · [Outbound connections](#outbound-connections) ·
[Monitoring](#monitoring) · [Troubleshooting](#troubleshooting)

## Environment variables

The server checks all variables at startup. If one is invalid, it names it in the log (`docker compose logs server`)
and exits.

### In `.env`

`docker-compose.yml` reads these values from the `.env` file and passes them to the containers. A template with
comments is [.env.example](../.env.example).

| Variable | Required | Default | Meaning |
|---|---|---|---|
| `POSTGRES_PASSWORD` | yes | – | Database password, for example from `openssl rand -hex 24`. No semicolons. Compose aborts without it. Do not change it after the first installation; the database keeps its old password. |
| `HUSKETY_PUBLIC_URL` | no | empty | Public address behind the reverse proxy, such as `https://huskety.example.org`. Only used for links and output, no host check. Must be an http(s) address. |
| `HUSKETY_DEFAULT_TIMEZONE` | no | `UTC` | IANA name such as `Europe/Berlin`. Applies to accounts without their own time zone, for example for ntfy reminders and the "due today" filter. An unknown name stops the server. |
| `HUSKETY_TRUSTED_PROXIES` | no | `172.30.0.1` | IPs and CIDR networks, comma-separated. `X-Forwarded-*` headers are only accepted from these addresses. The default is the gateway of the Compose network, i.e. a proxy on the same machine. Empty: forwarded headers are ignored. |
| `HUSKETY_NTFY_DEFAULT_URL` | no | empty | ntfy server for accounts without their own address, such as `https://ntfy.sh`. Without credentials, query and fragment. Empty: every account enters its own address. |
| `HUSKETY_VERSION` | no | `latest` | Version of the image `ghcr.io/m4ddinpoe/huskety-server`, such as `1.2.3`. Only used by Compose; the server itself does not read it. |

### Only via `docker-compose.override.yml`

These values are not in `docker-compose.yml`, so an entry in `.env` alone has no effect.

| Variable | Required | Default | Meaning |
|---|---|---|---|
| `HUSKETY_DB` | yes | set by Compose | Npgsql connection string. `docker-compose.yml` builds it from `POSTGRES_PASSWORD`; only change it for a database of your own. If it is missing, the server exits. |
| `HUSKETY_OUTBOUND_ALLOW` | no | empty | IPs and CIDR networks, comma-separated, that outbound calls may reach despite the block (see [Outbound connections](#outbound-connections)). Empty: nothing is allowed. |

Docker Compose automatically reads a `docker-compose.override.yml` file in the same folder. Example for an ntfy server
in the home network at `192.168.1.20`:

```yaml
services:
  server:
    environment:
      HUSKETY_OUTBOUND_ALLOW: 192.168.1.20
```

Then run `docker compose up -d` so the server starts with the new value. The file belongs in the [backup](#backup).

## Updating

[Back up](#backup) first. Then:

```sh
docker compose pull
docker compose up -d
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

The server applies database changes itself at startup. If `HUSKETY_VERSION` is set, enter the new version there first.
`/admin/status` shows which version is running.

When a version adds new settings, [.env.example](../.env.example) and [docker-compose.yml](../docker-compose.yml)
change. Download your `docker-compose.yml` again in that case. Your own changes to it (such as a different port) are
lost and have to be made again; environment variables in `docker-compose.override.yml` are kept.

```sh
curl -fsSLO https://raw.githubusercontent.com/M4ddinPoe/huskety/main/docker-compose.yml
```

Going back to an older version only works with the backup made before the update, because newer versions may change
the database.

## Backup

A backup has three parts. If one is missing, the backup is incomplete:

| Part | Why |
|---|---|
| Database | Accounts, tasks, lists, settings. |
| Keys under `/data/keys` (volume `keys`) | Stored ntfy tokens and AI keys are encrypted with them. Without them, those are useless and have to be entered again. |
| `.env` (and `docker-compose.override.yml`, if present) | Database password and all settings. |

The backup contains password hashes, tasks and keys. Keep it in a place that only the admin can access.

The server may keep running; `pg_dump` reads a consistent state.

```sh
backup="huskety-backup-$(date +%F)"
mkdir -m 700 "$backup"
docker compose exec -T db pg_dump -U huskety -d huskety > "$backup/huskety.sql"
docker compose cp server:/data/keys/. "$backup/keys"
cp .env "$backup/"
[ -f docker-compose.override.yml ] && cp docker-compose.override.yml "$backup/"
ls -l "$backup" "$backup/keys"
```

`$backup/keys` must contain at least one `key-….xml` file as soon as an ntfy token or AI key has been stored. Before
that, the folder is empty, which is fine.

In addition, every account can export its data in the app (format in [docs/export](export/README.md)). This does not
replace the server backup: accounts, passwords and settings are not included.

## Restore

This is how a backup goes into a fresh installation, for example on a new machine. The database must be empty, so the
server is only started once the database and keys have been restored.

Requirements: Docker with Compose, and the backup folder at `$backup` (adjust the path).

```sh
backup=/path/to/huskety-backup-2026-12-24
mkdir huskety && cd huskety
curl -fsSLO https://raw.githubusercontent.com/M4ddinPoe/huskety/main/docker-compose.yml
cp "$backup/.env" .env && chmod 600 .env
[ -f "$backup/docker-compose.override.yml" ] && cp "$backup/docker-compose.override.yml" .
```

For an exact restore, set the same `HUSKETY_VERSION` in `.env` as when the backup was made. A newer version works too;
it updates the database at startup.

Restore the database (only the database container is running):

```sh
docker compose pull
docker compose up -d --wait db
docker compose exec -T db psql -U huskety -d huskety -v ON_ERROR_STOP=1 < "$backup/huskety.sql"
```

Restore the keys. The command copies them into the volume and hands them to the user the server runs as:

```sh
docker compose run --rm --no-deps --user root -v "$(realpath "$backup/keys"):/backup:ro" \
    --entrypoint sh server -c 'cp -a /backup/. /data/keys/ && chown -R "$APP_UID" /data/keys'
```

Start the server and check it:

```sh
docker compose up -d
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

`200` means the server and database are running. Then sign in to the administration page; `/admin/status` shows the
number of accounts. Whether the keys match is shown by "Test connection" under `/admin/ki` (if an AI key is stored
there) or by the ntfy test message in the app. The apps reconnect without signing in again, as long as the address
stays the same.

If `psql` stopped with an error, the database was not empty or the backup is incomplete. Then start over:
`docker compose down -v` deletes the volumes of **this** installation, including the database and keys. Only run it if
nothing important is stored here yet.

## ntfy

With [ntfy](https://ntfy.sh), the server also sends reminders to devices where the app is not running.

- Every account enters a server, a topic and optionally a token in the app under Settings → "Notifications"
  (`/api/v1/account/ntfy`). A test message can be sent from there as well.
- If `HUSKETY_NTFY_DEFAULT_URL` is set, accounts only need a topic.
- Tokens are stored encrypted in the database, the keys are under `/data/keys`.
- The server delivers every reminder exactly once, even after a restart. Reminders that are more than one hour old at
  startup are no longer sent.
- The account's time zone applies; without one, `HUSKETY_DEFAULT_TIMEZONE` is used.
- An ntfy server in your own network is blocked until it is allowed (see
  [Outbound connections](#outbound-connections)).
- `/admin/status` shows how many accounts have an ntfy error.

## AI providers

For "Scan a note", the server calls an OpenAI-compatible provider. Setup, local models, privacy and troubleshooting are
explained in [docs/ai.md](ai.md). Important for operations:

- Under `/admin/ki`, the admin enters the base URL, model and key for all accounts and decides whether accounts may add
  their own provider. An account's own access takes precedence over the admin's.
- "Test connection" checks the address and key, not the model. Only a scan in the app shows that.
- AI keys are stored encrypted in the database, the files needed to decrypt them are under `/data/keys`. Both belong
  in the [backup](#backup).
- At most 20 scans per account and hour. Photos and recognised text are neither stored nor logged.
- A provider in your own network is blocked until it is allowed (see [Outbound connections](#outbound-connections)).

## Outbound connections

The server only calls the configured addresses for ntfy and AI providers. So that nobody can reach internal services
through these settings, the following targets are blocked, even if a name only resolves to them after DNS lookup:

- Loopback (`127.0.0.0/8`, `::1`) and "this network" (`0.0.0.0/8`)
- Private networks (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `fc00::/7`) and carrier-grade NAT
  (`100.64.0.0/10`)
- Link-local including cloud metadata services (`169.254.0.0/16`, such as `169.254.169.254`, and `fe80::/10`)
- Reserved networks, multicast and broadcast

If a name resolves to even one blocked address, the server rejects the call. It does not follow redirects and does not
use a proxy from the environment. Every call has 60 seconds.

`HUSKETY_OUTBOUND_ALLOW` allows individual internal targets, preferably as a single address rather than a whole network
(see [Only via `docker-compose.override.yml`](#only-via-docker-composeoverrideyml)). A service on the same machine can
be reached from the container via the gateway `172.30.0.1`; in that case allow `172.30.0.1` and enter the address
`http://172.30.0.1:<port>`.

## Monitoring

### `/health`

```sh
curl -w '%{http_code}\n' http://127.0.0.1:8080/health
```

No sign-in needed. Answers `200` with `ok` when the server and database are running, otherwise `503` with
`unavailable`. No version and no figures. Docker uses the same check, so `docker compose ps` shows `healthy` or
`unhealthy`. External monitoring can query `/health` through the reverse proxy.

### `/admin/status`

Only for signed-in admins. Shows the server version, the number of accounts, the database size, the last daily cleanup
(trash, old changes, note versions) and the number of accounts with an ntfy error. No content of the accounts. The
cleanup is only known since the last start; right after a start, the page says that it has not run yet.

### Logs

```sh
docker compose logs --tail 200 server
```

The logs contain no tasks, notes, photos, recognised text, passwords, keys or tokens.

## Troubleshooting

### The setup code is rejected

The code is valid for 30 minutes after the server starts. After that, the log says "Der Einrichtungscode ist
abgelaufen" (the setup code has expired), and `POST /api/v1/setup` answers `403` (`setup-code-invalid`) just like for
a wrong code. A restart creates a new one:

```sh
docker compose restart server
docker compose exec server cat /tmp/huskety-setup-code
```

After five wrong codes, the source address is blocked for 15 minutes (`429`, `setup-code-locked`). If the reverse proxy
is not listed in `HUSKETY_TRUSTED_PROXIES`, all requests carry its address and the block affects everyone. A restart
helps here too. If the server answers `409` (`setup-completed`), an admin already exists; further accounts are created
under `/admin`.

### Changes arrive late on other devices

Usually the reverse proxy buffers `/api/v1/events`. The server sends server-sent events there and a keep-alive every 25
seconds. The proxy must not buffer this path and must keep it open for longer than 25 seconds, see
[deploy/nginx/huskety.conf](../deploy/nginx/huskety.conf) (`proxy_buffering off`, `proxy_read_timeout 1h`).

Check with an access token (create one in the app under Settings → "Access tokens"):

```sh
curl -N -H 'Authorization: Bearer hky_…' https://huskety.example.org/api/v1/events
```

`: ping` must appear every 25 seconds. If nothing arrives, or everything at once, the proxy is buffering. After 30
minutes the server ends the stream itself, and the app reconnects.

### `outbound-blocked`

The app reports that the address of ntfy or the AI provider is blocked; the administration page shows "The address is
internal and blocked" when testing. The API answers `422` with the problem type
`https://huskety.app/problems/outbound-blocked`.

1. Check which addresses the name resolves to, preferably from the server machine (`getent ahosts ntfy.example.org`).
2. If one of them is in one of the [blocked networks](#outbound-connections) and that is intended, add the address to
   `HUSKETY_OUTBOUND_ALLOW` and run `docker compose up -d`.
3. If a public name unexpectedly resolves to an internal address (for example because of a DNS entry in the home
   network), check the DNS entry rather than allowing the network.

### The server does not start

`docker compose logs server` names the invalid variable. If `/health` reports `503`, the database cannot be reached:
`docker compose ps` and `docker compose logs db` show whether it is running. If `POSTGRES_PASSWORD` was changed after
the first installation, it no longer matches the database; enter the old value again.
