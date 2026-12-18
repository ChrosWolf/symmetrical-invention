using System.Security.Cryptography;
using System.Text.Json;
using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

public sealed class ConfigStore
{
    private readonly string _dataDir;
    private readonly string _configPath;
    private readonly string _iconsDir;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private AppSettings _settings;
    private volatile DeckConfig _cachedDeck = new();
    private volatile string _cachedAuthToken = string.Empty;

    public ConfigStore()
    {
        var customDir = Environment.GetEnvironmentVariable("POCKETDECK_DATA_DIR");
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _dataDir = !string.IsNullOrWhiteSpace(customDir)
            ? customDir
            : Path.Combine(appData, "PocketDeck");
        _configPath = Path.Combine(_dataDir, "config.json");
        _iconsDir = Path.Combine(_dataDir, "icons");

        Directory.CreateDirectory(_dataDir);
        Directory.CreateDirectory(_iconsDir);

        _settings = LoadOrCreate();
        _cachedDeck = _settings.Deck;
        _cachedAuthToken = _settings.AuthToken;
    }

    public string DataDirectory => _dataDir;

    public AppSettings GetSnapshot()
    {
        _lock.Wait();
        try
        {
            var json = JsonSerializer.Serialize(_settings, JsonOptions);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions)!;
        }
        finally
        {
            _lock.Release();
        }
    }

    public string GetAuthToken() => _cachedAuthToken;

    public int GetPort()
    {
        _lock.Wait();
        try
        {
            return _settings.Port;
        }
        finally
        {
            _lock.Release();
        }
    }

    public ObsSettings GetObsSettings()
    {
        _lock.Wait();
        try
        {
            return new ObsSettings
            {
                Enabled = _settings.Obs.Enabled,
                Host = _settings.Obs.Host,
                Port = _settings.Obs.Port,
                Password = _settings.Obs.Password
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Fast read-only reference to the current DeckConfig (replaced atomically on save).
    /// Avoids JSON serialization/deserialization overhead during high-frequency state broadcasts.
    /// </summary>
    public DeckConfig GetDeckSnapshot() => _cachedDeck;

    public async Task SaveDeckAsync(DeckConfig deck)
    {
        await _lock.WaitAsync();
        try
        {
            deck.DeviceName = _settings.DeviceName;
            if (deck.Profiles.Count == 0)
            {
                deck.Profiles.Add(CreateDefaultDeck().Profiles[0]);
            }
            if (string.IsNullOrWhiteSpace(deck.ActiveProfileId) ||
                deck.Profiles.All(p => p.Id != deck.ActiveProfileId))
            {
                deck.ActiveProfileId = deck.Profiles[0].Id;
            }
            // Store an isolated snapshot so concurrent readers never observe partial mutation
            var cloneJson = JsonSerializer.Serialize(deck, JsonOptions);
            var immutableCopy = JsonSerializer.Deserialize<DeckConfig>(cloneJson, JsonOptions)!;
            _settings.Deck = immutableCopy;
            _cachedDeck = immutableCopy;
            await PersistUnlockedAsync();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task SaveObsSettingsAsync(ObsSettings obs)
    {
        await _lock.WaitAsync();
        try
        {
            _settings.Obs.Enabled = obs.Enabled;
            _settings.Obs.Host = string.IsNullOrWhiteSpace(obs.Host) ? "127.0.0.1" : obs.Host.Trim();
            _settings.Obs.Port = obs.Port is > 0 and <= 65535 ? obs.Port : 4455;
            if (obs.Password != "__KEEP_EXISTING__")
            {
                _settings.Obs.Password = obs.Password ?? string.Empty;
            }
            await PersistUnlockedAsync();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<string> RotateAuthTokenAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var next = GenerateToken();
            _settings.AuthToken = next;
            _cachedAuthToken = next;
            await PersistUnlockedAsync();
            return next;
        }
        finally
        {
            _lock.Release();
        }
    }

    public DeckButton? FindButton(string buttonId, string? profileId = null, string? pageId = null)
    {
        _lock.Wait();
        try
        {
            var profiles = _settings.Deck.Profiles;
            if (!string.IsNullOrWhiteSpace(profileId))
            {
                var p = profiles.FirstOrDefault(x => x.Id == profileId);
                if (p is not null)
                {
                    if (!string.IsNullOrWhiteSpace(pageId))
                    {
                        var page = p.Pages.FirstOrDefault(pg => pg.Id == pageId);
                        var btn = page?.Buttons.FirstOrDefault(b => b.Id == buttonId);
                        if (btn is not null) return CloneButton(btn);
                    }
                    foreach (var pg in p.Pages)
                    {
                        var btn = pg.Buttons.FirstOrDefault(b => b.Id == buttonId);
                        if (btn is not null) return CloneButton(btn);
                    }
                }
            }

            foreach (var p in profiles)
            {
                foreach (var pg in p.Pages)
                {
                    var btn = pg.Buttons.FirstOrDefault(b => b.Id == buttonId);
                    if (btn is not null) return CloneButton(btn);
                }
            }
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(string Id, string Url)> SaveIconAsync(Stream stream, string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp" or ".svg" or ".gif"))
        {
            throw new InvalidOperationException("Unsupported image format. Allowed: png, jpg, webp, svg, gif.");
        }

        var id = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(_iconsDir, id);
        await using var fs = File.Create(fullPath);
        await stream.CopyToAsync(fs);
        return (id, $"/api/icons/{id}");
    }

    public (string FullPath, string ContentType)? TryGetIconPath(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Contains('/') || id.Contains('\\') || id.Contains(".."))
            return null;

        var fullPath = Path.Combine(_iconsDir, id);
        if (!File.Exists(fullPath)) return null;

        var contentType = Path.GetExtension(id).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            ".gif" => "image/gif",
            _ => "application/octet-stream"
        };
        return (fullPath, contentType);
    }

    private static DeckButton CloneButton(DeckButton button)
    {
        var json = JsonSerializer.Serialize(button, JsonOptions);
        return JsonSerializer.Deserialize<DeckButton>(json, JsonOptions)!;
    }

    private AppSettings LoadOrCreate()
    {
        if (File.Exists(_configPath))
        {
            try
            {
                var json = File.ReadAllText(_configPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.AuthToken))
                        loaded.AuthToken = GenerateToken();
                    if (string.IsNullOrWhiteSpace(loaded.DeviceName))
                        loaded.DeviceName = Environment.MachineName;
                    if (loaded.Deck.Profiles.Count == 0)
                        loaded.Deck = CreateDefaultDeck();
                    loaded.Deck.DeviceName = loaded.DeviceName;
                    return loaded;
                }
            }
            catch
            {
                // Fall back to fresh default config if file is corrupted
            }
        }

        var fresh = new AppSettings
        {
            Port = 5178,
            AuthToken = GenerateToken(),
            DeviceName = Environment.MachineName,
            Obs = new ObsSettings(),
            Deck = CreateDefaultDeck()
        };
        File.WriteAllText(_configPath, JsonSerializer.Serialize(fresh, JsonOptions));
        return fresh;
    }

    private async Task PersistUnlockedAsync()
    {
        var json = JsonSerializer.Serialize(_settings, JsonOptions);
        var tmpPath = _configPath + ".tmp";
        await File.WriteAllTextAsync(tmpPath, json);
        File.Move(tmpPath, _configPath, overwrite: true);
    }

    private static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static DeckConfig CreateDefaultDeck()
    {
        return new DeckConfig
        {
            Version = 1,
            DeviceName = Environment.MachineName,
            ActiveProfileId = "main",
            Profiles = new List<DeckProfile>
            {
                new()
                {
                    Id = "main",
                    Name = "Main Deck",
                    Columns = 5,
                    Rows = 3,
                    Pages = new List<DeckPage>
                    {
                        new()
                        {
                            Id = "home",
                            Name = "Home",
                            IsFolder = false,
                            Buttons = new List<DeckButton>
                            {
                                new()
                                {
                                    Id = "btn-play",
                                    Slot = 0,
                                    Label = "Play / Pause",
                                    Icon = "play_pause",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#3B82F6",
                                    Action = new ActionConfig { Type = "media", Params = new() { ["command"] = "play_pause" } }
                                },
                                new()
                                {
                                    Id = "btn-prev",
                                    Slot = 1,
                                    Label = "Prev Track",
                                    Icon = "skip_previous",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#60A5FA",
                                    Action = new ActionConfig { Type = "media", Params = new() { ["command"] = "prev" } }
                                },
                                new()
                                {
                                    Id = "btn-next",
                                    Slot = 2,
                                    Label = "Next Track",
                                    Icon = "skip_next",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#60A5FA",
                                    Action = new ActionConfig { Type = "media", Params = new() { ["command"] = "next" } }
                                },
                                new()
                                {
                                    Id = "btn-vol-down",
                                    Slot = 3,
                                    Label = "Vol -",
                                    Icon = "volume_down",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#10B981",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "master", ["operation"] = "volume_down", ["step"] = "5" } }
                                },
                                new()
                                {
                                    Id = "btn-vol-up",
                                    Slot = 4,
                                    Label = "Vol +",
                                    Icon = "volume_up",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#10B981",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "master", ["operation"] = "volume_up", ["step"] = "5" } }
                                },
                                new()
                                {
                                    Id = "btn-mute",
                                    Slot = 5,
                                    Label = "Master Mute",
                                    Icon = "volume_off",
                                    BackgroundColor = "#231B20",
                                    AccentColor = "#EF4444",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "master", ["operation"] = "mute_toggle" } }
                                },
                                new()
                                {
                                    Id = "btn-screenshot",
                                    Slot = 6,
                                    Label = "Snip Screen",
                                    Icon = "screenshot",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#A855F7",
                                    Action = new ActionConfig { Type = "hotkey", Params = new() { ["keys"] = "Win+Shift+S" } }
                                },
                                new()
                                {
                                    Id = "btn-terminal",
                                    Slot = 7,
                                    Label = "Terminal",
                                    Icon = "terminal",
                                    BackgroundColor = "#182026",
                                    AccentColor = "#06B6D4",
                                    Action = new ActionConfig { Type = "launch", Params = new() { ["target"] = "wt.exe" } }
                                },
                                new()
                                {
                                    Id = "btn-obs-folder",
                                    Slot = 8,
                                    Label = "OBS Studio",
                                    Sublabel = "Folder",
                                    Icon = "videocam",
                                    BackgroundColor = "#1E1B2E",
                                    AccentColor = "#8B5CF6",
                                    Action = new ActionConfig { Type = "folder", Params = new() { ["pageId"] = "obs" } }
                                },
                                new()
                                {
                                    Id = "btn-mixer-folder",
                                    Slot = 9,
                                    Label = "Audio Mixer",
                                    Sublabel = "Folder",
                                    Icon = "tune",
                                    BackgroundColor = "#182422",
                                    AccentColor = "#14B8A6",
                                    Action = new ActionConfig { Type = "folder", Params = new() { ["pageId"] = "mixer" } }
                                },
                                new()
                                {
                                    Id = "btn-taskmgr",
                                    Slot = 10,
                                    Label = "Task Mgr",
                                    Icon = "monitor_heart",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#F59E0B",
                                    Action = new ActionConfig { Type = "hotkey", Params = new() { ["keys"] = "Ctrl+Shift+Esc" } }
                                },
                                new()
                                {
                                    Id = "btn-lock",
                                    Slot = 14,
                                    Label = "Desktop",
                                    Icon = "desktop",
                                    BackgroundColor = "#1C2028",
                                    AccentColor = "#64748B",
                                    Action = new ActionConfig { Type = "hotkey", Params = new() { ["keys"] = "Win+D" } }
                                }
                            }
                        },
                        new()
                        {
                            Id = "obs",
                            Name = "OBS Studio",
                            IsFolder = true,
                            Buttons = new List<DeckButton>
                            {
                                new()
                                {
                                    Id = "obs-back",
                                    Slot = 0,
                                    Label = "Back",
                                    Icon = "arrow_back",
                                    BackgroundColor = "#181B20",
                                    AccentColor = "#94A3B8",
                                    Action = new ActionConfig { Type = "back" }
                                },
                                new()
                                {
                                    Id = "obs-rec",
                                    Slot = 1,
                                    Label = "Record",
                                    Icon = "radio_button_checked",
                                    BackgroundColor = "#26191D",
                                    AccentColor = "#EF4444",
                                    Action = new ActionConfig { Type = "obs", Params = new() { ["command"] = "toggle_record" } }
                                },
                                new()
                                {
                                    Id = "obs-stream",
                                    Slot = 2,
                                    Label = "Go Live",
                                    Icon = "sensors",
                                    BackgroundColor = "#221A2E",
                                    AccentColor = "#A855F7",
                                    Action = new ActionConfig { Type = "obs", Params = new() { ["command"] = "toggle_stream" } }
                                },
                                new()
                                {
                                    Id = "obs-replay-toggle",
                                    Slot = 3,
                                    Label = "Replay Buf",
                                    Icon = "history",
                                    BackgroundColor = "#242018",
                                    AccentColor = "#F59E0B",
                                    Action = new ActionConfig { Type = "obs", Params = new() { ["command"] = "toggle_replay" } }
                                },
                                new()
                                {
                                    Id = "obs-replay-save",
                                    Slot = 4,
                                    Label = "Save Clip",
                                    Icon = "movie",
                                    BackgroundColor = "#1C2228",
                                    AccentColor = "#38BDF8",
                                    Action = new ActionConfig { Type = "obs", Params = new() { ["command"] = "save_replay" } }
                                },
                                new()
                                {
                                    Id = "obs-mic-mute",
                                    Slot = 5,
                                    Label = "Mic Mute",
                                    Icon = "mic_off",
                                    BackgroundColor = "#241B1E",
                                    AccentColor = "#F43F5E",
                                    Action = new ActionConfig { Type = "obs", Params = new() { ["command"] = "toggle_mute", ["inputName"] = "Mic/Aux" } }
                                }
                            }
                        },
                        new()
                        {
                            Id = "mixer",
                            Name = "Audio Mixer",
                            IsFolder = true,
                            Buttons = new List<DeckButton>
                            {
                                new()
                                {
                                    Id = "mix-back",
                                    Slot = 0,
                                    Label = "Back",
                                    Icon = "arrow_back",
                                    BackgroundColor = "#181B20",
                                    AccentColor = "#94A3B8",
                                    Action = new ActionConfig { Type = "back" }
                                },
                                new()
                                {
                                    Id = "mix-spotify-mute",
                                    Slot = 1,
                                    Label = "Spotify",
                                    Sublabel = "Mute",
                                    Icon = "music_note",
                                    BackgroundColor = "#17251E",
                                    AccentColor = "#22C55E",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "Spotify", ["operation"] = "mute_toggle" } }
                                },
                                new()
                                {
                                    Id = "mix-spotify-down",
                                    Slot = 2,
                                    Label = "Spotify -",
                                    Icon = "volume_down",
                                    BackgroundColor = "#17251E",
                                    AccentColor = "#22C55E",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "Spotify", ["operation"] = "volume_down", ["step"] = "10" } }
                                },
                                new()
                                {
                                    Id = "mix-spotify-up",
                                    Slot = 3,
                                    Label = "Spotify +",
                                    Icon = "volume_up",
                                    BackgroundColor = "#17251E",
                                    AccentColor = "#22C55E",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "Spotify", ["operation"] = "volume_up", ["step"] = "10" } }
                                },
                                new()
                                {
                                    Id = "mix-discord-mute",
                                    Slot = 6,
                                    Label = "Discord",
                                    Sublabel = "Mute",
                                    Icon = "headset",
                                    BackgroundColor = "#1C1E2E",
                                    AccentColor = "#6366F1",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "Discord", ["operation"] = "mute_toggle" } }
                                },
                                new()
                                {
                                    Id = "mix-discord-down",
                                    Slot = 7,
                                    Label = "Discord -",
                                    Icon = "volume_down",
                                    BackgroundColor = "#1C1E2E",
                                    AccentColor = "#6366F1",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "Discord", ["operation"] = "volume_down", ["step"] = "10" } }
                                },
                                new()
                                {
                                    Id = "mix-discord-up",
                                    Slot = 8,
                                    Label = "Discord +",
                                    Icon = "volume_up",
                                    BackgroundColor = "#1C1E2E",
                                    AccentColor = "#6366F1",
                                    Action = new ActionConfig { Type = "audio", Params = new() { ["target"] = "Discord", ["operation"] = "volume_up", ["step"] = "10" } }
                                }
                            }
                        }
                    }
                }
            }
        };
    }
}
