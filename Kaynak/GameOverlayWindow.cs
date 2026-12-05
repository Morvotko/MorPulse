using System.Runtime.InteropServices;

namespace MorPulse;

internal sealed class GameOverlayWindow : Form
{
    private static readonly nint HwndTopMost = new(-1);
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;

    private readonly OverlayVisual visual = new();
    private OverlaySnapshot snapshot = new(null, null, null, null, null, null, null, null, null, null, null, null, null);
    private ThresholdSettings thresholds = ThresholdSettings.Default;
    private OverlayPreferences preferences = OverlayPreferences.Default;

    public GameOverlayWindow()
    {
        AutoScaleMode = AutoScaleMode.None;
        Text = "Oyun göstergesi";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int transparent = 0x20;
            const int toolWindow = 0x80;
            const int layered = 0x80000;
            const int noActivate = 0x08000000;
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= transparent | toolWindow | layered | noActivate;
            return parameters;
        }
    }

    public void Display(GameTarget target, float? cpuTemperature, float? gpuTemperature,
        ThresholdSettings settings, int? framesPerSecond, OverlayPreferences appearance,
        int? low1PercentFps = null, double? frameTimeMs = null)
    {
        var compat = new OverlaySnapshot(
            cpuTemperature, null, null,
            gpuTemperature, null, null, null, null,
            framesPerSecond, low1PercentFps, null, frameTimeMs, null);
        Display(target, compat, settings, appearance);
    }

    public void Display(GameTarget target, OverlaySnapshot snapshot, ThresholdSettings settings, OverlayPreferences appearance)
    {
        int margin = target.Scale(12);
        Size size = OverlayVisual.ScaledSize(appearance, target.ScaleFactor,
            new Size(target.Area.Width - 2 * margin, target.Area.Height - 2 * margin));
        if (size.IsEmpty)
        {
            Hide();
            return;
        }

        bool appearanceChanged = preferences != appearance;
        preferences = appearance;
        Point position = PositionForCorner(target.Area, size, margin, appearance.Corner,
            target.Scale(appearance.OffsetX), target.Scale(appearance.OffsetY));
        var bounds = new Rectangle(position, size);
        if (Bounds != bounds)
            Bounds = bounds;

        if (appearanceChanged && IsHandleCreated)
            ApplyOpacity();

        if (appearanceChanged || thresholds != settings || !SameSnapshot(this.snapshot, snapshot, settings, appearance))
        {
            this.snapshot = snapshot with { RecentFrameTimesMs = snapshot.RecentFrameTimesMs?.ToArray() };
            thresholds = settings;
            Invalidate();
        }

        if (!Visible)
            Show();

        SetWindowPos(Handle, HwndTopMost, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            SwpNoActivate | SwpShowWindow);
    }

    private static Point PositionForCorner(Rectangle area, Size size, int margin, OverlayCorner corner, int offsetX, int offsetY)
    {
        (int rawX, int rawY) = corner switch
        {
            OverlayCorner.TopRight => (area.Right - margin - size.Width + offsetX, area.Top + margin + offsetY),
            OverlayCorner.BottomLeft => (area.Left + margin + offsetX, area.Bottom - margin - size.Height + offsetY),
            OverlayCorner.BottomRight => (area.Right - margin - size.Width + offsetX, area.Bottom - margin - size.Height + offsetY),
            _ => (area.Left + margin + offsetX, area.Top + margin + offsetY)
        };
        int maxX = Math.Max(area.Left, area.Right - size.Width);
        int maxY = Math.Max(area.Top, area.Bottom - size.Height);
        return new Point(Math.Clamp(rawX, area.Left, maxX), Math.Clamp(rawY, area.Top, maxY));
    }

    private static bool SameSnapshot(OverlaySnapshot previous, OverlaySnapshot current, ThresholdSettings settings, OverlayPreferences appearance) =>
        SameTemperature(previous.CpuTemp, current.CpuTemp, settings.Cpu, appearance) &&
        SameTemperature(previous.GpuTemp, current.GpuTemp, settings.Gpu, appearance) &&
        SameRounded(previous.CpuLoad, current.CpuLoad) &&
        SameRounded(previous.GpuLoad, current.GpuLoad) &&
        SameRounded(previous.CpuPower, current.CpuPower) &&
        SameRounded(previous.GpuPower, current.GpuPower) &&
        SameOneDecimal(previous.GpuVramUsed, current.GpuVramUsed) &&
        SameOneDecimal(previous.GpuVramTotal, current.GpuVramTotal) &&
        previous.Fps == current.Fps &&
        previous.Low1Percent == current.Low1Percent &&
        previous.Low01Percent == current.Low01Percent &&
        SameFrameTime(previous.FrameTimeMs, current.FrameTimeMs) &&
        (!appearance.ShowFrametimeGraph || SameFrameTimeArray(previous.RecentFrameTimesMs, current.RecentFrameTimesMs));

    private static bool SameRounded(float? previous, float? current)
    {
        float? oldRounded = previous is float o && float.IsFinite(o) ? MathF.Round(o) : null;
        float? newRounded = current is float n && float.IsFinite(n) ? MathF.Round(n) : null;
        return oldRounded == newRounded;
    }

    private static bool SameOneDecimal(float? previous, float? current)
    {
        double? oldRounded = previous is float o && float.IsFinite(o) ? Math.Round(o, 1) : null;
        double? newRounded = current is float n && float.IsFinite(n) ? Math.Round(n, 1) : null;
        return oldRounded == newRounded;
    }

    private static bool SameFrameTime(double? previous, double? current)
    {
        double? oldRounded = previous is double oldValue && double.IsFinite(oldValue) ? Math.Round(oldValue, 1) : null;
        double? newRounded = current is double newValue && double.IsFinite(newValue) ? Math.Round(newValue, 1) : null;
        return oldRounded == newRounded;
    }

    private static bool SameFrameTimeArray(double[]? previous, double[]? current)
    {
        if (ReferenceEquals(previous, current))
            return true;
        if (previous is null || current is null || previous.Length != current.Length)
            return false;
        for (int i = 0; i < previous.Length; i++)
        {
            if (!SameFrameTime(previous[i], current[i]))
                return false;
        }
        return true;
    }

    private static bool SameTemperature(float? previous, float? current, int threshold, OverlayPreferences appearance) =>
        previous == current || (previous is float oldValue && current is float newValue &&
            MathF.Round(oldValue) == MathF.Round(newValue) &&
            OverlayVisual.TemperatureColor(previous, threshold, appearance) ==
            OverlayVisual.TemperatureColor(current, threshold, appearance));

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyOpacity();
    }

    private void ApplyOpacity() =>
        SetLayeredWindowAttributes(Handle, 0, (byte)Math.Round(preferences.OpacityPercent / 100.0 * 255), 2);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        visual.Draw(e.Graphics, ClientRectangle, preferences, snapshot, thresholds);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            visual.Dispose();
        base.Dispose(disposing);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetLayeredWindowAttributes(nint window, uint colorKey, byte alpha, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}

