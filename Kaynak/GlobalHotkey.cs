using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MorPulse;

internal sealed class GlobalHotkey : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 1;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;
    private static readonly nint HwndMessage = new(-3);

    private bool disposed;

    public bool IsRegistered { get; private set; }
    public string DisplayText => "Ctrl+Shift+O";

    public event Action? Pressed;

    public GlobalHotkey()
    {
        try
        {
            CreateHandle(new CreateParams { Parent = HwndMessage });
            if (Handle != nint.Zero)
            {
                IsRegistered = RegisterHotKey(Handle, HotkeyId, ModControl | ModShift | ModNoRepeat, (uint)Keys.O);
                if (!IsRegistered)
                    DestroyHandle();
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            IsRegistered = false;
            if (Handle != nint.Zero)
                DestroyHandle();
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (!disposed && m.Msg == WmHotkey && m.WParam == (nint)HotkeyId)
        {
            Pressed?.Invoke();
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        Pressed = null;

        if (IsRegistered && Handle != nint.Zero)
        {
            UnregisterHotKey(Handle, HotkeyId);
            IsRegistered = false;
        }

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
