# PocketDeck

Turn your Android phone into a low-latency, hardware-inspired **Stream Deck** for Windows—with native **Kotlin + Jetpack Compose** on Android and an all-in-one **C# / .NET 8** Windows system tray companion.

![Platform](https://img.shields.io/badge/Desktop-Windows%20(.NET%208)-0078D4?style=flat-square)
![Android](https://img.shields.io/badge/Mobile-Android%20(Kotlin%20%2B%20Compose)-3DDC84?style=flat-square&logo=android&logoColor=white)
![OBS](https://img.shields.io/badge/OBS%20Studio-WebSocket%20v5-302E31?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-blue?style=flat-square)

---

## Highlights

- **Native Android App (`android/`)**
  - Built in **Kotlin + Jetpack Compose** (`minSdk 26`), landscape-first full-screen immersive mode.
  - Matte dark hardware keycaps with press-depth animation, cached haptic clicks, keep-screen-on, and night dim mode.
  - Real-time live states: glowing `REC` / `LIVE` / `VCAM` / `PAUSED` borders, active scene highlights, volume `%` bars, red `MUTE` badges, and dynamic labels that react automatically to OBS scenes.
  - 1-step **QR code pairing** (offline ZXing scanner) + manual IP/Port/Token fallback + auto-reconnecting WebSocket with offline layout caching.
- **All-in-One Windows Companion (`desktop/`)**
  - Single `.NET 8` Windows tray executable with embedded Kestrel HTTP/WebSocket server, single-instance guard, and dark-hardware web configurator UI (`http://127.0.0.1:5178`).
  - **Hotkeys, Macros & Launcher**: Direct Win32 `SendInput` keyboard combos, Unicode text typing, multi-step macros with delays, interactive Hotkey Recorder, and app/folder/URL launching.
  - **Multi-Track WASAPI Audio Mixer**: Controls Master volume, hardware Microphone mute, individual virtual audio tracks (including **SteelSeries Sonar**, Voicemeeter, Wave Link, etc.), and per-app audio sessions across *all* active playback tracks (e.g., mute Discord even when routed to Sonar Chat).
  - **Pro OBS Studio Integration (WebSocket v5)**: 20 built-in actions—Go Live, Record, Pause/Resume Record, Split File, Virtual Camera, Replay Buffer + Save Clip, Studio Mode, Preview Scene, Cut Transition, Source Visibility, Source Filters, PNG Snapshots, OBS Input Mute & Volume, plus **Auto-Updating Dynamic Scene/Source Keys** and **Auto-Switch Deck Page on OBS Scene Change**.
  - **Scripts & Webhooks**: Run PowerShell, CMD, or executables (hidden or visible) and trigger HTTP webhooks.
  - **Export / Import Layouts**: Drag-and-drop key rearrangement, custom icon uploads, and JSON layout export/import.

---

## Architecture

```mermaid
flowchart LR
    Phone["Android App\n(Kotlin + Jetpack Compose)"] <-->|"LAN WebSocket (JSON + Token)"| Hub["Kestrel HTTP / WS Hub"]
    UI["Desktop Configurator UI\n(Browser @ localhost:5178)"] <-->|"REST + Live WS"| Hub
    subgraph Desktop["Windows Tray Companion (.NET 8)"]
        Hub --> Store["Config & Icon Store\n(%APPDATA%/PocketDeck)"]
        Hub --> Exec["Action Executor & Live State Engine"]
        Exec --> HK["Win32 SendInput\n(Hotkeys, Macros, Media)"]
        Exec --> Audio["Multi-Track WASAPI\n(Apps, Sonar/Tracks, Mic)"]
        Exec --> OBS["OBS WebSocket v5\n(Live Events & Scene Reactivity)"]
        Exec --> Proc["Launcher, Scripts & Webhooks"]
    end
```

---

## Quick Start

### 1. Run the Windows Companion
Build or download `PocketDeck.Desktop.exe` and launch it:

```powershell
dotnet build desktop\PocketDeck.Desktop.csproj -c Release
.\desktop\bin\Release\net8.0-windows\PocketDeck.Desktop.exe
```

PocketDeck starts in your Windows system tray and opens the Configurator at `http://127.0.0.1:5178`.

### 2. Allow LAN Wi-Fi Access (First Time Only)
Run once in PowerShell (prompts for Admin UAC) so your phone can reach port `5178` over Wi-Fi:

```powershell
Start-Process powershell -Verb RunAs -ArgumentList '-Command', 'New-NetFirewallRule -DisplayName "PocketDeck" -Direction Inbound -Protocol TCP -LocalPort 5178 -Action Allow -Profile Private,Public'
```

### 3. Build & Install the Android App
Requires JDK 17/21 and Android SDK (or open `android/` in Android Studio):

```powershell
cd android
.\gradlew.bat assembleDebug
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" install -r app\build\outputs\apk\debug\app-debug.apk
```

### 4. Pair Your Phone
1. Ensure your Windows PC and Android phone are on the same Wi-Fi network.
2. In the Desktop Configurator, click **Pair Phone (QR)**.
3. Open **PocketDeck** on your phone and tap **Scan Pairing QR Code**.

### 5. Connect OBS Studio (Optional)
1. In OBS Studio (v28+), open **Tools → WebSocket Server Settings** and enable the WebSocket server (default port `4455`).
2. Click the **OBS Offline** pill in the PocketDeck configurator, enter your OBS password (if enabled), and click **Save & Connect**.
3. Use **Auto Scene Slot #N**, **Auto Source Slot #N**, or **Auto-open on OBS Scene** on any page to make your deck react automatically as you switch scenes!

---

## Project Layout

```text
├── desktop/               # C# / .NET 8 Windows tray app, native action engine & web configurator
├── android/               # Native Kotlin + Jetpack Compose Android app
├── protocol/protocol.md   # Shared WebSocket & HTTP JSON protocol spec (v1.1)
├── .github/workflows/     # CI builds (Windows + Android) and tag-triggered Releases
├── CONTRIBUTING.md
└── LICENSE                # MIT
```

## License

MIT — see [LICENSE](LICENSE).
