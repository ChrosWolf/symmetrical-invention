using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

/// <summary>
/// Native OBS Studio WebSocket v5 client with SHA-256 auth, auto-reconnect, full streaming controls, and live state sync.
/// </summary>
public sealed class ObsClientService : IAsyncDisposable
{
    private readonly ConfigStore _configStore;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _pending = new();
    private readonly object _stateLock = new();

    private CancellationTokenSource _rootCts = new();
    private CancellationTokenSource? _connectionCts;
    private ClientWebSocket? _ws;
    private Task? _loopTask;

    private bool _connected;
    private string? _lastError;
    private string? _currentScene;
    private string? _currentPreviewScene;
    private bool _isStreaming;
    private bool _isRecording;
    private bool _isRecordingPaused;
    private bool _isReplayBufferActive;
    private bool _isVirtualCamActive;
    private bool _isStudioModeEnabled;
    private List<string> _scenes = new();
    private List<string> _inputs = new();
    private Dictionary<string, bool> _inputMuted = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, int> _inputVolumePct = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, List<string>> _sceneSources = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, bool> _sourceEnabled = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Dictionary<int, string>> _sceneItemIdMap = new(StringComparer.OrdinalIgnoreCase);

    public event Action? StateChanged;
    public event Action<string>? ProgramSceneChanged;

    public ObsClientService(ConfigStore configStore)
    {
        _configStore = configStore;
    }

    public void Start()
    {
        if (_loopTask is not null) return;
        _loopTask = Task.Run(() => RunLoopAsync(_rootCts.Token));
    }

    public void TriggerReconnect()
    {
        try { _connectionCts?.Cancel(); } catch { }
    }

    public ObsStatusDto GetStatus()
    {
        var cfg = _configStore.GetObsSettings();
        lock (_stateLock)
        {
            return new ObsStatusDto
            {
                Enabled = cfg.Enabled,
                Connected = _connected,
                LastError = _lastError,
                CurrentScene = _currentScene,
                CurrentPreviewScene = _currentPreviewScene,
                IsStreaming = _isStreaming,
                IsRecording = _isRecording,
                IsRecordingPaused = _isRecordingPaused,
                IsReplayBufferActive = _isReplayBufferActive,
                IsVirtualCamActive = _isVirtualCamActive,
                IsStudioModeEnabled = _isStudioModeEnabled,
                Scenes = new List<string>(_scenes),
                Inputs = new List<string>(_inputs),
                InputMuted = new Dictionary<string, bool>(_inputMuted, StringComparer.OrdinalIgnoreCase),
                InputVolumePct = new Dictionary<string, int>(_inputVolumePct, StringComparer.OrdinalIgnoreCase),
                SceneSources = _sceneSources.ToDictionary(kv => kv.Key, kv => new List<string>(kv.Value), StringComparer.OrdinalIgnoreCase),
                SourceEnabled = new Dictionary<string, bool>(_sourceEnabled, StringComparer.OrdinalIgnoreCase)
            };
        }
    }

