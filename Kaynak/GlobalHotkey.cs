using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MorPulse;

internal sealed class GlobalHotkey : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int OverlayId = 1;
    private const int RecordId = 2;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;
    private static readonly nint HwndMessage = new(-3);

    private bool disposed;

    public bool IsOverlayRegistered { get; private set; }
    public bool IsRecordRegistered { get; private set; }
    public string OverlayDisplayText { get; private set; } = "Ctrl+Shift+O";
    public string RecordDisplayText { get; private set; } = "Ctrl+Shift+R";

    public event Action? OverlayPressed;
    public event Action? RecordPressed;

    public GlobalHotkey(string overlayCombo = "Ctrl+Shift+O", string recordCombo = "Ctrl+Shift+R")
    {
        try
        {
            CreateHandle(new CreateParams { Parent = HwndMessage });
            if (Handle != nint.Zero)
                UpdateHotkeys(overlayCombo, recordCombo);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            IsOverlayRegistered = false;
            IsRecordRegistered = false;
            if (Handle != nint.Zero)
                DestroyHandle();
        }
    }

    public (bool OverlayOk, bool RecordOk) UpdateHotkeys(string overlayCombo, string recordCombo)
    {
        if (disposed || Handle == nint.Zero)
            return (false, false);

        UnregisterAll();

        OverlayDisplayText = string.IsNullOrWhiteSpace(overlayCombo) ? string.Empty : overlayCombo.Trim();
        RecordDisplayText = string.IsNullOrWhiteSpace(recordCombo) ? string.Empty : recordCombo.Trim();

        IsOverlayRegistered = TryRegisterSingle(OverlayId, OverlayDisplayText);
        IsRecordRegistered = TryRegisterSingle(RecordId, RecordDisplayText);

        return (IsOverlayRegistered, IsRecordRegistered);
    }

    public static bool TryParseHotkey(string combo, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;

        if (string.IsNullOrWhiteSpace(combo))
            return false;

        string[] parts = combo.Split('+');
        bool hasKey = false;
        bool isFunctionKey = false;

        foreach (string rawPart in parts)
        {
            string token = rawPart.Trim();
            if (token.Length == 0)
            {
                modifiers = 0;
                vk = 0;
                return false;
            }

            if (TryParseModifier(token, out uint mod))
            {
                modifiers |= mod;
                continue;
            }

            if (hasKey || !TryParseKey(token, out vk, out isFunctionKey))
            {
                modifiers = 0;
                vk = 0;
                return false;
            }

            hasKey = true;
        }

        if (!hasKey || (!isFunctionKey && modifiers == 0))
        {
            modifiers = 0;
            vk = 0;
            return false;
        }

        return true;
    }

    private bool TryRegisterSingle(int id, string combo)
    {
        if (!TryParseHotkey(combo, out uint modifiers, out uint vk))
            return false;

        try
        {
            return RegisterHotKey(Handle, id, modifiers | ModNoRepeat, vk);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            return false;
        }
    }

    private void UnregisterAll()
    {
        if (Handle == nint.Zero)
            return;

        if (IsOverlayRegistered)
        {
            UnregisterHotKey(Handle, OverlayId);
            IsOverlayRegistered = false;
        }

        if (IsRecordRegistered)
        {
            UnregisterHotKey(Handle, RecordId);
            IsRecordRegistered = false;
        }
    }

    private static bool TryParseModifier(string token, out uint modifier)
    {
        switch (token.ToUpperInvariant())
        {
            case "CTRL":
            case "CONTROL":
                modifier = ModControl;
                return true;
            case "SHIFT":
                modifier = ModShift;
                return true;
            case "ALT":
                modifier = ModAlt;
                return true;
            default:
                modifier = 0;
                return false;
        }
    }

    private static bool TryParseKey(string token, out uint vk, out bool isFunctionKey)
    {
        isFunctionKey = false;
        string upper = token.ToUpperInvariant();

        if (upper.Length == 1)
        {
            char c = upper[0];
            if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
            {
                vk = c;
                return true;
            }
        }

        if (upper.Length is 2 or 3 && upper[0] == 'F' && int.TryParse(upper.AsSpan(1), out int fNum) && fNum is >= 1 and <= 12)
        {
            vk = (uint)Keys.F1 + (uint)(fNum - 1);
            isFunctionKey = true;
            return true;
        }

        switch (upper)
        {
            case "INSERT":
                vk = (uint)Keys.Insert;
                return true;
            case "DELETE":
                vk = (uint)Keys.Delete;
                return true;
            case "HOME":
                vk = (uint)Keys.Home;
                return true;
            case "END":
                vk = (uint)Keys.End;
                return true;
            case "PAGEUP":
                vk = (uint)Keys.PageUp;
                return true;
            case "PAGEDOWN":
                vk = (uint)Keys.PageDown;
                return true;
            case "PAUSE":
                vk = (uint)Keys.Pause;
                return true;
            case "SCROLL":
                vk = (uint)Keys.Scroll;
                return true;
            default:
                vk = 0;
                return false;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (!disposed && m.Msg == WmHotkey)
        {
            if (m.WParam == (nint)OverlayId)
            {
                OverlayPressed?.Invoke();
                return;
            }

            if (m.WParam == (nint)RecordId)
            {
                RecordPressed?.Invoke();
                return;
            }
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        OverlayPressed = null;
        RecordPressed = null;

        UnregisterAll();

        if (Handle != nint.Zero)
            DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint hWnd, int id);
}
