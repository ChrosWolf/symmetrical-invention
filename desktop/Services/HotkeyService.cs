using System.Runtime.InteropServices;
using System.Text.Json;
using PocketDeck.Desktop.Models;

namespace PocketDeck.Desktop.Services;

public sealed class HotkeyService
{
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_UNICODE = 0x0004;

    private static readonly Dictionary<string, ushort> KeyMap = new(StringComparer.OrdinalIgnoreCase)
    {
        // Modifiers
        ["ctrl"] = 0x11, ["control"] = 0x11, ["lctrl"] = 0xA2, ["rctrl"] = 0xA3,
        ["shift"] = 0x10, ["lshift"] = 0xA0, ["rshift"] = 0xA1,
        ["alt"] = 0x12, ["lalt"] = 0xA4, ["ralt"] = 0xA5,
        ["win"] = 0x5B, ["lwin"] = 0x5B, ["super"] = 0x5B, ["meta"] = 0x5B, ["rwin"] = 0x5C,

        // Navigation & Editing
        ["backspace"] = 0x08, ["bs"] = 0x08,
        ["tab"] = 0x09,
        ["enter"] = 0x0D, ["return"] = 0x0D,
        ["pause"] = 0x13,
        ["capslock"] = 0x14,
        ["esc"] = 0x1B, ["escape"] = 0x1B,
        ["space"] = 0x20,
        ["pageup"] = 0x21, ["pgup"] = 0x21,
        ["pagedown"] = 0x22, ["pgdn"] = 0x22,
        ["end"] = 0x23,
        ["home"] = 0x24,
        ["left"] = 0x25,
        ["up"] = 0x26,
        ["right"] = 0x27,
        ["down"] = 0x28,
        ["printscreen"] = 0x2C, ["prtsc"] = 0x2C,
        ["insert"] = 0x2D, ["ins"] = 0x2D,
        ["delete"] = 0x2E, ["del"] = 0x2E,

        // Function keys F1-F24
        ["f1"] = 0x70, ["f2"] = 0x71, ["f3"] = 0x72, ["f4"] = 0x73,
        ["f5"] = 0x74, ["f6"] = 0x75, ["f7"] = 0x76, ["f8"] = 0x77,
        ["f9"] = 0x78, ["f10"] = 0x79, ["f11"] = 0x7A, ["f12"] = 0x7B,
        ["f13"] = 0x7C, ["f14"] = 0x7D, ["f15"] = 0x7E, ["f16"] = 0x7F,
        ["f17"] = 0x80, ["f18"] = 0x81, ["f19"] = 0x82, ["f20"] = 0x83,
        ["f21"] = 0x84, ["f22"] = 0x85, ["f23"] = 0x86, ["f24"] = 0x87,

        // Numpad
        ["num0"] = 0x60, ["num1"] = 0x61, ["num2"] = 0x62, ["num3"] = 0x63,
        ["num4"] = 0x64, ["num5"] = 0x65, ["num6"] = 0x66, ["num7"] = 0x67,
        ["num8"] = 0x68, ["num9"] = 0x69,
        ["num*"] = 0x6A, ["num+"] = 0x6B, ["num-"] = 0x6D, ["num."] = 0x6E, ["num/"] = 0x6F,

        // OEM Punctuation
        [";"] = 0xBA, ["="] = 0xBB, ["plus"] = 0xBB, [","] = 0xBC,
        ["-"] = 0xBD, ["minus"] = 0xBD, ["."] = 0xBE, ["/"] = 0xBF,
        ["`"] = 0xC0, ["["] = 0xDB, ["\\"] = 0xDC, ["]"] = 0xDD, ["'"] = 0xDE,

        // Media keys
        ["volumemute"] = 0xAD, ["volume_mute"] = 0xAD,
        ["volumedown"] = 0xAE, ["volume_down"] = 0xAE,
        ["volumeup"] = 0xAF, ["volume_up"] = 0xAF,
        ["medianext"] = 0xB0, ["next"] = 0xB0,
        ["mediaprev"] = 0xB1, ["prev"] = 0xB1,
        ["mediastop"] = 0xB2, ["stop"] = 0xB2,
        ["mediaplaypause"] = 0xB3, ["play_pause"] = 0xB3,
    };

    private static readonly HashSet<ushort> ExtendedKeys = new()
    {
        0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28,
        0x2C, 0x2D, 0x2E, 0x5B, 0x5C, 0xA3, 0xA5,
        0xAD, 0xAE, 0xAF, 0xB0, 0xB1, 0xB2, 0xB3
    };

