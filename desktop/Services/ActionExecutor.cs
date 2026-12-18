using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

public sealed class ActionExecutor
{
    private readonly HotkeyService _hotkeys;
    private readonly AudioMixerService _audio;
    private readonly ObsClientService _obs;
    private readonly ProcessWebhookService _proc;

    public ActionExecutor(
        HotkeyService hotkeys,
        AudioMixerService audio,
        ObsClientService obs,
        ProcessWebhookService proc)
    {
        _hotkeys = hotkeys;
        _audio = audio;
        _obs = obs;
        _proc = proc;
    }

    public async Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken ct)
    {
        var type = (action.Type ?? "none").Trim().ToLowerInvariant();
        return type switch
        {
            "none" or "" => ActionExecutionResult.Ok("No action assigned"),
            "hotkey" => _hotkeys.SendHotkey(action.GetParam("keys")),
            "macro" => await _hotkeys.ExecuteMacroAsync(action.GetParam("steps"), ct),
            "launch" => _proc.Launch(action),
            "media" => _hotkeys.SendMediaKey(action.GetParam("command", "play_pause")),
            "audio" => _audio.Execute(action),
            "obs" => await _obs.ExecuteAsync(action, ct),
            "script" => _proc.RunScript(action),
            "webhook" => await _proc.SendWebhookAsync(action, ct),
            "folder" or "back" => ActionExecutionResult.Ok("Client navigation"),
            _ => ActionExecutionResult.Fail($"Unsupported action type: {action.Type}")
        };
    }

    public Dictionary<string, ButtonLiveState> ComputeLiveStates(DeckConfig deck)
    {
        var states = new Dictionary<string, ButtonLiveState>();
        var obs = _obs.GetStatus();
        AudioSnapshot? audioSnap = null;

        foreach (var profile in deck.Profiles)
        {
            foreach (var page in profile.Pages)
            {
                foreach (var btn in page.Buttons)
                {
                    var type = (btn.Action.Type ?? "").Trim().ToLowerInvariant();
                    if (type == "obs")
                    {
                        var st = ComputeObsState(btn.Action, obs);
                        if (st is not null) states[btn.Id] = st;
                    }
                    else if (type == "audio")
                    {
                        audioSnap ??= _audio.GetSnapshot();
                        var target = btn.Action.GetParam("target", "master").Trim();
                        var audioState = ResolveAudioLiveState(target, audioSnap);

                        if (audioState is { } a)
                        {
                            var op = btn.Action.GetParam("operation", "mute_toggle").Trim().ToLowerInvariant();
                            states[btn.Id] = new ButtonLiveState
                            {
                                Active = op.StartsWith("mute") && a.Muted,
                                Muted = a.Muted,
                                Badge = a.Muted ? "MUTE" : $"{a.Volume}%",
                                Progress = a.Volume / 100f,
                                GlowColor = a.Muted ? "#EF4444" : null
                            };
                        }
                    }
                }
            }
        }

        return states;
    }

    private static (int Volume, bool Muted)? ResolveAudioLiveState(string target, AudioSnapshot snap)
    {
        if (string.IsNullOrWhiteSpace(target) || target.Equals("master", StringComparison.OrdinalIgnoreCase))
            return snap.Master;

        if (target.Equals("mic", StringComparison.OrdinalIgnoreCase) ||
            target.Equals("default_mic", StringComparison.OrdinalIgnoreCase))
            return snap.DefaultMic;

        if (target.StartsWith("device:", StringComparison.OrdinalIgnoreCase) ||
            target.StartsWith("render:", StringComparison.OrdinalIgnoreCase) ||
            target.StartsWith("capture:", StringComparison.OrdinalIgnoreCase))
        {
            var flowFilter = target.StartsWith("render:", StringComparison.OrdinalIgnoreCase)
                ? "render"
                : target.StartsWith("capture:", StringComparison.OrdinalIgnoreCase)
                    ? "capture"
                    : null;
            var q = target[(target.IndexOf(':') + 1)..].Trim();
            var dev = snap.Devices.FirstOrDefault(d =>
                (flowFilter is null || d.Flow.Equals(flowFilter, StringComparison.OrdinalIgnoreCase)) &&
                (d.Id.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 d.Name.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 d.Name.Contains(q, StringComparison.OrdinalIgnoreCase)));
            return dev is null ? null : (dev.Volume, dev.Muted);
        }

        var match = snap.Sessions.FirstOrDefault(s =>
            s.ProcessName.Equals(target, StringComparison.OrdinalIgnoreCase) ||
            s.DisplayName.Equals(target, StringComparison.OrdinalIgnoreCase) ||
            s.ProcessName.Contains(target, StringComparison.OrdinalIgnoreCase));
        if (match is not null) return (match.Volume, match.Muted);

        var fallbackDev = snap.Devices.FirstOrDefault(d =>
            d.Name.Equals(target, StringComparison.OrdinalIgnoreCase) ||
            d.Name.Contains(target, StringComparison.OrdinalIgnoreCase));
        return fallbackDev is null ? null : (fallbackDev.Volume, fallbackDev.Muted);
    }

    private static ButtonLiveState? ComputeObsState(ActionConfig action, ObsStatusDto obs)
    {
        if (!obs.Connected)
        {
            return new ButtonLiveState
            {
                Active = false,
                Badge = "OFF"
            };
        }

        var cmd = action.GetParam("command").Trim().ToLowerInvariant();
        return cmd switch
        {
            "toggle_record" or "start_record" or "stop_record" => new ButtonLiveState
            {
                Active = obs.IsRecording,
                Badge = obs.IsRecordingPaused ? "PAUSE" : (obs.IsRecording ? "REC" : null),
                GlowColor = obs.IsRecordingPaused ? "#F59E0B" : (obs.IsRecording ? "#EF4444" : null)
            },
            "toggle_record_pause" => new ButtonLiveState
            {
                Active = obs.IsRecordingPaused,
                Badge = obs.IsRecordingPaused ? "PAUSED" : (obs.IsRecording ? "REC" : null),
                GlowColor = obs.IsRecordingPaused ? "#F59E0B" : null
            },
            "toggle_stream" or "start_stream" or "stop_stream" => new ButtonLiveState
            {
                Active = obs.IsStreaming,
                Badge = obs.IsStreaming ? "LIVE" : null,
                GlowColor = obs.IsStreaming ? "#A855F7" : null
            },
            "toggle_virtual_cam" => new ButtonLiveState
            {
                Active = obs.IsVirtualCamActive,
                Badge = obs.IsVirtualCamActive ? "VCAM" : null,
                GlowColor = obs.IsVirtualCamActive ? "#06B6D4" : null
            },
            "toggle_studio_mode" => new ButtonLiveState
            {
                Active = obs.IsStudioModeEnabled,
                Badge = obs.IsStudioModeEnabled ? "ON" : null,
                GlowColor = obs.IsStudioModeEnabled ? "#3B82F6" : null
            },
            "toggle_replay" => new ButtonLiveState
            {
                Active = obs.IsReplayBufferActive,
                Badge = obs.IsReplayBufferActive ? "ON" : null,
                GlowColor = obs.IsReplayBufferActive ? "#F59E0B" : null
            },
            "switch_scene" => BuildSceneState(action.GetParam("sceneName"), obs),
            "switch_scene_index" => BuildDynamicSceneState(action.GetParam("index", "0"), obs),
            "set_preview_scene" => BuildPreviewSceneState(action.GetParam("sceneName"), obs),
            "toggle_mute" or "volume_up" or "volume_down" or "volume_set" => BuildObsAudioState(action.GetParam("inputName"), cmd, obs),
            "toggle_source" => BuildObsSourceState(action.GetParam("sceneName"), action.GetParam("sourceName"), obs),
            "toggle_source_index" => BuildDynamicSourceState(action.GetParam("index", "0"), obs),
            _ => null
        };
    }

    private static ButtonLiveState BuildSceneState(string sceneName, ObsStatusDto obs)
    {
        var isCurrent = !string.IsNullOrWhiteSpace(sceneName) &&
                        string.Equals(obs.CurrentScene, sceneName, StringComparison.OrdinalIgnoreCase);
        return new ButtonLiveState
        {
            Active = isCurrent,
            Badge = isCurrent ? "LIVE" : null,
            GlowColor = isCurrent ? "#22C55E" : null
        };
    }

    private static ButtonLiveState BuildPreviewSceneState(string sceneName, ObsStatusDto obs)
    {
        var isPrev = !string.IsNullOrWhiteSpace(sceneName) &&
                     string.Equals(obs.CurrentPreviewScene, sceneName, StringComparison.OrdinalIgnoreCase);
        return new ButtonLiveState
        {
            Active = isPrev,
            Badge = isPrev ? "PREV" : null,
            GlowColor = isPrev ? "#38BDF8" : null
        };
    }

    private static ButtonLiveState BuildObsAudioState(string inputName, string cmd, ObsStatusDto obs)
    {
        var muted = !string.IsNullOrWhiteSpace(inputName) &&
                    obs.InputMuted.TryGetValue(inputName, out var m) && m;
        int pct = 0;
        var hasVol = !string.IsNullOrWhiteSpace(inputName) &&
                     obs.InputVolumePct.TryGetValue(inputName, out pct);
        return new ButtonLiveState
        {
            Active = cmd == "toggle_mute" && muted,
            Muted = muted,
            Badge = muted ? "MUTE" : (hasVol ? $"{pct}%" : "ON"),
            Progress = hasVol ? pct / 100f : null,
            GlowColor = muted ? "#EF4444" : null
        };
    }

    private static ButtonLiveState? BuildObsSourceState(string sceneName, string sourceName, ObsStatusDto obs)
    {
        var sc = string.IsNullOrWhiteSpace(sceneName) ? obs.CurrentScene : sceneName;
        if (string.IsNullOrWhiteSpace(sc) || string.IsNullOrWhiteSpace(sourceName)) return null;
        if (!obs.SourceEnabled.TryGetValue($"{sc}::{sourceName}", out var enabled)) return null;
        return new ButtonLiveState
        {
            Active = enabled,
            Badge = enabled ? "ON" : "OFF",
            GlowColor = enabled ? "#22C55E" : null
        };
    }

    private static ButtonLiveState BuildDynamicSceneState(string indexStr, ObsStatusDto obs)
    {
        var idx = int.TryParse(indexStr, out var n) ? n : 0;
        if (idx < 0 || idx >= obs.Scenes.Count)
        {
            return new ButtonLiveState
            {
                Active = false,
                Label = $"Scene #{idx + 1}",
                Sublabel = "Empty",
                Badge = "—"
            };
        }
        var sceneName = obs.Scenes[idx];
        var isCurrent = string.Equals(obs.CurrentScene, sceneName, StringComparison.OrdinalIgnoreCase);
        return new ButtonLiveState
        {
            Active = isCurrent,
            Label = sceneName,
            Sublabel = "Auto Scene",
            Badge = isCurrent ? "LIVE" : null,
            GlowColor = isCurrent ? "#22C55E" : null
        };
    }

    private static ButtonLiveState BuildDynamicSourceState(string indexStr, ObsStatusDto obs)
    {
        var idx = int.TryParse(indexStr, out var n) ? n : 0;
        var sc = obs.CurrentScene;
        if (string.IsNullOrWhiteSpace(sc) ||
            !obs.SceneSources.TryGetValue(sc, out var list) ||
            idx < 0 || idx >= list.Count)
        {
            return new ButtonLiveState
            {
                Active = false,
                Label = $"Source #{idx + 1}",
                Sublabel = sc ?? "No Scene",
                Badge = "—"
            };
        }
        var srcName = list[idx];
        var enabled = obs.SourceEnabled.TryGetValue($"{sc}::{srcName}", out var e) && e;
        return new ButtonLiveState
        {
            Active = enabled,
            Label = srcName,
            Sublabel = sc,
            Badge = enabled ? "ON" : "OFF",
            GlowColor = enabled ? "#22C55E" : null
        };
    }
}
