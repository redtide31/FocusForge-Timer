# FocusForge Timer

FocusForge Timer is a lightweight native Windows desktop timer app built with WPF, MVVM, SQLite local storage, offline-first behavior, local notifications, and optional outbound HTTPS webhooks.

## Tech Stack

- .NET 10 Windows target (`net10.0-windows`)
- WPF for the native desktop UI
- CommunityToolkit.Mvvm for MVVM source generators
- Entity Framework Core with SQLite for local data
- Windows DPAPI (`ProtectedData`) for webhook secret encryption
- xUnit for unit tests

## Build and Run

Install the .NET 10 SDK, then run from this folder:

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project .\src\FocusForge.App\FocusForge.App.csproj
```

## Installer

Build a self-contained installer folder and zip:

```powershell
powershell -ExecutionPolicy Bypass -File .\packaging\Build-Installer.ps1
```

Output:

```text
FocusForgeTimer-Installer.zip
```

Extract the zip, then install per-user by double-clicking:

```text
Install-FocusForge.cmd
```

Default install location:

```text
%LOCALAPPDATA%\Programs\FocusForge Timer
```

The installer creates a Start Menu shortcut and registers FocusForge Timer in Windows Settings > Apps > Installed apps. For all-users installation, run an elevated PowerShell:

```powershell
.\Install-FocusForge.ps1 -AllUsers
```

Publish a framework-dependent build:

```powershell
dotnet publish .\src\FocusForge.App\FocusForge.App.csproj -c Release -r win-x64 --self-contained false
```

Publish a self-contained build:

```powershell
dotnet publish .\src\FocusForge.App\FocusForge.App.csproj -c Release -r win-x64 --self-contained true
```

## Architecture

The app keeps timer logic testable and separate from WPF:

- `Models`: presets, active sessions, planner blocks, settings, history, webhook events.
- `Services`: duration parsing, timer engine, study engine, workout engine, notifications, history.
- `Data`: EF Core SQLite context and repositories.
- `Security`: DPAPI storage and webhook URL validation.
- `Webhooks`: async HTTPS delivery with retry and HMAC signing.
- `ViewModels`: MVVM state and commands for each screen.
- `Views`: WPF screens for Dashboard, Timer, Study, Planner, Workout, and Settings.

## Data Storage

The SQLite database is created under:

```text
%LOCALAPPDATA%\FocusForge\focusforge.db
```

No admin rights, services, cloud services, accounts, or telemetry are required.

## Features

- Custom countdown timers with natural duration input like `20 min`, `1h 30m`, and `45 seconds`.
- Study/Pomodoro sessions with focus, short break, long break, round counters, auto-cycle support, and daily totals.
- Time-block planner with local schedule storage and overlap warnings.
- Tabata interval workouts with work/rest/set rest/warmup/cooldown phases.
- Tempo workout timer with eccentric, pause bottom, concentric, and pause top phases.
- Native Windows notifications and optional local system sounds.
- Light, dark, and system theme options.
- Optional always-on-top window behavior.
- Settings import/export without exporting secrets.

## Webhooks

Webhooks are disabled by default. When enabled, FocusForge sends minimal JSON over HTTPS only.

Sample payload:

```json
{
  "event": "study.focus_completed",
  "timestampUtc": "2026-05-03T13:30:00Z",
  "timerName": "GIAC study",
  "durationSeconds": 1200,
  "message": "Focus block complete. Take a 5-minute break."
}
```

Security controls:

- HTTPS only.
- Blocks localhost, loopback, link-local, and private IP destinations by default.
- Advanced private-IP override is explicit in Settings.
- Shared secrets are encrypted locally with Windows DPAPI.
- Secrets are not exported and are not logged.
- If a secret is configured, requests include `X-FocusForge-Signature` and `X-FocusForge-Timestamp`.
- Delivery is async with a 5-second timeout and up to 3 attempts.

## Threat Model

Primary assets:

- Local timer/planner data.
- Webhook endpoint URL.
- Webhook shared secret.

Main risks and mitigations:

- Secret disclosure: secrets use DPAPI and are never shown after save or included in export.
- SSRF-style webhook abuse: only HTTPS is accepted and private/reserved networks are blocked by default.
- UI blocking from network calls: webhook delivery is async and never runs on the UI thread.
- Timer drift: engines calculate remaining time from UTC elapsed time instead of tick counts.
- Unsafe extension points: no scripting, plugins, dynamic code loading, embedded browser, automatic downloads, or telemetry.
- Corrupt local data: repositories create missing settings/default presets; further migration handling can be added when schema versioning begins.

## Dependency Audit

Use:

```powershell
dotnet list package --vulnerable
dotnet list package --outdated
```

Review package updates before applying them. Keep dependencies small and pinned.

## Tests

Unit tests cover:

- Duration parsing.
- Study session state transitions.
- Tabata state transitions.
- Tempo timer state transitions.
- Webhook URL validation.
- HMAC signature generation.
- Settings persistence.

Run:

```powershell
dotnet test
```

## Known Limitations

- Planner reminders are stored and surfaced on the dashboard, but background reminder scheduling is intentionally minimal in this version.
- System tray mini-mode is represented by settings and window behavior, but a full tray icon menu is left for a follow-up pass.
- The UI is intentionally simple and avoids heavy animation or charting.
