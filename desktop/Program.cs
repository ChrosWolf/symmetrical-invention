using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using PocketDeck.Desktop.Models;
using PocketDeck.Desktop.Services;

namespace PocketDeck.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var headless = args.Any(a => a.Equals("--headless", StringComparison.OrdinalIgnoreCase));

        var configStore = new ConfigStore();
        var port = configStore.GetPort();

        // Prevent duplicate tray instances (allow separate headless test instances via POCKETDECK_DATA_DIR)
        bool createdNew = true;
        using var singleInstanceMutex = !headless
            ? new Mutex(true, $"Local\\PocketDeck_Desktop_Port_{port}", out createdNew)
            : null;

        if (!headless && singleInstanceMutex is not null && !createdNew)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = $"http://127.0.0.1:{port}", UseShellExecute = true });
            }
            catch { }
            return;
        }

        var hotkeys = new HotkeyService();
        var audio = new AudioMixerService();
        var obs = new ObsClientService(configStore);
        var proc = new ProcessWebhookService();
        var executor = new ActionExecutor(hotkeys, audio, obs, proc);
        var wsHub = new WebSocketHub(configStore, executor, obs);

        obs.Start();
        wsHub.StartBackgroundPoller();

        var webApp = BuildWebServer(args, port, configStore, audio, obs, executor, wsHub);
        webApp.StartAsync().GetAwaiter().GetResult();

        if (headless)
        {
            Console.WriteLine($"PocketDeck running headless on http://127.0.0.1:{port}");
            var stopEvent = new ManualResetEventSlim(false);
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                stopEvent.Set();
            };
            stopEvent.Wait();
        }
        else
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new TrayApplicationContext(port, obs, webApp, wsHub));
        }

        webApp.StopAsync().GetAwaiter().GetResult();
        wsHub.DisposeAsync().AsTask().GetAwaiter().GetResult();
        obs.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private static WebApplication BuildWebServer(
        string[] args,
        int port,
        ConfigStore configStore,
        AudioMixerService audio,
        ObsClientService obs,
        ActionExecutor executor,
        WebSocketHub wsHub)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
            WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
        });

        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

        builder.Services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            o.SerializerOptions.PropertyNameCaseInsensitive = true;
        });

        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });

        // Auth guard for API and WS endpoints: localhost is trusted; LAN clients must present token (constant-time)
        bool IsAuthorized(HttpContext ctx)
        {
            if (NetworkHelper.IsLoopback(ctx.Connection.RemoteIpAddress))
                return true;

            var expected = configStore.GetAuthToken();
            var queryToken = ctx.Request.Query["token"].FirstOrDefault();
            var headerToken = ctx.Request.Headers["X-PocketDeck-Token"].FirstOrDefault();
            var provided = !string.IsNullOrWhiteSpace(headerToken) ? headerToken : queryToken;
            if (string.IsNullOrWhiteSpace(provided) || string.IsNullOrWhiteSpace(expected))
                return false;

            var a = Encoding.UTF8.GetBytes(provided.Trim());
            var b = Encoding.UTF8.GetBytes(expected);
            return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
        }

        app.UseDefaultFiles();
        app.UseStaticFiles();

        // Health / Ping
        app.MapGet("/api/health", () => Results.Ok(new
        {
            status = "ok",
            app = "PocketDeck",
            deviceName = configStore.GetSnapshot().DeviceName,
            port
        }));

        // Full config for desktop configurator (OBS password masked)
        app.MapGet("/api/config", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var snap = configStore.GetSnapshot();
            var states = executor.ComputeLiveStates(snap.Deck);
            return Results.Ok(new
            {
                port = snap.Port,
                deviceName = snap.DeviceName,
                deck = snap.Deck,
                states,
                obs = new
                {
                    enabled = snap.Obs.Enabled,
                    host = snap.Obs.Host,
                    port = snap.Obs.Port,
                    hasPassword = !string.IsNullOrEmpty(snap.Obs.Password)
                },
                obsStatus = obs.GetStatus(),
                startupEnabled = StartupHelper.IsEnabled()
            });
        });

        // Save deck & push live to all connected phones
        app.MapPut("/api/deck", async (HttpContext ctx, DeckConfig deck) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            await configStore.SaveDeckAsync(deck);
            await wsHub.BroadcastDeckSyncAsync();
            return Results.Ok(new { saved = true, deck = configStore.GetDeckSnapshot() });
        });

        // Test-fire any action from the configurator
        app.MapPost("/api/actions/test", async (HttpContext ctx, ActionConfig action, CancellationToken ct) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var res = await executor.ExecuteAsync(action, ct);
            _ = wsHub.BroadcastStatesAsync(force: true);
            return Results.Ok(res);
        });

        // Pairing info + candidate LAN IPs + connected devices
        app.MapGet("/api/pairing", (HttpContext ctx, string? host) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var snap = configStore.GetSnapshot();
            var (primary, all) = NetworkHelper.GetLanIpv4Addresses();
            var selectedHost = !string.IsNullOrWhiteSpace(host) && all.Contains(host) ? host : primary;
            var qrPayload = NetworkHelper.BuildQrPayload(snap.DeviceName, selectedHost, snap.Port, snap.AuthToken);

            return Results.Ok(new PairingInfoDto
            {
                V = 1,
                Name = snap.DeviceName,
                Host = selectedHost,
                CandidateHosts = all,
                Port = snap.Port,
                Token = snap.AuthToken,
                QrPayload = qrPayload,
                ConnectedClients = wsHub.GetConnectedClients()
            });
        });

        app.MapGet("/api/pairing/qr.png", (HttpContext ctx, string? host) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var snap = configStore.GetSnapshot();
            var (primary, all) = NetworkHelper.GetLanIpv4Addresses();
            var selectedHost = !string.IsNullOrWhiteSpace(host) && all.Contains(host) ? host : primary;
            var payload = NetworkHelper.BuildQrPayload(snap.DeviceName, selectedHost, snap.Port, snap.AuthToken);
            var bytes = NetworkHelper.GenerateQrPng(payload);
            return Results.File(bytes, "image/png");
        });

        app.MapPost("/api/pairing/rotate-token", async (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var token = await configStore.RotateAuthTokenAsync();
            return Results.Ok(new { token });
        });

        // Windows WASAPI audio sessions & devices across all active tracks
        app.MapGet("/api/audio/sessions", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var snap = audio.GetSnapshot();
            return Results.Ok(new
            {
                master = snap.Master is { } m ? new { volume = m.Volume, muted = m.Muted } : null,
                defaultMic = snap.DefaultMic is { } dm ? new { volume = dm.Volume, muted = dm.Muted } : null,
                devices = snap.Devices,
                sessions = snap.Sessions
            });
        });

        // OBS status & settings
        app.MapGet("/api/obs/status", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            return Results.Ok(obs.GetStatus());
        });

        app.MapPut("/api/obs/settings", async (HttpContext ctx, ObsSettings settings) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            await configStore.SaveObsSettingsAsync(settings);
            obs.TriggerReconnect();
            return Results.Ok(new { saved = true });
        });

        app.MapPost("/api/obs/reconnect", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            obs.TriggerReconnect();
            return Results.Ok(new { reconnecting = true });
        });

        // Custom icon upload & fetch
        app.MapPost("/api/icons", async (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            if (!ctx.Request.HasFormContentType) return Results.BadRequest(new { error = "Expected multipart/form-data" });
            var form = await ctx.Request.ReadFormAsync();
            var file = form.Files.FirstOrDefault();
            if (file is null || file.Length == 0) return Results.BadRequest(new { error = "No file uploaded" });
            if (file.Length > 2 * 1024 * 1024) return Results.BadRequest(new { error = "Icon exceeds 2 MB limit" });

            try
            {
                await using var stream = file.OpenReadStream();
                var (id, url) = await configStore.SaveIconAsync(stream, file.FileName);
                return Results.Ok(new { id, url });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Icons are fetched by Android Coil client (auth via query token or header or loopback)
        app.MapGet("/api/icons/{id}", (HttpContext ctx, string id) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var icon = configStore.TryGetIconPath(id);
            if (icon is null) return Results.NotFound();
            return Results.File(icon.Value.FullPath, icon.Value.ContentType);
        });

        // Windows startup toggle
        app.MapGet("/api/settings/startup", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            return Results.Ok(new { enabled = StartupHelper.IsEnabled() });
        });

        app.MapPut("/api/settings/startup", (HttpContext ctx, StartupToggleDto body) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            StartupHelper.SetEnabled(body.Enabled);
            return Results.Ok(new { enabled = StartupHelper.IsEnabled() });
        });

        // WebSocket endpoint for Android phones & live configurator updates
        app.Map("/ws", async (HttpContext ctx) =>
        {
            if (!ctx.WebSockets.IsWebSocketRequest)
            {
                ctx.Response.StatusCode = 400;
                return;
            }
            if (!IsAuthorized(ctx))
            {
                ctx.Response.StatusCode = 401;
                return;
            }

            var clientType = ctx.Request.Query["client"].FirstOrDefault() ?? "android";
            var deviceName = ctx.Request.Query["device"].FirstOrDefault() ?? "Android Phone";
            var remoteIp = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            await wsHub.HandleSocketAsync(ws, clientType, deviceName, remoteIp, ctx.RequestAborted);
        });

        return app;
    }

    private sealed record StartupToggleDto(bool Enabled);

    private sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly int _port;
        private readonly ObsClientService _obs;
        private readonly NotifyIcon _trayIcon;
        private readonly ToolStripMenuItem _startupItem;

        public TrayApplicationContext(int port, ObsClientService obs, WebApplication webApp, WebSocketHub wsHub)
        {
            _port = port;
            _obs = obs;

            _startupItem = new ToolStripMenuItem("Start with Windows")
            {
                Checked = StartupHelper.IsEnabled(),
                CheckOnClick = true
            };
            _startupItem.Click += (_, _) =>
            {
                try { StartupHelper.SetEnabled(_startupItem.Checked); }
                catch { _startupItem.Checked = StartupHelper.IsEnabled(); }
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Open Configurator", null, (_, _) => OpenBrowser($"http://127.0.0.1:{_port}"));
            menu.Items.Add("Pair Phone (QR Code)", null, (_, _) => OpenBrowser($"http://127.0.0.1:{_port}/#pair"));
            menu.Items.Add("Reconnect OBS Studio", null, (_, _) => _obs.TriggerReconnect());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_startupItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit PocketDeck", null, (_, _) => ExitThread());

            _trayIcon = new NotifyIcon
            {
                Icon = CreateDeckIcon(),
                Text = $"PocketDeck Companion (Port {_port})",
                ContextMenuStrip = menu,
                Visible = true
            };
            _trayIcon.DoubleClick += (_, _) => OpenBrowser($"http://127.0.0.1:{_port}");

            // Open configurator automatically on first launch so user immediately sees it
            OpenBrowser($"http://127.0.0.1:{_port}");
        }

        private static void OpenBrowser(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch { }
        }

        private static Icon CreateDeckIcon()
        {
            using var bmp = new Bitmap(32, 32);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bgBrush = new SolidBrush(Color.FromArgb(20, 24, 32));
            using var borderPen = new Pen(Color.FromArgb(59, 130, 246), 1.8f);
            g.FillRectangle(bgBrush, 2, 2, 28, 28);
            g.DrawRectangle(borderPen, 2, 2, 28, 28);

            var colors = new[]
            {
                Color.FromArgb(59, 130, 246),
                Color.FromArgb(16, 185, 129),
                Color.FromArgb(139, 92, 246),
                Color.FromArgb(239, 68, 68),
                Color.FromArgb(245, 158, 11),
                Color.FromArgb(6, 182, 212)
            };

            var idx = 0;
            for (var r = 0; r < 2; r++)
            {
                for (var c = 0; c < 3; c++)
                {
                    using var keyBrush = new SolidBrush(colors[idx++]);
                    g.FillRectangle(keyBrush, 5 + c * 8, 7 + r * 10, 6, 7);
                }
            }

            var hIcon = bmp.GetHicon();
            try
            {
                using var temp = Icon.FromHandle(hIcon);
                return (Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        protected override void ExitThreadCore()
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            base.ExitThreadCore();
        }
    }
}