    public async Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken ct)
    {
        if (!_connected || _ws?.State != WebSocketState.Open)
        {
            return ActionExecutionResult.Fail("OBS is not connected. Enable WebSocket Server in OBS → Tools → WebSocket Server Settings.");
        }

        var cmd = action.GetParam("command").Trim().ToLowerInvariant();
        try
        {
            switch (cmd)
            {
                case "switch_scene":
                {
                    var scene = action.GetParam("sceneName").Trim();
                    if (string.IsNullOrWhiteSpace(scene))
                        return ActionExecutionResult.Fail("Scene name is required.");
                    await SendRequestAsync("SetCurrentProgramScene", new { sceneName = scene }, ct);
                    return ActionExecutionResult.Ok($"Scene → {scene}");
                }
                case "switch_scene_index":
                {
                    var idx = int.TryParse(action.GetParam("index", "0"), out var n) ? n : 0;
                    string? scene;
                    lock (_stateLock)
                    {
                        scene = (idx >= 0 && idx < _scenes.Count) ? _scenes[idx] : null;
                    }
                    if (string.IsNullOrWhiteSpace(scene))
                        return ActionExecutionResult.Fail($"No OBS scene at slot #{idx + 1}");
                    await SendRequestAsync("SetCurrentProgramScene", new { sceneName = scene }, ct);
                    return ActionExecutionResult.Ok($"Scene → {scene}");
                }
                case "toggle_source_index":
                {
                    var idx = int.TryParse(action.GetParam("index", "0"), out var n) ? n : 0;
                    string? sceneName;
                    string? sourceName = null;
                    lock (_stateLock)
                    {
                        sceneName = _currentScene;
                        if (!string.IsNullOrWhiteSpace(sceneName) &&
                            _sceneSources.TryGetValue(sceneName, out var list) &&
                            idx >= 0 && idx < list.Count)
                        {
                            sourceName = list[idx];
                        }
                    }
                    if (string.IsNullOrWhiteSpace(sceneName) || string.IsNullOrWhiteSpace(sourceName))
                        return ActionExecutionResult.Fail($"No source #{idx + 1} in current scene");

                    var idResp = await SendRequestAsync("GetSceneItemId", new { sceneName, sourceName }, ct);
                    var sceneItemId = idResp.GetProperty("sceneItemId").GetInt32();
                    var enabledResp = await SendRequestAsync("GetSceneItemEnabled", new { sceneName, sceneItemId }, ct);
                    var current = enabledResp.GetProperty("sceneItemEnabled").GetBoolean();
                    await SendRequestAsync("SetSceneItemEnabled", new { sceneName, sceneItemId, sceneItemEnabled = !current }, ct);
                    return ActionExecutionResult.Ok($"{sourceName}: {(!current ? "Shown" : "Hidden")}");
                }
                case "set_preview_scene":
                {
                    var scene = action.GetParam("sceneName").Trim();
                    if (string.IsNullOrWhiteSpace(scene))
                        return ActionExecutionResult.Fail("Scene name is required.");
                    await SendRequestAsync("SetCurrentPreviewScene", new { sceneName = scene }, ct);
                    return ActionExecutionResult.Ok($"Preview → {scene}");
                }
                case "toggle_studio_mode":
                {
                    bool next;
                    lock (_stateLock) { next = !_isStudioModeEnabled; }
                    await SendRequestAsync("SetStudioModeEnabled", new { studioModeEnabled = next }, ct);
                    return ActionExecutionResult.Ok(next ? "Studio Mode ON" : "Studio Mode OFF");
                }
                case "trigger_transition":
                {
                    await SendRequestAsync("TriggerStudioModeTransition", null, ct);
                    return ActionExecutionResult.Ok("Transitioned to Program");
                }
                case "toggle_stream":
                    await SendRequestAsync("ToggleStream", null, ct);
                    return ActionExecutionResult.Ok("Toggled Stream");
                case "start_stream":
                    await SendRequestAsync("StartStream", null, ct);
                    return ActionExecutionResult.Ok("Started Stream");
                case "stop_stream":
                    await SendRequestAsync("StopStream", null, ct);
                    return ActionExecutionResult.Ok("Stopped Stream");
                case "toggle_record":
                    await SendRequestAsync("ToggleRecord", null, ct);
                    return ActionExecutionResult.Ok("Toggled Recording");
                case "start_record":
                    await SendRequestAsync("StartRecord", null, ct);
                    return ActionExecutionResult.Ok("Started Recording");
                case "stop_record":
                    await SendRequestAsync("StopRecord", null, ct);
                    return ActionExecutionResult.Ok("Stopped Recording");
                case "toggle_record_pause":
                    await SendRequestAsync("ToggleRecordPause", null, ct);
                    return ActionExecutionResult.Ok("Toggled Recording Pause");
                case "split_record_file":
                    await SendRequestAsync("SplitRecordFile", null, ct);
                    return ActionExecutionResult.Ok("Split Recording File");
                case "toggle_virtual_cam":
                    await SendRequestAsync("ToggleVirtualCam", null, ct);
                    return ActionExecutionResult.Ok("Toggled Virtual Camera");
                case "toggle_replay":
                    await SendRequestAsync("ToggleReplayBuffer", null, ct);
                    return ActionExecutionResult.Ok("Toggled Replay Buffer");
                case "save_replay":
                    await SendRequestAsync("SaveReplayBuffer", null, ct);
                    return ActionExecutionResult.Ok("Saved Replay Clip");
                case "toggle_mute":
                {
                    var inputName = action.GetParam("inputName").Trim();
                    if (string.IsNullOrWhiteSpace(inputName))
                        return ActionExecutionResult.Fail("Input name is required.");
                    await SendRequestAsync("ToggleInputMute", new { inputName }, ct);
                    return ActionExecutionResult.Ok($"Toggled Mute: {inputName}");
                }
                case "volume_up":
                case "volume_down":
                case "volume_set":
                {
                    var inputName = action.GetParam("inputName").Trim();
                    if (string.IsNullOrWhiteSpace(inputName))
                        return ActionExecutionResult.Fail("Input name is required.");

                    var step = int.TryParse(action.GetParam("step", "10"), out var s) ? Math.Clamp(s, 1, 50) : 10;
                    var value = int.TryParse(action.GetParam("value", "75"), out var v) ? Math.Clamp(v, 0, 100) : 75;

                    var curResp = await SendRequestAsync("GetInputVolume", new { inputName }, ct);
                    var curMul = curResp.TryGetProperty("inputVolumeMul", out var mEl) ? mEl.GetDouble() : 1.0;
                    var curPct = MulToPercent(curMul);
                    var nextPct = cmd switch
                    {
                        "volume_up" => Math.Clamp(curPct + step, 0, 100),
                        "volume_down" => Math.Clamp(curPct - step, 0, 100),
                        _ => value
                    };
                    var nextMul = PercentToMul(nextPct);
                    await SendRequestAsync("SetInputVolume", new { inputName, inputVolumeMul = nextMul }, ct);
                    return ActionExecutionResult.Ok($"{inputName}: {nextPct}%");
                }
                case "toggle_source":
                {
                    var sceneName = action.GetParam("sceneName").Trim();
                    if (string.IsNullOrWhiteSpace(sceneName))
                    {
                        lock (_stateLock) { sceneName = _currentScene ?? string.Empty; }
                    }
                    var sourceName = action.GetParam("sourceName").Trim();
                    if (string.IsNullOrWhiteSpace(sceneName) || string.IsNullOrWhiteSpace(sourceName))
                        return ActionExecutionResult.Fail("Scene and source name are required.");

                    var idResp = await SendRequestAsync("GetSceneItemId", new { sceneName, sourceName }, ct);
                    var sceneItemId = idResp.GetProperty("sceneItemId").GetInt32();
                    var enabledResp = await SendRequestAsync("GetSceneItemEnabled", new { sceneName, sceneItemId }, ct);
                    var current = enabledResp.GetProperty("sceneItemEnabled").GetBoolean();
                    await SendRequestAsync("SetSceneItemEnabled", new { sceneName, sceneItemId, sceneItemEnabled = !current }, ct);
                    return ActionExecutionResult.Ok($"{sourceName}: {(!current ? "Shown" : "Hidden")}");
                }
                case "toggle_filter":
                {
                    var sourceName = action.GetParam("sourceName").Trim();
                    if (string.IsNullOrWhiteSpace(sourceName))
                    {
                        lock (_stateLock) { sourceName = _currentScene ?? string.Empty; }
                    }
                    var filterName = action.GetParam("filterName").Trim();
                    if (string.IsNullOrWhiteSpace(sourceName) || string.IsNullOrWhiteSpace(filterName))
                        return ActionExecutionResult.Fail("Source and filter name are required.");

                    var fResp = await SendRequestAsync("GetSourceFilter", new { sourceName, filterName }, ct);
                    var enabled = fResp.TryGetProperty("filterEnabled", out var fe) && fe.GetBoolean();
                    await SendRequestAsync("SetSourceFilterEnabled", new { sourceName, filterName, filterEnabled = !enabled }, ct);
                    return ActionExecutionResult.Ok($"Filter {filterName}: {(!enabled ? "ON" : "OFF")}");
                }
                case "save_screenshot":
                {
                    var sourceName = action.GetParam("sourceName").Trim();
                    if (string.IsNullOrWhiteSpace(sourceName))
                    {
                        lock (_stateLock) { sourceName = _currentScene ?? string.Empty; }
                    }
                    if (string.IsNullOrWhiteSpace(sourceName))
                        return ActionExecutionResult.Fail("No active scene/source to screenshot.");

                    var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                    var folder = Path.Combine(pictures, "PocketDeck_Snapshots");
                    Directory.CreateDirectory(folder);
                    var fileName = $"OBS_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                    var fullPath = Path.Combine(folder, fileName);

                    await SendRequestAsync("SaveSourceScreenshot", new
                    {
                        sourceName,
                        imageFormat = "png",
                        imageFilePath = fullPath
                    }, ct);
                    return ActionExecutionResult.Ok($"Saved {fileName}");
                }
                default:
                    return ActionExecutionResult.Fail($"Unknown OBS command: {cmd}");
            }
        }
        catch (Exception ex)
        {
            return ActionExecutionResult.Fail($"OBS error: {ex.Message}");
        }
    }

    private async Task RunLoopAsync(CancellationToken rootCt)
    {
        while (!rootCt.IsCancellationRequested)
        {
            var cfg = _configStore.GetObsSettings();
            if (!cfg.Enabled)
            {
                SetDisconnected("Disabled in settings");
                await DelaySafeAsync(2000, rootCt);
                continue;
            }

            using var connCts = CancellationTokenSource.CreateLinkedTokenSource(rootCt);
            _connectionCts = connCts;
            var ct = connCts.Token;

            using var ws = new ClientWebSocket();
            _ws = ws;

            try
            {
                var uri = new Uri($"ws://{cfg.Host}:{cfg.Port}");
                using var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                connectTimeout.CancelAfter(TimeSpan.FromSeconds(4));
                await ws.ConnectAsync(uri, connectTimeout.Token);

                var helloText = await ReceiveFullMessageAsync(ws, ct);
                if (helloText is null) throw new Exception("OBS closed connection during handshake.");

                using var helloDoc = JsonDocument.Parse(helloText);
                var helloData = helloDoc.RootElement.GetProperty("d");

                string? authToken = null;
                if (helloData.TryGetProperty("authentication", out var authEl) &&
                    authEl.ValueKind == JsonValueKind.Object)
                {
                    var challenge = authEl.GetProperty("challenge").GetString() ?? string.Empty;
                    var salt = authEl.GetProperty("salt").GetString() ?? string.Empty;
                    authToken = ComputeObsAuth(cfg.Password ?? string.Empty, salt, challenge);
                }

                // Subscribe to General(0), Scenes(2), Inputs(3), Outputs(6), SceneItems(7), Ui(10) + InputVolumeMeters excluded
                var subs = (1 << 0) | (1 << 2) | (1 << 3) | (1 << 6) | (1 << 7) | (1 << 10);
                var identifyData = new Dictionary<string, object>
                {
                    ["rpcVersion"] = 1,
                    ["eventSubscriptions"] = subs
                };
                if (authToken is not null)
                    identifyData["authentication"] = authToken;

                await SendRawJsonAsync(ws, new { op = 1, d = identifyData }, ct);

                var idText = await ReceiveFullMessageAsync(ws, ct);
                if (idText is null) throw new Exception("OBS rejected authentication (check password).");

                using (var idDoc = JsonDocument.Parse(idText))
                {
                    var op = idDoc.RootElement.GetProperty("op").GetInt32();
                    if (op != 2) throw new Exception($"Expected OBS Identified (op 2), got op {op}.");
                }

                lock (_stateLock)
                {
                    _connected = true;
                    _lastError = null;
                }
                NotifyStateChanged();

                _ = Task.Run(() => RefreshAllStateAsync(ct), ct);

                while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var msg = await ReceiveFullMessageAsync(ws, ct);
                    if (msg is null) break;
                    HandleIncomingMessage(msg);
                }
            }
            catch (OperationCanceledException) when (rootCt.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                SetDisconnected(ex.Message);
            }
            finally
            {
                FailAllPending();
                SetDisconnected(_lastError ?? "Disconnected");
                _ws = null;
            }

            await DelaySafeAsync(4000, rootCt);
        }
    }

    private async Task RefreshAllStateAsync(CancellationToken ct)
    {
        try
        {
            var sceneResp = await SendRequestAsync("GetSceneList", null, ct);
            var scenes = new List<string>();
            if (sceneResp.TryGetProperty("scenes", out var scArr) && scArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in scArr.EnumerateArray())
                {
                    if (item.TryGetProperty("sceneName", out var sn) && sn.GetString() is { } name)
                        scenes.Add(name);
                }
                scenes.Reverse();
            }
            var currentScene = sceneResp.TryGetProperty("currentProgramSceneName", out var cur) ? cur.GetString() : null;
            var previewScene = sceneResp.TryGetProperty("currentPreviewSceneName", out var prev) ? prev.GetString() : null;

            var streamResp = await SendRequestAsync("GetStreamStatus", null, ct);
            var isStreaming = streamResp.TryGetProperty("outputActive", out var st) && st.GetBoolean();

            var recResp = await SendRequestAsync("GetRecordStatus", null, ct);
            var isRecording = recResp.TryGetProperty("outputActive", out var rc) && rc.GetBoolean();
            var isRecPaused = recResp.TryGetProperty("outputPaused", out var rcp) && rcp.GetBoolean();

            var isReplay = false;
            try
            {
                var repResp = await SendRequestAsync("GetReplayBufferStatus", null, ct);
                isReplay = repResp.TryGetProperty("outputActive", out var rp) && rp.GetBoolean();
            }
            catch { }

            var isVcam = false;
            try
            {
                var vcResp = await SendRequestAsync("GetVirtualCamStatus", null, ct);
                isVcam = vcResp.TryGetProperty("outputActive", out var vc) && vc.GetBoolean();
            }
            catch { }

            var isStudio = false;
            try
            {
                var smResp = await SendRequestAsync("GetStudioModeEnabled", null, ct);
                isStudio = smResp.TryGetProperty("studioModeEnabled", out var sm) && sm.GetBoolean();
            }
            catch { }

            // Fetch inputs, mute states & volume levels
            var inputResp = await SendRequestAsync("GetInputList", null, ct);
            var inputs = new List<string>();
            var muteMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var volMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (inputResp.TryGetProperty("inputs", out var inArr) && inArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in inArr.EnumerateArray())
                {
                    if (item.TryGetProperty("inputName", out var inName) && inName.GetString() is { } name)
                    {
                        inputs.Add(name);
                        try
                        {
                            var mResp = await SendRequestAsync("GetInputMute", new { inputName = name }, ct);
                            if (mResp.TryGetProperty("inputMuted", out var muted))
                                muteMap[name] = muted.GetBoolean();
                        }
                        catch { }
                        try
                        {
                            var vResp = await SendRequestAsync("GetInputVolume", new { inputName = name }, ct);
                            if (vResp.TryGetProperty("inputVolumeMul", out var mul))
                                volMap[name] = MulToPercent(mul.GetDouble());
                        }
                        catch { }
                    }
                }
            }

            // Fetch scene items & enabled state per scene
            var sceneSources = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var sourceEnabled = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var itemIdMap = new Dictionary<string, Dictionary<int, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var sc in scenes)
            {
                try
                {
                    var itemsResp = await SendRequestAsync("GetSceneItemList", new { sceneName = sc }, ct);
                    var list = new List<string>();
                    var idMap = new Dictionary<int, string>();
                    if (itemsResp.TryGetProperty("sceneItems", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in arr.EnumerateArray())
                        {
                            var srcName = el.TryGetProperty("sourceName", out var sEl) ? sEl.GetString() : null;
                            var itemId = el.TryGetProperty("sceneItemId", out var iEl) ? iEl.GetInt32() : -1;
                            var enabled = el.TryGetProperty("sceneItemEnabled", out var eEl) && eEl.GetBoolean();
                            if (!string.IsNullOrWhiteSpace(srcName))
                            {
                                list.Add(srcName);
                                sourceEnabled[$"{sc}::{srcName}"] = enabled;
                                if (itemId >= 0) idMap[itemId] = srcName;
                            }
                        }
                    }
                    sceneSources[sc] = list;
                    itemIdMap[sc] = idMap;
                }
                catch { }
            }

            lock (_stateLock)
            {
                _scenes = scenes;
                _currentScene = currentScene;
                _currentPreviewScene = previewScene;
                _isStreaming = isStreaming;
                _isRecording = isRecording;
                _isRecordingPaused = isRecPaused;
                _isReplayBufferActive = isReplay;
                _isVirtualCamActive = isVcam;
                _isStudioModeEnabled = isStudio;
                _inputs = inputs;
                _inputMuted = muteMap;
                _inputVolumePct = volMap;
                _sceneSources = sceneSources;
                _sourceEnabled = sourceEnabled;
                _sceneItemIdMap = itemIdMap;
            }
            NotifyStateChanged();
        }
        catch { }
    }

    private void HandleIncomingMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("op", out var opEl)) return;
            var op = opEl.GetInt32();

            if (op == 7) // RequestResponse
            {
                var d = root.GetProperty("d");
                var reqId = d.GetProperty("requestId").GetString() ?? string.Empty;
                if (_pending.TryRemove(reqId, out var tcs))
                {
                    var status = d.GetProperty("requestStatus");
                    var ok = status.GetProperty("result").GetBoolean();
                    if (ok)
                    {
                        var data = d.TryGetProperty("responseData", out var rd) ? rd.Clone() : default;
                        tcs.TrySetResult(data);
                    }
                    else
                    {
                        var comment = status.TryGetProperty("comment", out var c) ? c.GetString() : "OBS request failed";
                        tcs.TrySetException(new Exception(comment ?? "OBS request failed"));
                    }
                }
            }
            else if (op == 5) // Event
            {
                var d = root.GetProperty("d");
                var eventType = d.GetProperty("eventType").GetString() ?? string.Empty;
                var hasData = d.TryGetProperty("eventData", out var eventData);
                var changed = false;

                string? changedSceneName = null;
                lock (_stateLock)
                {
                    switch (eventType)
                    {
                        case "CurrentProgramSceneChanged" when hasData:
                            _currentScene = eventData.GetProperty("sceneName").GetString();
                            changedSceneName = _currentScene;
                            changed = true;
                            break;
                        case "CurrentPreviewSceneChanged" when hasData:
                            _currentPreviewScene = eventData.GetProperty("sceneName").GetString();
                            changed = true;
                            break;
                        case "StudioModeStateChanged" when hasData:
                            _isStudioModeEnabled = eventData.GetProperty("studioModeEnabled").GetBoolean();
                            changed = true;
                            break;
                        case "StreamStateChanged" when hasData:
                            _isStreaming = eventData.GetProperty("outputActive").GetBoolean();
                            changed = true;
                            break;
                        case "RecordStateChanged" when hasData:
                            _isRecording = eventData.GetProperty("outputActive").GetBoolean();
                            var stateStr = eventData.TryGetProperty("outputState", out var os) ? os.GetString() : null;
                            if (stateStr == "OBS_WEBSOCKET_OUTPUT_PAUSED") _isRecordingPaused = true;
                            else if (stateStr is "OBS_WEBSOCKET_OUTPUT_RESUMED" or "OBS_WEBSOCKET_OUTPUT_STOPPED" or "OBS_WEBSOCKET_OUTPUT_STARTED")
                                _isRecordingPaused = false;
                            changed = true;
                            break;
                        case "ReplayBufferStateChanged" when hasData:
                            _isReplayBufferActive = eventData.GetProperty("outputActive").GetBoolean();
                            changed = true;
                            break;
                        case "VirtualcamStateChanged" when hasData:
                            _isVirtualCamActive = eventData.GetProperty("outputActive").GetBoolean();
                            changed = true;
                            break;
                        case "InputMuteStateChanged" when hasData:
                        {
                            var inputName = eventData.GetProperty("inputName").GetString();
                            var muted = eventData.GetProperty("inputMuted").GetBoolean();
                            if (!string.IsNullOrWhiteSpace(inputName))
                            {
                                _inputMuted[inputName] = muted;
                                changed = true;
                            }
                            break;
                        }
                        case "InputVolumeChanged" when hasData:
                        {
                            var inputName = eventData.GetProperty("inputName").GetString();
                            if (!string.IsNullOrWhiteSpace(inputName) && eventData.TryGetProperty("inputVolumeMul", out var mul))
                            {
                                _inputVolumePct[inputName] = MulToPercent(mul.GetDouble());
                                changed = true;
                            }
                            break;
                        }
                        case "SceneItemEnableStateChanged" when hasData:
                        {
                            var sc = eventData.GetProperty("sceneName").GetString();
                            var itemId = eventData.GetProperty("sceneItemId").GetInt32();
                            var enabled = eventData.GetProperty("sceneItemEnabled").GetBoolean();
                            if (!string.IsNullOrWhiteSpace(sc) &&
                                _sceneItemIdMap.TryGetValue(sc, out var map) &&
                                map.TryGetValue(itemId, out var srcName))
                            {
                                _sourceEnabled[$"{sc}::{srcName}"] = enabled;
                                changed = true;
                            }
                            break;
                        }
                        case "SceneListChanged":
                        case "SceneItemCreated":
                        case "SceneItemRemoved":
                        case "InputCreated":
                        case "InputRemoved":
                            _ = Task.Run(() => RefreshAllStateAsync(_connectionCts?.Token ?? CancellationToken.None));
                            break;
                    }
                }

                if (changed) NotifyStateChanged();
                if (!string.IsNullOrWhiteSpace(changedSceneName))
                {
                    try { ProgramSceneChanged?.Invoke(changedSceneName); } catch { }
                }
            }
        }
        catch { }
    }

    private static int MulToPercent(double mul)
        => (int)Math.Round(Math.Clamp(Math.Pow(Math.Max(0.0, mul), 1.0 / 3.0), 0.0, 1.0) * 100.0);

    private static double PercentToMul(int pct)
        => Math.Pow(Math.Clamp(pct, 0, 100) / 100.0, 3.0);

    private async Task<JsonElement> SendRequestAsync(string requestType, object? requestData, CancellationToken ct)
    {
        var ws = _ws;
        if (ws is null || ws.State != WebSocketState.Open)
            throw new InvalidOperationException("OBS WebSocket is not open.");

        var requestId = Guid.NewGuid().ToString("N");
        var tcs = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[requestId] = tcs;

        var payload = requestData is null
            ? (object)new { op = 6, d = new { requestType, requestId } }
            : new { op = 6, d = new { requestType, requestId, requestData } };

        try
        {
            await SendRawJsonAsync(ws, payload, ct);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
            using var reg = timeoutCts.Token.Register(() => tcs.TrySetCanceled());
            return await tcs.Task;
        }
        finally
        {
            _pending.TryRemove(requestId, out _);
        }
    }

    private async Task SendRawJsonAsync(ClientWebSocket ws, object payload, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        var bytes = Encoding.UTF8.GetBytes(json);
        await _sendLock.WaitAsync(ct);
        try
        {
            await ws.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private static async Task<string?> ReceiveFullMessageAsync(ClientWebSocket ws, CancellationToken ct)
    {
        var buffer = new byte[8192];
        using var ms = new MemoryStream();
        while (true)
        {
            var result = await ws.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close) return null;
            ms.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
                return Encoding.UTF8.GetString(ms.ToArray());
        }
    }

    private static string ComputeObsAuth(string password, string salt, string challenge)
    {
        var secretHash = SHA256.HashData(Encoding.UTF8.GetBytes(password + salt));
        var secretBase64 = Convert.ToBase64String(secretHash);
        var authHash = SHA256.HashData(Encoding.UTF8.GetBytes(secretBase64 + challenge));
        return Convert.ToBase64String(authHash);
    }

    private void SetDisconnected(string? reason)
    {
        bool wasConnected;
        lock (_stateLock)
        {
            wasConnected = _connected;
            _connected = false;
            _lastError = reason;
            _isStreaming = false;
            _isRecording = false;
            _isRecordingPaused = false;
            _isReplayBufferActive = false;
            _isVirtualCamActive = false;
            _isStudioModeEnabled = false;
        }
        if (wasConnected) NotifyStateChanged();
    }

    private void FailAllPending()
    {
        foreach (var kv in _pending)
        {
            if (_pending.TryRemove(kv.Key, out var tcs))
                tcs.TrySetException(new Exception("OBS disconnected"));
        }
    }

    private void NotifyStateChanged()
    {
        try { StateChanged?.Invoke(); } catch { }
    }

    private static async Task DelaySafeAsync(int ms, CancellationToken ct)
    {
        try { await Task.Delay(ms, ct); } catch (OperationCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _rootCts.Cancel();
        try { _connectionCts?.Cancel(); } catch { }
        if (_loopTask is not null)
        {
            try { await _loopTask.WaitAsync(TimeSpan.FromSeconds(2)); } catch { }
        }
        _rootCts.Dispose();
    }
}
