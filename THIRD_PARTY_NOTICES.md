# Third-party notices

**English** · [Deutsch](THIRD_PARTY_NOTICES.de.md)

Every new dependency is listed here and in the German version together with its license (docs/festlegungen.md,
section "Veroeffentlichung").

## Server (since US-401)

| Package                                   | License            | Used for                                    |
|-------------------------------------------|--------------------|---------------------------------------------|
| Npgsql.EntityFrameworkCore.PostgreSQL     | PostgreSQL License | EF Core provider for PostgreSQL             |
| Microsoft.EntityFrameworkCore (+ Relational, Design) | MIT | Data access and migrations                  |
| Microsoft.Extensions.Http                 | MIT                | `IHttpClientFactory` for outbound calls     |
| Microsoft.Extensions.Identity.Core        | MIT                | `PasswordHasher` (PBKDF2) for passwords     |
| Microsoft.AspNetCore.OpenApi (+ Microsoft.OpenApi) | MIT     | OpenAPI description of the API from code    |
| Microsoft.AspNetCore.DataProtection       | MIT                | Encryption of ntfy tokens (US-503a)         |
| dotnet-ef (tool)                          | MIT                | Generating migrations, not in the image     |
| Testcontainers.PostgreSql (tests only)    | MIT                | PostgreSQL for integration tests            |
| SSH.NET (tests only, dependency of Testcontainers) | MIT       | Raised to a version without known vulnerabilities |
| Microsoft.AspNetCore.Mvc.Testing (tests only) | MIT            | Starting the server in tests                |
| FsCheck (tests only)                      | BSD-3-Clause       | Property tests of the merge                 |
| WireMock.Net.Minimal (tests only)         | Apache-2.0         | ntfy stand-in for the test message (US-503a) |
| JsonSchema.Net (+ Json.More.Net, JsonPointer.Net) (tests only) | MIT | Validating exports against `docs/export/v1.schema.json` (US-701a, local export US-701b) |

## App: all platforms

| Package                                   | License            | Used for                                    |
|-------------------------------------------|--------------------|---------------------------------------------|
| SkiaSharp (dependency of Avalonia.Skia, referenced directly) | MIT | Rotating, shrinking and re-encoding scan photos without metadata (US-603b) |
| SkiaSharp.NativeAssets.Linux, .macOS, .Win32 (tests only, in the app a dependency of Avalonia.Desktop) | MIT | Native Skia library for the tests of `ScanImagePreparer` |

## App: Android

| Package                                   | License            | Used for                                    |
|-------------------------------------------|--------------------|---------------------------------------------|
| Xamarin.AndroidX.Core (dependency of Avalonia.Android) | Apache-2.0 | `NotificationCompat` for reminder notifications (US-501c) and `FileProvider` for the scan's camera photo (US-603c), without Google Play Services |
| Xamarin.AndroidX.Work.Runtime             | Apache-2.0         | WorkManager: background sync every 15 minutes (US-504), without Google Play Services |
| Xamarin.AndroidX.Room.Runtime, Xamarin.AndroidX.Sqlite, Xamarin.AndroidX.Lifecycle.LiveData/.Service, Xamarin.KotlinX.AtomicFU (dependencies of Work.Runtime) | Apache-2.0 | WorkManager's internal storage and job handling |

## App: desktop

| Package                                   | License            | Used for                                    |
|-------------------------------------------|--------------------|---------------------------------------------|
| Tmds.DBus.Protocol (dependency of Avalonia.FreeDesktop, referenced directly) | MIT | Linux system notifications via `org.freedesktop.Notifications` (US-502a) |

## Tests (app and server)

| Package                                   | License            | Used for                                    |
|-------------------------------------------|--------------------|---------------------------------------------|
| NetArchTest.Rules (tests only)            | MIT                | Architecture tests of the layers            |
| Mono.Cecil (tests only, dependency of NetArchTest.Rules) | MIT | Reading assemblies for the architecture tests |
