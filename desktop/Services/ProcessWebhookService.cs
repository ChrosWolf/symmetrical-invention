using System.Diagnostics;
using System.Text;
using System.Text.Json;
using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

public sealed class ProcessWebhookService
{
    private readonly HttpClient _http = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    public ActionExecutionResult Launch(ActionConfig action)
    {
        var target = action.GetParam("target").Trim();
        if (string.IsNullOrWhiteSpace(target))
            return ActionExecutionResult.Fail("Launch target is empty.");

        var args = action.GetParam("args");
        var workingDir = action.GetParam("workingDir");

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = target,
                Arguments = args,
                UseShellExecute = true
            };
            if (!string.IsNullOrWhiteSpace(workingDir) && Directory.Exists(workingDir))
            {
                psi.WorkingDirectory = workingDir;
            }
            Process.Start(psi);
            return ActionExecutionResult.Ok($"Launched {target}");
        }
        catch (Exception ex)
        {
            return ActionExecutionResult.Fail($"Failed to launch '{target}': {ex.Message}");
        }
    }

    public ActionExecutionResult RunScript(ActionConfig action)
    {
        var shell = action.GetParam("shell", "powershell").Trim().ToLowerInvariant();
        var command = action.GetParam("command").Trim();
        var workingDir = action.GetParam("workingDir").Trim();
        var hidden = !action.GetParam("hidden", "true").Equals("false", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(command))
            return ActionExecutionResult.Fail("Script command is empty.");

        try
        {
            ProcessStartInfo psi;
            switch (shell)
            {
                case "powershell":
                    var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
                    psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encoded}",
                        UseShellExecute = !hidden,
                        CreateNoWindow = hidden,
                        WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
                    };
                    break;
                case "cmd":
                    psi = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = hidden ? $"/c {command}" : $"/k {command}",
                        UseShellExecute = !hidden,
                        CreateNoWindow = hidden,
                        WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
                    };
                    break;
                case "exe":
                    psi = new ProcessStartInfo
                    {
                        FileName = command,
                        Arguments = action.GetParam("args"),
                        UseShellExecute = !hidden,
                        CreateNoWindow = hidden,
                        WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
                    };
                    break;
                default:
                    return ActionExecutionResult.Fail($"Unknown shell: {shell}");
            }

            if (!string.IsNullOrWhiteSpace(workingDir) && Directory.Exists(workingDir))
            {
                psi.WorkingDirectory = workingDir;
            }

            Process.Start(psi);
            return ActionExecutionResult.Ok($"Started {shell} script");
        }
        catch (Exception ex)
        {
            return ActionExecutionResult.Fail($"Script error: {ex.Message}");
        }
    }

    public async Task<ActionExecutionResult> SendWebhookAsync(ActionConfig action, CancellationToken ct)
    {
        var url = action.GetParam("url").Trim();
        var methodStr = action.GetParam("method", "POST").Trim().ToUpperInvariant();
        var headersJson = action.GetParam("headers").Trim();
        var body = action.GetParam("body");

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return ActionExecutionResult.Fail("Webhook URL must be a valid http(s) URL.");
        }

        try
        {
            using var req = new HttpRequestMessage(new HttpMethod(methodStr), uri);

            if (!string.IsNullOrWhiteSpace(headersJson))
            {
                var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(headersJson);
                if (headers is not null)
                {
                    foreach (var kv in headers)
                    {
                        req.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
                    }
                }
            }

            if (methodStr is "POST" or "PUT" or "PATCH" && !string.IsNullOrEmpty(body))
            {
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }

            using var resp = await _http.SendAsync(req, ct);
            var code = (int)resp.StatusCode;
            return resp.IsSuccessStatusCode
                ? ActionExecutionResult.Ok($"HTTP {code} {resp.ReasonPhrase}")
                : ActionExecutionResult.Fail($"HTTP {code} {resp.ReasonPhrase}");
        }
        catch (Exception ex)
        {
            return ActionExecutionResult.Fail($"Webhook failed: {ex.Message}");
        }
    }
}