    public ActionExecutionResult SendMediaKey(string command)
    {
        if (!KeyMap.TryGetValue(command.Trim(), out var vk))
        {
            return ActionExecutionResult.Fail($"Unknown media command: {command}");
        }

        SendVirtualKeys(new List<ushort> { vk });
        return ActionExecutionResult.Ok($"Sent media key: {command}");
    }

    public ActionExecutionResult SendHotkey(string combo)
    {
        if (string.IsNullOrWhiteSpace(combo))
            return ActionExecutionResult.Fail("Hotkey combination is empty.");

        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var keys = new List<ushort>(parts.Length);

        foreach (var part in parts)
        {
            if (TryResolveVirtualKey(part, out var vk))
            {
                keys.Add(vk);
            }
            else
            {
                return ActionExecutionResult.Fail($"Unrecognized key token: '{part}'");
            }
        }

        if (keys.Count == 0)
            return ActionExecutionResult.Fail("No keys parsed.");

        SendVirtualKeys(keys);
        return ActionExecutionResult.Ok($"Sent {combo}");
    }

    public ActionExecutionResult SendText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return ActionExecutionResult.Ok("Empty text skipped");

        var inputs = new List<INPUT>(text.Length * 2);
        foreach (var ch in text)
        {
            if (ch == '\r') continue;
            if (ch == '\n')
            {
                inputs.Add(CreateKeyInput(0x0D, false));
                inputs.Add(CreateKeyInput(0x0D, true));
                continue;
            }
            inputs.Add(CreateUnicodeInput(ch, false));
            inputs.Add(CreateUnicodeInput(ch, true));
        }

        if (inputs.Count > 0)
        {
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        }
        return ActionExecutionResult.Ok("Typed text");
    }

    public async Task<ActionExecutionResult> ExecuteMacroAsync(string stepsJson, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(stepsJson))
            return ActionExecutionResult.Fail("Macro has no steps.");

        List<MacroStep>? steps;
        try
        {
            steps = JsonSerializer.Deserialize<List<MacroStep>>(stepsJson, ConfigStore.JsonOptions);
        }
        catch (Exception ex)
        {
            return ActionExecutionResult.Fail($"Invalid macro JSON: {ex.Message}");
        }

        if (steps is null || steps.Count == 0)
            return ActionExecutionResult.Fail("Macro has no steps.");

        foreach (var step in steps)
        {
            ct.ThrowIfCancellationRequested();
            switch (step.Kind.ToLowerInvariant())
            {
                case "hotkey":
                    var res = SendHotkey(step.Value);
                    if (!res.Success) return res;
                    await Task.Delay(35, ct);
                    break;
                case "text":
                    SendText(step.Value);
                    await Task.Delay(35, ct);
                    break;
                case "delay":
                    var delay = Math.Clamp(step.Ms, 10, 15000);
                    await Task.Delay(delay, ct);
                    break;
                default:
                    return ActionExecutionResult.Fail($"Unknown macro step kind: {step.Kind}");
            }
        }

        return ActionExecutionResult.Ok($"Executed {steps.Count} macro steps");
    }

    private static bool TryResolveVirtualKey(string token, out ushort vk)
    {
        if (KeyMap.TryGetValue(token, out vk))
            return true;

        if (token.Length == 1)
        {
            var c = char.ToUpperInvariant(token[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                vk = c;
                return true;
            }
        }

        vk = 0;
        return false;
    }

    private static void SendVirtualKeys(List<ushort> keys)
    {
        var inputs = new List<INPUT>(keys.Count * 2);

        // Press all keys down in order (modifiers first, then key)
        foreach (var vk in keys)
        {
            inputs.Add(CreateKeyInput(vk, false));
        }

        // Release in reverse order
        for (var i = keys.Count - 1; i >= 0; i--)
        {
            inputs.Add(CreateKeyInput(keys[i], true));
        }

        SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    private static INPUT CreateKeyInput(ushort vk, bool keyUp)
    {
        uint flags = keyUp ? KEYEVENTF_KEYUP : 0;
        if (ExtendedKeys.Contains(vk))
            flags |= KEYEVENTF_EXTENDEDKEY;

        return new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = (ushort)MapVirtualKey(vk, 0),
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
    }

    private static INPUT CreateUnicodeInput(char ch, bool keyUp)
    {
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = 0,
                    wScan = ch,
                    dwFlags = KEYEVENTF_UNICODE | (keyUp ? KEYEVENTF_KEYUP : 0),
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }
}
