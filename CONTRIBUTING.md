# Contributing to PocketDeck

Thanks for your interest in contributing to **PocketDeck**!

## Repository Structure

- `desktop/` — All-in-one C# / `.NET 8` Windows tray companion (Win32 `SendInput`, multi-track WASAPI Core Audio, native OBS WebSocket v5 client, Kestrel HTTP/WebSocket server, and dark-hardware web configurator in `wwwroot/`).
- `android/` — Native Kotlin + Jetpack Compose Android client (`minSdk 26`, `compileSdk 35`).
- `protocol/protocol.md` — Shared JSON protocol specification between the desktop server and Android client.

## Local Development

### Prerequisites
- **Windows Companion**: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows 10/11.
- **Android Client**: JDK 17 or 21 + Android SDK (API 35) or Android Studio.

### Running the Desktop Companion
```powershell
dotnet run --project desktop\PocketDeck.Desktop.csproj
# Headless mode (no tray icon, useful for automated testing):
dotnet run --project desktop\PocketDeck.Desktop.csproj -- --headless
```

Set `POCKETDECK_DATA_DIR` to point config/icons at an isolated directory during testing.

### Building the Android App
```powershell
cd android
.\gradlew.bat assembleDebug
# Release build (R8 minified & shrunk):
.\gradlew.bat assembleRelease
```

## Adding a New Action Type
1. Document the `action.type` and `params` keys in `protocol/protocol.md`.
2. Implement execution (and optional live `ButtonLiveState`) in `desktop/Services/ActionExecutor.cs`.
3. Add the action form fields in `desktop/wwwroot/app.js` (`renderActionParams`).
4. Verify with `dotnet build desktop/PocketDeck.Desktop.csproj -c Release` and `node --check desktop/wwwroot/app.js`.

## Pull Requests
- Keep PRs focused and verify both Windows and Android builds pass CI.
- Never commit `android/local.properties`, keystores, or `desktop/bin/` artifacts.