internal readonly record struct GameTarget(int ProcessId, Rectangle Area, uint Dpi)
{
    public float ScaleFactor => Dpi == 0 ? 1 : Dpi / 96f;
    public int Scale(int pixels) => (int)Math.Round(pixels * ScaleFactor);
}

internal sealed class ForegroundGame
{
    private static readonly HashSet<string> DesktopProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "dwm", "ApplicationFrameHost", "StartMenuExperienceHost", "SearchHost", "ShellExperienceHost",
        "chrome", "msedge", "msedgewebview2", "firefox", "brave", "opera", "vivaldi", "Discord", "Steam",
        "steamwebhelper", "GameBar", "XboxPcApp", "Taskmgr", "Notepad", "WindowsTerminal", "Code",
        "EpicGamesLauncher", "Battle.net", "RiotClientServices", "UbisoftConnect", "upc", "EADesktop", "GalaxyClient",
        "obs64", "obs32", "spotify", "vlc", "blender", "slack", "teams", "ms-teams", "zoom",
        "notion", "figma", "whatsapp", "telegram"
    };

    public static IEnumerable<string> ExcludedExecutables => DesktopProcesses.Select(name => name + ".exe");

    private nint lastWindow;
    private int lastProcess;
    private bool useLastProcess;

    public GameTarget? Current()
    {
        nint window = GetForegroundWindow();
        if (window == 0 || !IsWindowVisible(window) || IsIconic(window) ||
            GetWindowThreadProcessId(window, out int processId) == 0 ||
            processId <= 0 || processId == Environment.ProcessId)
            return null;

        if (window != lastWindow || processId != lastProcess)
        {
            lastWindow = window;
            lastProcess = processId;
            useLastProcess = IsEligibleProcess(processId);
        }

        if (!useLastProcess || !GetClientRect(window, out ClientRect client))
            return null;

        Point origin = Point.Empty;
        if (!ClientToScreen(window, ref origin))
            return null;

        Rectangle area = Rectangle.Intersect(new Rectangle(origin.X, origin.Y, client.Right, client.Bottom),
            Screen.FromHandle(window).Bounds);
        var target = new GameTarget(processId, area, GetDpiForWindow(window));
        return area.Width >= target.Scale(320) && area.Height >= target.Scale(220) ? target : null;
    }

    private static bool IsEligibleProcess(int id)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(id);
            return !DesktopProcesses.Contains(process.ProcessName);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ClientRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(nint window, out ClientRect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClientToScreen(nint window, ref Point point);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);
}
