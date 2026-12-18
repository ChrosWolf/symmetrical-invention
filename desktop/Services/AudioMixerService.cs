using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

public sealed class AudioSnapshot
{
    public (int Volume, bool Muted)? Master { get; init; }
    public (int Volume, bool Muted)? DefaultMic { get; init; }
    public List<AudioDeviceDto> Devices { get; init; } = new();
    public List<AudioSessionDto> Sessions { get; init; } = new();
}

public sealed class AudioMixerService
{
    private readonly object _audioLock = new();
    private readonly Dictionary<int, (string Name, long ExpiresAtMs)> _pidCache = new();

    public AudioSnapshot GetSnapshot()
    {
        lock (_audioLock)
        {
            (int Volume, bool Muted)? master = null;
            (int Volume, bool Muted)? defaultMic = null;
            var devices = new List<AudioDeviceDto>();
            var sessionMap = new Dictionary<string, (AudioSessionDto Dto, HashSet<string> DeviceNames, bool AnyUnmuted)>(
                StringComparer.OrdinalIgnoreCase);

            try
            {
                using var enumerator = new MMDeviceEnumerator();

                // Master default render endpoint
                try
                {
                    using var defRender = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                    master = (
                        (int)Math.Round(defRender.AudioEndpointVolume.MasterVolumeLevelScalar * 100f),
                        defRender.AudioEndpointVolume.Mute
                    );
                }
                catch { }

                // Default microphone (Communications preferred, fallback to Multimedia)
                defaultMic = ReadDefaultMicState(enumerator);

                // All active Render devices + their per-app sessions
                var renderDevices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
                foreach (var dev in renderDevices)
                {
                    using (dev)
                    {
                        string devName;
                        try
                        {
                            devName = dev.FriendlyName;
                            devices.Add(new AudioDeviceDto
                            {
                                Id = dev.ID,
                                Name = devName,
                                Flow = "render",
                                Volume = (int)Math.Round(dev.AudioEndpointVolume.MasterVolumeLevelScalar * 100f),
                                Muted = dev.AudioEndpointVolume.Mute
                            });
                        }
                        catch
                        {
                            continue;
                        }

                        try
                        {
                            var sessions = dev.AudioSessionManager.Sessions;
                            for (var i = 0; i < sessions.Count; i++)
                            {
                                var session = sessions[i];
                                if (session.IsSystemSoundsSession) continue;

                                var state = session.State;
                                if (state == AudioSessionState.AudioSessionStateExpired) continue;

                                var procName = ResolveProcessName((int)session.GetProcessID);
                                if (string.IsNullOrWhiteSpace(procName)) continue;

                                var displayName = !string.IsNullOrWhiteSpace(session.DisplayName) && !session.DisplayName.StartsWith("@")
                                    ? session.DisplayName
                                    : procName;

                                var vol = (int)Math.Round(session.SimpleAudioVolume.Volume * 100f);
                                var muted = session.SimpleAudioVolume.Mute;
                                var isActive = state == AudioSessionState.AudioSessionStateActive;

                                if (!sessionMap.TryGetValue(procName, out var entry))
                                {
                                    var devSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { devName };
                                    var dto = new AudioSessionDto
                                    {
                                        ProcessName = procName,
                                        DisplayName = displayName,
                                        DeviceName = devName,
                                        TrackCount = 1,
                                        Volume = vol,
                                        Muted = muted,
                                        State = isActive ? "active" : "inactive"
                                    };
                                    sessionMap[procName] = (dto, devSet, !muted);
                                }
                                else
                                {
                                    entry.DeviceNames.Add(devName);
                                    var dto = entry.Dto;
                                    var anyUnmuted = entry.AnyUnmuted || !muted;
                                    if (isActive && dto.State != "active")
                                    {
                                        dto.Volume = vol;
                                        dto.State = "active";
                                    }
                                    dto.Muted = !anyUnmuted;
                                    dto.TrackCount = entry.DeviceNames.Count;
                                    dto.DeviceName = entry.DeviceNames.Count == 1
                                        ? entry.DeviceNames.First()
                                        : $"{entry.DeviceNames.Count} tracks";
                                    sessionMap[procName] = (dto, entry.DeviceNames, anyUnmuted);
                                }
                            }
                        }
                        catch
                        {
                            // Some virtual audio endpoints do not expose session manager
                        }
                    }
                }

                // All active Capture (Microphone / Line-in) devices
                var captureDevices = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
                foreach (var dev in captureDevices)
                {
                    using (dev)
                    {
                        try
                        {
                            devices.Add(new AudioDeviceDto
                            {
                                Id = dev.ID,
                                Name = dev.FriendlyName,
                                Flow = "capture",
                                Volume = (int)Math.Round(dev.AudioEndpointVolume.MasterVolumeLevelScalar * 100f),
                                Muted = dev.AudioEndpointVolume.Mute
                            });
                        }
                        catch { }
                    }
                }
            }
            catch { }

            var orderedSessions = sessionMap.Values
                .Select(x => x.Dto)
                .OrderByDescending(s => s.State == "active")
                .ThenBy(s => s.ProcessName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new AudioSnapshot
            {
                Master = master,
                DefaultMic = defaultMic,
                Devices = devices,
                Sessions = orderedSessions
            };
        }
    }

    public (int Volume, bool Muted)? GetMasterState() => GetSnapshot().Master;

    public List<AudioSessionDto> GetSessions() => GetSnapshot().Sessions;

    public ActionExecutionResult Execute(ActionConfig action)
    {
        var target = action.GetParam("target", "master").Trim();
        var operation = action.GetParam("operation", "mute_toggle").Trim().ToLowerInvariant();
        var step = int.TryParse(action.GetParam("step", "5"), out var s) ? Math.Clamp(s, 1, 50) : 5;
        var value = int.TryParse(action.GetParam("value", "50"), out var v) ? Math.Clamp(v, 0, 100) : 50;

        lock (_audioLock)
        {
            try
            {
                using var enumerator = new MMDeviceEnumerator();

                // 1. Master output
                if (string.IsNullOrWhiteSpace(target) || target.Equals("master", StringComparison.OrdinalIgnoreCase))
                {
                    using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                    return ApplyEndpointOperation(new List<MMDevice> { device }, "Master", operation, step, value);
                }

                // 2. Default Microphone (Capture device)
                if (target.Equals("mic", StringComparison.OrdinalIgnoreCase) ||
                    target.Equals("default_mic", StringComparison.OrdinalIgnoreCase))
                {
                    var mic = TryGetDefaultMicDevice(enumerator);
                    if (mic is null)
                        return ActionExecutionResult.Fail("No active default microphone found");
                    using (mic)
                    {
                        return ApplyEndpointOperation(new List<MMDevice> { mic }, "Microphone", operation, step, value);
                    }
                }

                // 3. Explicit Windows Audio Track / Device via "device:<name>", "render:<name>", or "capture:<name>"
                if (target.StartsWith("device:", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("render:", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("capture:", StringComparison.OrdinalIgnoreCase))
                {
                    DataFlow? flowFilter = target.StartsWith("render:", StringComparison.OrdinalIgnoreCase)
                        ? DataFlow.Render
                        : target.StartsWith("capture:", StringComparison.OrdinalIgnoreCase)
                            ? DataFlow.Capture
                            : null;
                    var colonIdx = target.IndexOf(':');
                    var query = target[(colonIdx + 1)..].Trim();
                    if (string.IsNullOrWhiteSpace(query))
                        return ActionExecutionResult.Fail("Audio device name is empty");

                    var matchedDevices = FindDevicesByName(enumerator, query, flowFilter);
                    try
                    {
                        if (matchedDevices.Count == 0)
                            return ActionExecutionResult.Fail($"Audio track '{query}' not found");
                        return ApplyEndpointOperation(matchedDevices, query, operation, step, value);
                    }
                    finally
                    {
                        foreach (var d in matchedDevices) d.Dispose();
                    }
                }

                // 4. Per-application WASAPI sessions across ALL active render audio tracks/devices
                var matchedSessions = new List<(AudioSessionControl Session, bool IsActive, string DeviceName)>();
                var keptDevices = new List<MMDevice>();
                try
                {
                    var renderDevices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
                    foreach (var dev in renderDevices)
                    {
                        var usedDevice = false;
                        try
                        {
                            var sessions = dev.AudioSessionManager.Sessions;
                            for (var i = 0; i < sessions.Count; i++)
                            {
                                var session = sessions[i];
                                if (session.IsSystemSoundsSession) continue;
                                if (session.State == AudioSessionState.AudioSessionStateExpired) continue;

                                var procName = ResolveProcessName((int)session.GetProcessID);
                                var dispName = session.DisplayName ?? string.Empty;
                                if (MatchesTarget(procName, dispName, target))
                                {
                                    matchedSessions.Add((session, session.State == AudioSessionState.AudioSessionStateActive, dev.FriendlyName));
                                    usedDevice = true;
                                }
                            }
                        }
                        catch { }

                        if (usedDevice) keptDevices.Add(dev);
                        else dev.Dispose();
                    }

                    // Fallback: if no per-app session matched, check if target matches an audio track/device name directly
                    if (matchedSessions.Count == 0)
                    {
                        var fallbackDevices = FindDevicesByName(enumerator, target);
                        try
                        {
                            if (fallbackDevices.Count > 0)
                            {
                                return ApplyEndpointOperation(fallbackDevices, target, operation, step, value);
                            }
                        }
                        finally
                        {
                            foreach (var d in fallbackDevices) d.Dispose();
                        }
                        return ActionExecutionResult.Fail($"No active audio session or track found for '{target}'");
                    }

                    // If ANY session is unmuted, mute_toggle mutes ALL sessions across all tracks cleanly
                    var anyUnmuted = matchedSessions.Any(x => !x.Session.SimpleAudioVolume.Mute);
                    var primary = (matchedSessions.FirstOrDefault(x => x.IsActive).Session ?? matchedSessions[0].Session).SimpleAudioVolume;

                    var nextMute = operation switch
                    {
                        "mute_toggle" => anyUnmuted,
                        "mute_on" => true,
                        "mute_off" => false,
                        _ => !anyUnmuted
                    };

                    var nextVol = operation switch
                    {
                        "volume_up" => Math.Clamp(primary.Volume + step / 100f, 0f, 1f),
                        "volume_down" => Math.Clamp(primary.Volume - step / 100f, 0f, 1f),
                        "volume_set" => value / 100f,
                        _ => primary.Volume
                    };

                    foreach (var (session, _, _) in matchedSessions)
                    {
                        if (operation is "mute_toggle" or "mute_on" or "mute_off")
                        {
                            session.SimpleAudioVolume.Mute = nextMute;
                        }
                        else if (operation is "volume_up" or "volume_down" or "volume_set")
                        {
                            session.SimpleAudioVolume.Volume = nextVol;
                            if (operation == "volume_up" && session.SimpleAudioVolume.Mute)
                                session.SimpleAudioVolume.Mute = false;
                        }
                        else
                        {
                            return ActionExecutionResult.Fail($"Unknown audio operation: {operation}");
                        }
                    }

                    var trackSuffix = matchedSessions.Count > 1 ? $" ({matchedSessions.Count} tracks)" : string.Empty;
                    var pct = (int)Math.Round(nextVol * 100f);
                    return operation.StartsWith("mute")
                        ? ActionExecutionResult.Ok($"{target} {(nextMute ? "muted" : "unmuted")}{trackSuffix}")
                        : ActionExecutionResult.Ok($"{target} {pct}%{trackSuffix}");
                }
                finally
                {
                    foreach (var d in keptDevices) d.Dispose();
                }
            }
            catch (Exception ex)
            {
                return ActionExecutionResult.Fail($"Audio error: {ex.Message}");
            }
        }
    }

    private static ActionExecutionResult ApplyEndpointOperation(
        List<MMDevice> devices,
        string label,
        string operation,
        int step,
        int value)
    {
        var anyUnmuted = devices.Any(d => !d.AudioEndpointVolume.Mute);
        var primaryEp = devices[0].AudioEndpointVolume;

        var nextMute = operation switch
        {
            "mute_toggle" => anyUnmuted,
            "mute_on" => true,
            "mute_off" => false,
            _ => !anyUnmuted
        };

        var nextVol = operation switch
        {
            "volume_up" => Math.Clamp(primaryEp.MasterVolumeLevelScalar + step / 100f, 0f, 1f),
            "volume_down" => Math.Clamp(primaryEp.MasterVolumeLevelScalar - step / 100f, 0f, 1f),
            "volume_set" => value / 100f,
            _ => primaryEp.MasterVolumeLevelScalar
        };

        foreach (var d in devices)
        {
            var ep = d.AudioEndpointVolume;
            if (operation is "mute_toggle" or "mute_on" or "mute_off")
            {
                ep.Mute = nextMute;
            }
            else if (operation is "volume_up" or "volume_down" or "volume_set")
            {
                ep.MasterVolumeLevelScalar = nextVol;
                if (operation == "volume_up" && ep.Mute) ep.Mute = false;
            }
            else
            {
                return ActionExecutionResult.Fail($"Unknown audio operation: {operation}");
            }
        }

        var pct = (int)Math.Round(nextVol * 100f);
        return operation.StartsWith("mute")
            ? ActionExecutionResult.Ok($"{label} {(nextMute ? "muted" : "unmuted")}")
            : ActionExecutionResult.Ok($"{label} {pct}%");
    }

    private static List<MMDevice> FindDevicesByName(MMDeviceEnumerator enumerator, string query, DataFlow? flowFilter = null)
    {
        var matches = new List<MMDevice>();
        var flows = flowFilter.HasValue ? new[] { flowFilter.Value } : new[] { DataFlow.Render, DataFlow.Capture };
        foreach (var flow in flows)
        {
            try
            {
                var col = enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active);
                foreach (var dev in col)
                {
                    var matched = false;
                    try
                    {
                        var name = dev.FriendlyName ?? string.Empty;
                        if (dev.ID.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                            name.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                            name.Contains(query, StringComparison.OrdinalIgnoreCase))
                        {
                            matches.Add(dev);
                            matched = true;
                        }
                    }
                    catch { }

                    if (!matched) dev.Dispose();
                }
            }
            catch { }
        }
        return matches;
    }

    private static MMDevice? TryGetDefaultMicDevice(MMDeviceEnumerator enumerator)
    {
        foreach (var role in new[] { Role.Communications, Role.Multimedia })
        {
            try { return enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, role); }
            catch { }
        }
        return null;
    }

    private static (int Volume, bool Muted)? ReadDefaultMicState(MMDeviceEnumerator enumerator)
    {
        var mic = TryGetDefaultMicDevice(enumerator);
        if (mic is null) return null;
        using (mic)
        {
            try
            {
                return (
                    (int)Math.Round(mic.AudioEndpointVolume.MasterVolumeLevelScalar * 100f),
                    mic.AudioEndpointVolume.Mute
                );
            }
            catch
            {
                return null;
            }
        }
    }

    private static bool MatchesTarget(string procName, string dispName, string target)
    {
        if (string.IsNullOrWhiteSpace(target)) return false;
        return procName.Equals(target, StringComparison.OrdinalIgnoreCase) ||
               dispName.Equals(target, StringComparison.OrdinalIgnoreCase) ||
               procName.Contains(target, StringComparison.OrdinalIgnoreCase) ||
               (!string.IsNullOrWhiteSpace(dispName) && !dispName.StartsWith("@") &&
                dispName.Contains(target, StringComparison.OrdinalIgnoreCase));
    }

    private string ResolveProcessName(int processId)
    {
        if (processId <= 0) return string.Empty;
        var now = Environment.TickCount64;
        if (_pidCache.TryGetValue(processId, out var cached) && cached.ExpiresAtMs > now)
        {
            return cached.Name;
        }

        try
        {
            using var proc = Process.GetProcessById(processId);
            var name = proc.ProcessName;
            if (_pidCache.Count > 256) _pidCache.Clear();
            _pidCache[processId] = (name, now + 30_000);
            return name;
        }
        catch
        {
            _pidCache.Remove(processId);
            return string.Empty;
        }
    }
}
