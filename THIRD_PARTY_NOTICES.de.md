# Lizenzhinweise Dritter

[English](THIRD_PARTY_NOTICES.md) · **Deutsch**

Jede neue Abhaengigkeit wird hier und in der englischen Fassung mit ihrer Lizenz eingetragen (docs/festlegungen.md,
Abschnitt Veroeffentlichung).

## Server (ab US-401)

| Paket                                     | Lizenz             | Verwendung                                  |
|-------------------------------------------|--------------------|---------------------------------------------|
| Npgsql.EntityFrameworkCore.PostgreSQL     | PostgreSQL License | EF-Core-Anbindung an PostgreSQL             |
| Microsoft.EntityFrameworkCore (+ Relational, Design) | MIT | Datenzugriff und Migrationen                |
| Microsoft.Extensions.Http                 | MIT                | `IHttpClientFactory` fuer ausgehende Aufrufe |
| Microsoft.Extensions.Identity.Core        | MIT                | `PasswordHasher` (PBKDF2) fuer Passwoerter  |
| Microsoft.AspNetCore.OpenApi (+ Microsoft.OpenApi) | MIT     | OpenAPI-Beschreibung der API aus dem Code   |
| Microsoft.AspNetCore.DataProtection       | MIT                | Verschluesselung der ntfy-Tokens (US-503a)  |
| dotnet-ef (Werkzeug)                      | MIT                | Migrationen erzeugen, nicht im Image        |
| Testcontainers.PostgreSql (nur Tests)     | MIT                | PostgreSQL fuer Integrationstests           |
| SSH.NET (nur Tests, Abhaengigkeit von Testcontainers) | MIT    | auf eine Version ohne bekannte Luecke angehoben |
| Microsoft.AspNetCore.Mvc.Testing (nur Tests) | MIT             | Server in Tests starten                     |
| FsCheck (nur Tests)                       | BSD-3-Clause       | Eigenschaftstests der Zusammenfuehrung      |
| WireMock.Net.Minimal (nur Tests)          | Apache-2.0         | ntfy-Ersatz fuer die Testnachricht (US-503a) |
| JsonSchema.Net (+ Json.More.Net, JsonPointer.Net) (nur Tests) | MIT | Exporte gegen `docs/export/v1.schema.json` pruefen (US-701a, lokaler Export US-701b) |

## App: alle Plattformen

| Paket                                     | Lizenz             | Verwendung                                  |
|-------------------------------------------|--------------------|---------------------------------------------|
| SkiaSharp (Abhaengigkeit von Avalonia.Skia, direkt referenziert) | MIT | Fotos fuer den Scan drehen, verkleinern und ohne Metadaten neu kodieren (US-603b) |
| SkiaSharp.NativeAssets.Linux, .macOS, .Win32 (nur Tests, in der App Abhaengigkeit von Avalonia.Desktop) | MIT | Native Skia-Bibliothek fuer die Tests von `ScanImagePreparer` |

## App: Android

| Paket                                     | Lizenz             | Verwendung                                  |
|-------------------------------------------|--------------------|---------------------------------------------|
| Xamarin.AndroidX.Core (Abhaengigkeit von Avalonia.Android) | Apache-2.0 | `NotificationCompat` fuer Erinnerungsmeldungen (US-501c) und `FileProvider` fuer das Kamerafoto des Scans (US-603c), ohne Google Play Services |
| Xamarin.AndroidX.Work.Runtime             | Apache-2.0         | WorkManager: Abgleich im Hintergrund alle 15 Minuten (US-504), ohne Google Play Services |
| Xamarin.AndroidX.Room.Runtime, Xamarin.AndroidX.Sqlite, Xamarin.AndroidX.Lifecycle.LiveData/.Service, Xamarin.KotlinX.AtomicFU (Abhaengigkeiten von Work.Runtime) | Apache-2.0 | Interne Ablage und Ablauf der Auftraege von WorkManager |

## App: Desktop

| Paket                                     | Lizenz             | Verwendung                                  |
|-------------------------------------------|--------------------|---------------------------------------------|
| Tmds.DBus.Protocol (Abhaengigkeit von Avalonia.FreeDesktop, direkt referenziert) | MIT | Linux-Systemmeldungen ueber `org.freedesktop.Notifications` (US-502a) |

## Tests (App und Server)

| Paket                                     | Lizenz             | Verwendung                                  |
|-------------------------------------------|--------------------|---------------------------------------------|
| NetArchTest.Rules (nur Tests)             | MIT                | Architekturtests der Schichten              |
| Mono.Cecil (nur Tests, Abhaengigkeit von NetArchTest.Rules) | MIT | Assemblies fuer die Architekturtests lesen |
