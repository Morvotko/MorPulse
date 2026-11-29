using System.Runtime.InteropServices;

namespace SicaklikGosterge;

internal sealed class GameOverlayWindow : Form
{
    private readonly OverlayVisual visual = new();
    private float? cpu;
    private float? gpu;
    private int fps;
    private ThresholdSettings thresholds = ThresholdSettings.Default;
    private OverlayPreferences preferences = OverlayPreferences.Default;

    public GameOverlayWindow()
    {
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
        ThresholdSettings settings, int framesPerSecond, OverlayPreferences appearance)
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
        var bounds = new Rectangle(new Point(target.Area.Left + margin, target.Area.Top + margin), size);
        if (Bounds != bounds)
            Bounds = bounds;

        if (appearanceChanged && IsHandleCreated)
            ApplyOpacity();

        if (appearanceChanged || thresholds != settings || fps != framesPerSecond ||
            !SameTemperature(cpu, cpuTemperature, settings.Cpu, appearance) ||
            !SameTemperature(gpu, gpuTemperature, settings.Gpu, appearance))
        {
            cpu = cpuTemperature;
            gpu = gpuTemperature;
            fps = framesPerSecond;
            thresholds = settings;
            Invalidate();
        }

        if (!Visible)
            Show();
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
        visual.Draw(e.Graphics, ClientRectangle, preferences, cpu, gpu, fps, thresholds);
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
        "EpicGamesLauncher", "Battle.net", "RiotClientServices", "UbisoftConnect", "upc", "EADesktop", "GalaxyClient"
    };

    public static IEnumerable<string> ExcludedExecutables => DesktopProcesses.Select(name => name + ".exe");

    private nint lastWindow;
    private int lastProcess;
    private bool useLastProcess;

    public GameTarget? Current()
    {
        nint window = GetForegroundWindow();
        if (window == 0 || GetWindowThreadProcessId(window, out int processId) == 0 ||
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
