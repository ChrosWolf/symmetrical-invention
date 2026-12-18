# PocketDeck Protocol Specification (v1.1)

PocketDeck communicates over LAN Wi-Fi between the **Windows Desktop Companion** (HTTP + WebSocket server, default port `5178`) and one or more **Mobile Clients**.

## 1. Pairing Payload (QR Code)

```json
{
  "v": 1,
  "name": "DESKTOP-PC",
  "host": "192.168.1.42",
  "port": 5178,
  "token": "48-hex-char-secret-token"
}
```

## 2. Authentication

- **WebSocket**: `ws://<host>:<port>/ws?token=<token>&client=android&device=<deviceName>`
- **HTTP API (from phone)**: Header `X-PocketDeck-Token: <token>` or query param `?token=<token>` (verified with constant-time comparison).
- **Local Configurator UI** (`127.0.0.1` / `::1`): Authorized automatically for loopback requests.

## 3. Data Model

- `DeckConfig` → `profiles: DeckProfile[]`
- `DeckProfile` → `id`, `name`, `columns`, `rows`, `pages: DeckPage[]`
- `DeckPage` → `id`, `name`, `isFolder`, `linkedObsScene?` (auto-switches phone to this page when OBS enters that scene), `buttons: DeckButton[]`
- `DeckButton` → `id`, `slot`, `label`, `sublabel`, `icon`, `iconUrl?`, `backgroundColor`, `accentColor`, `action: { type, params }`

### Supported Action Types (`action.type`)

| Type | Description | `params` keys |
|---|---|---|
| `hotkey` | Win32 `SendInput` keyboard shortcut | `keys` (e.g. `"Ctrl+Shift+M"`) |
| `macro` | Multi-step hotkey / text / delay sequence | `steps` (JSON array of `{kind, value, ms}`) |
| `launch` | Open app, file, folder, or URL | `target`, `args`, `workingDir` |
| `media` | Windows media transport keys | `command`: `play_pause`, `next`, `prev`, `stop`, `volume_mute`, `volume_up`, `volume_down` |
| `audio` | Multi-track Windows WASAPI mixer | `target`: `"master"`, `"mic"`, `"render:<Track>"`, `"capture:<Mic>"`, `"device:<Name>"`, or process name (scans **all** active render tracks, e.g. `"Discord"`, `"Spotify"`). `operation`: `mute_toggle`, `mute_on`, `mute_off`, `volume_up`, `volume_down`, `volume_set`, `step`, `value` |
| `obs` | OBS Studio WebSocket v5 controls | `command`: `switch_scene`, `switch_scene_index` (`index`), `toggle_source_index` (`index`), `set_preview_scene`, `toggle_studio_mode`, `trigger_transition`, `toggle_stream`, `toggle_record`, `toggle_record_pause`, `split_record_file`, `toggle_virtual_cam`, `toggle_replay`, `save_replay`, `toggle_mute`, `volume_up`, `volume_down`, `volume_set`, `toggle_source`, `toggle_filter`, `save_screenshot` |
| `script` | Run PowerShell / CMD / executable | `shell`: `powershell` \| `cmd` \| `exe`, `command`, `workingDir`, `hidden` |
| `webhook` | Fire HTTP request | `method`, `url`, `headers` (JSON string), `body` |
| `folder` | Navigate to a page/folder on phone | `pageId` |
| `back` | Return to previous page/folder | *(none)* |

## 4. WebSocket Messages

### Client → Server
- `{"type":"key_press","buttonId":"...","profileId":"...","pageId":"..."}`
- `{"type":"request_sync"}`
- `{"type":"ping","ts":1730000000000}`

### Server → Client
- **`deck_sync`**: Full `deck`, live `states` map (`{ active, muted, badge, progress, glowColor, label?, sublabel? }`), and `obsConnected`.
- **`states_update`**: Incremental live state push when OBS state or Windows audio levels change (diff-deduplicated).
- **`navigate_page`**: `{"type":"navigate_page","profileId":"...","pageId":"...","reason":"obs_scene:..."}` — automatically flips connected phones to a scene-linked page.
- **`action_result`**: `{"type":"action_result","buttonId":"...","success":true,"message":"..."}`
- **`pong`**: `{"type":"pong","ts":1730000000000}`
