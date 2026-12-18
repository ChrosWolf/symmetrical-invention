using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

public sealed class WebSocketHub : IAsyncDisposable
{
    private sealed class ClientConnection
    {
        public required string Id { get; init; }
        public required WebSocket Socket { get; init; }
        public required ConnectedClientInfo Info { get; init; }
        public SemaphoreSlim SendLock { get; } = new(1, 1);
    }

    private readonly ConfigStore _configStore;
    private readonly ActionExecutor _executor;
    private readonly ObsClientService _obs;
    private readonly ConcurrentDictionary<string, ClientConnection> _clients = new();
    private readonly CancellationTokenSource _pollerCts = new();
    private Task? _pollerTask;
    private string _lastStateJson = string.Empty;

    public WebSocketHub(ConfigStore configStore, ActionExecutor executor, ObsClientService obs)
    {
        _configStore = configStore;
        _executor = executor;
        _obs = obs;
        _obs.StateChanged += () => _ = BroadcastStatesAsync(force: true);
        _obs.ProgramSceneChanged += sceneName => _ = HandleObsSceneAutoSwitchAsync(sceneName);
    }

    public void StartBackgroundPoller()
    {
        if (_pollerTask is not null) return;
        _pollerTask = Task.Run(async () =>
        {
            while (!_pollerCts.IsCancellationRequested)
            {
                try
                {
                    if (!_clients.IsEmpty)
                    {
                        await BroadcastStatesAsync(force: false);
                    }
                    await Task.Delay(1500, _pollerCts.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    await Task.Delay(2000);
                }
            }
        });
    }

    public List<ConnectedClientInfo> GetConnectedClients()
        => _clients.Values.Select(c => c.Info).OrderBy(c => c.ConnectedAt).ToList();

    public async Task HandleSocketAsync(WebSocket socket, string clientType, string deviceName, string remoteIp, CancellationToken ct)
    {
        var id = Guid.NewGuid().ToString("N")[..10];
        var conn = new ClientConnection
        {
            Id = id,
            Socket = socket,
            Info = new ConnectedClientInfo
            {
                Id = id,
                ClientType = string.IsNullOrWhiteSpace(clientType) ? "android" : clientType,
                DeviceName = string.IsNullOrWhiteSpace(deviceName) ? "Unknown Device" : deviceName,
                RemoteIp = remoteIp,
                ConnectedAt = DateTimeOffset.UtcNow
            }
        };

        _clients[id] = conn;
        try
        {
            await SendDeckSyncAsync(conn, ct);
            await ReceiveLoopAsync(conn, ct);
        }
        finally
        {
            _clients.TryRemove(id, out _);
            if (socket.State == WebSocketState.Open)
            {
                try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None); } catch { }
            }
        }
    }

    public async Task BroadcastDeckSyncAsync()
    {
        var deck = _configStore.GetDeckSnapshot();
        var states = _executor.ComputeLiveStates(deck);
        var obsStatus = _obs.GetStatus();
        var payload = JsonSerializer.Serialize(new
        {
            type = "deck_sync",
            deck,
            states,
            obsConnected = obsStatus.Connected
        }, ConfigStore.JsonOptions);

        await BroadcastRawAsync(payload);
    }

    public async Task BroadcastStatesAsync(bool force = false)
    {
        var deck = _configStore.GetDeckSnapshot();
        var states = _executor.ComputeLiveStates(deck);
        var obsStatus = _obs.GetStatus();
        var payload = JsonSerializer.Serialize(new
        {
            type = "states_update",
            states,
            obsConnected = obsStatus.Connected
        }, ConfigStore.JsonOptions);

        if (!force && payload == _lastStateJson) return;
        _lastStateJson = payload;
        await BroadcastRawAsync(payload);
    }

    private async Task HandleObsSceneAutoSwitchAsync(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || _clients.IsEmpty) return;
        var deck = _configStore.GetDeckSnapshot();
        var activeProfile = deck.Profiles.FirstOrDefault(p => p.Id == deck.ActiveProfileId) ?? deck.Profiles.FirstOrDefault();
        if (activeProfile is null) return;

        var matchingPage = activeProfile.Pages.FirstOrDefault(pg =>
            !string.IsNullOrWhiteSpace(pg.LinkedObsScene) &&
            string.Equals(pg.LinkedObsScene.Trim(), sceneName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (matchingPage is null) return;

        var payload = JsonSerializer.Serialize(new
        {
            type = "navigate_page",
            profileId = activeProfile.Id,
            pageId = matchingPage.Id,
            reason = $"obs_scene:{sceneName}"
        }, ConfigStore.JsonOptions);

        await BroadcastRawAsync(payload);
    }

    private async Task SendDeckSyncAsync(ClientConnection conn, CancellationToken ct)
    {
        var deck = _configStore.GetDeckSnapshot();
        var states = _executor.ComputeLiveStates(deck);
        var obsStatus = _obs.GetStatus();
        var payload = JsonSerializer.Serialize(new
        {
            type = "deck_sync",
            deck,
            states,
            obsConnected = obsStatus.Connected
        }, ConfigStore.JsonOptions);

        await SendRawAsync(conn, payload, ct);
    }

    private async Task ReceiveLoopAsync(ClientConnection conn, CancellationToken ct)
    {
        var buffer = new byte[8192];
        while (conn.Socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await conn.Socket.ReceiveAsync(buffer, ct);
                if (result.MessageType == WebSocketMessageType.Close) return;
                ms.Write(buffer, 0, result.Count);
            } while (!result.EndOfMessage);

            var text = Encoding.UTF8.GetString(ms.ToArray());
            await HandleClientMessageAsync(conn, text, ct);
        }
    }

    private async Task HandleClientMessageAsync(ClientConnection conn, string json, CancellationToken ct)
    {
        ClientWsMessage? msg;
        try
        {
            msg = JsonSerializer.Deserialize<ClientWsMessage>(json, ConfigStore.JsonOptions);
        }
        catch
        {
            return;
        }
        if (msg is null) return;

        switch (msg.Type.ToLowerInvariant())
        {
            case "ping":
            {
                var pong = JsonSerializer.Serialize(new { type = "pong", ts = msg.Ts ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }, ConfigStore.JsonOptions);
                await SendRawAsync(conn, pong, ct);
                break;
            }
            case "request_sync":
            {
                await SendDeckSyncAsync(conn, ct);
                break;
            }
            case "key_press":
            {
                if (string.IsNullOrWhiteSpace(msg.ButtonId)) return;
                var button = _configStore.FindButton(msg.ButtonId, msg.ProfileId, msg.PageId);
                ActionExecutionResult result;
                if (button is null)
                {
                    result = ActionExecutionResult.Fail("Button not found");
                }
                else
                {
                    result = await _executor.ExecuteAsync(button.Action, ct);
                }

                var reply = JsonSerializer.Serialize(new
                {
                    type = "action_result",
                    buttonId = msg.ButtonId,
                    success = result.Success,
                    message = result.Message
                }, ConfigStore.JsonOptions);

                await SendRawAsync(conn, reply, ct);
                _ = BroadcastStatesAsync(force: true);
                break;
            }
        }
    }

    private async Task BroadcastRawAsync(string payload)
    {
        var tasks = _clients.Values.Select(c => SendRawAsync(c, payload, CancellationToken.None));
        await Task.WhenAll(tasks);
    }

    private static async Task SendRawAsync(ClientConnection conn, string payload, CancellationToken ct)
    {
        if (conn.Socket.State != WebSocketState.Open) return;
        var bytes = Encoding.UTF8.GetBytes(payload);
        await conn.SendLock.WaitAsync(ct);
        try
        {
            if (conn.Socket.State == WebSocketState.Open)
            {
                await conn.Socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
            }
        }
        catch
        {
            // Client dropped mid-send
        }
        finally
        {
            conn.SendLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _pollerCts.Cancel();
        if (_pollerTask is not null)
        {
            try { await _pollerTask.WaitAsync(TimeSpan.FromSeconds(2)); } catch { }
        }
        _pollerCts.Dispose();
    }
}
