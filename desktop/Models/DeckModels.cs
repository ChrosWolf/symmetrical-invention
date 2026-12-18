using System.Text.Json.Serialization;

namespace PocketDeck.Desktop.Models;

public sealed class AppSettings
{
    public int Port { get; set; } = 5178;
    public string AuthToken { get; set; } = string.Empty;
    public string DeviceName { get; set; } = Environment.MachineName;
    public ObsSettings Obs { get; set; } = new();
    public DeckConfig Deck { get; set; } = new();
}

public sealed class ObsSettings
{
    public bool Enabled { get; set; } = true;
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 4455;
    public string Password { get; set; } = string.Empty;
}

public sealed class DeckConfig
{
    public int Version { get; set; } = 1;
    public string DeviceName { get; set; } = Environment.MachineName;
    public string ActiveProfileId { get; set; } = "default";
    public List<DeckProfile> Profiles { get; set; } = new();
}

public sealed class DeckProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Main Deck";
    public int Columns { get; set; } = 5;
    public int Rows { get; set; } = 3;
    public List<DeckPage> Pages { get; set; } = new();
}

public sealed class DeckPage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Home";
    public bool IsFolder { get; set; }
    public string? LinkedObsScene { get; set; }
    public List<DeckButton> Buttons { get; set; } = new();
}

public sealed class DeckButton
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public int Slot { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Sublabel { get; set; } = string.Empty;
    public string Icon { get; set; } = "bolt";
    public string? IconUrl { get; set; }
    public string BackgroundColor { get; set; } = "#1C2028";
    public string AccentColor { get; set; } = "#3B82F6";
    public ActionConfig Action { get; set; } = new();
}

public sealed class ActionConfig
{
    public string Type { get; set; } = "none";
    public Dictionary<string, string> Params { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string GetParam(string key, string fallback = "")
        => Params.TryGetValue(key, out var val) && val is not null ? val : fallback;
}

public sealed class ButtonLiveState
{
    public bool Active { get; set; }
    public bool Muted { get; set; }
    public string? Badge { get; set; }
    public float? Progress { get; set; }
    public string? GlowColor { get; set; }
    public string? Label { get; set; }
    public string? Sublabel { get; set; }
}

public sealed class ActionExecutionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ActionExecutionResult Ok(string message = "OK") => new() { Success = true, Message = message };
    public static ActionExecutionResult Fail(string message) => new() { Success = false, Message = message };
}

public sealed class ConnectedClientInfo
{
    public string Id { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string ClientType { get; set; } = string.Empty;
    public string RemoteIp { get; set; } = string.Empty;
    public DateTimeOffset ConnectedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class AudioSessionDto
{
    public string ProcessName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public int TrackCount { get; set; } = 1;
    public int Volume { get; set; }
    public bool Muted { get; set; }
    public string State { get; set; } = string.Empty;
}

public sealed class AudioDeviceDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Flow { get; set; } = "render"; // render | capture
    public int Volume { get; set; }
    public bool Muted { get; set; }
}

public sealed class ObsStatusDto
{
    public bool Enabled { get; set; }
    public bool Connected { get; set; }
    public string? LastError { get; set; }
    public string? CurrentScene { get; set; }
    public string? CurrentPreviewScene { get; set; }
    public bool IsStreaming { get; set; }
    public bool IsRecording { get; set; }
    public bool IsRecordingPaused { get; set; }
    public bool IsReplayBufferActive { get; set; }
    public bool IsVirtualCamActive { get; set; }
    public bool IsStudioModeEnabled { get; set; }
    public List<string> Scenes { get; set; } = new();
    public List<string> Inputs { get; set; } = new();
    public Dictionary<string, bool> InputMuted { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> InputVolumePct { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> SceneSources { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, bool> SourceEnabled { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class PairingInfoDto
{
    public int V { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public List<string> CandidateHosts { get; set; } = new();
    public int Port { get; set; }
    public string Token { get; set; } = string.Empty;
    public string QrPayload { get; set; } = string.Empty;
    public List<ConnectedClientInfo> ConnectedClients { get; set; } = new();
}

public sealed class MacroStep
{
    public string Kind { get; set; } = "hotkey"; // hotkey | text | delay
    public string Value { get; set; } = string.Empty;
    public int Ms { get; set; } = 100;
}

public sealed class ClientWsMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("buttonId")]
    public string? ButtonId { get; set; }

    [JsonPropertyName("profileId")]
    public string? ProfileId { get; set; }

    [JsonPropertyName("pageId")]
    public string? PageId { get; set; }

    [JsonPropertyName("ts")]
    public long? Ts { get; set; }
}
