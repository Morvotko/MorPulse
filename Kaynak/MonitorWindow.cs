using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MorPulse;

internal sealed class MonitorWindow : Form
{
    private static readonly Color Background = Color.FromArgb(10, 15, 23);
    private readonly Panel gauges;
    private readonly VScrollBar cardScroll;
    private readonly Label status;
    private readonly LinkLabel driverLink;
    private readonly TableLayoutPanel dashboard;
    private readonly Panel pages;
    private readonly CheckBox startupCheckBox;
    private readonly OverlayPreferences initialOverlayAppearance;
    private OverlayOptionsPage? overlayOptions;
    private readonly Dictionary<string, DialGauge> cards = new();
    private readonly ToolTip descriptions = new() { AutoPopDelay = 15000 };
    private readonly Font titleFont = new("Segoe UI Semibold", 17);
    private readonly Font dashboardFont = new("Segoe UI", 10);
    private readonly Icon panelIcon;
    private bool arrangingCards;
    private bool showingDashboard = true;
    private bool updatingStartupCheckBox;
    private bool startupInitialized;

    public event Action? ResetRequested;
    public event Action? SettingsRequested;
    public event Action? OverlayRequested;
    public event Action<OverlayPreferences>? OverlayPreferencesRequested;
    public event Action? DashboardShown;
    public event Action? ReliefRequested;

    public MonitorWindow(OverlayPreferences? appearance = null)
    {
        Text = "MorPulse";
        using var iconData = typeof(MonitorWindow).Assembly.GetManifestResourceStream("Panel.ico")
            ?? throw new InvalidOperationException("Uygulama simgesi bulunamadı.");
        panelIcon = new Icon(iconData);
        Icon = panelIcon;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(584, 640);
        MinimumSize = new Size(545, 445);
        Font = dashboardFont;
        ForeColor = DialGauge.TextColor;
        BackColor = Background;

        dashboard = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18, 12, 18, 12),
            ColumnCount = 1,
            RowCount = 3
        };
        TableLayoutPanel layout = dashboard;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var header = CreateBar(new Padding(0, 0, 0, 12));
        header.Controls.Add(new Label
        {
            Text = "Donanım paneli",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = titleFont,
            Margin = Padding.Empty
        }, 0, 0);

        var actions = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = Padding.Empty
        };
        actions.Controls.Add(CreateDashboardButton("Min/Maks sıfırla", () => ResetRequested?.Invoke()));
        actions.Controls.Add(CreateDashboardButton("Sıcaklık eşikleri", () => SettingsRequested?.Invoke()));
        header.Controls.Add(actions, 1, 0);
        layout.Controls.Add(header, 0, 0);

        gauges = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        cardScroll = new VScrollBar { Dock = DockStyle.Right, Visible = false, AccessibleName = "Kartları kaydır" };
        cardScroll.ValueChanged += (_, _) => ResizeGauges();
        gauges.Controls.Add(cardScroll);
        gauges.SizeChanged += (_, _) => ResizeGauges();
        gauges.MouseWheel += ScrollCards;
        MouseWheel += ScrollCards;
        layout.Controls.Add(gauges, 0, 1);

        var footer = CreateBar(new Padding(0, 8, 0, 0));
        status = new Label
        {
            Text = "Sensörler okunuyor…",
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            Height = 20,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = DialGauge.MutedColor,
            Margin = Padding.Empty
        };
        footer.Controls.Add(status, 0, 0);
        driverLink = new LinkLabel
        {
            Text = "CPU sürücüsünü kur",
            LinkColor = Color.FromArgb(118, 196, 255),
            ActiveLinkColor = DialGauge.TextColor,
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(8, 0, 0, 0),
            Visible = false
        };
        driverLink.LinkClicked += async (_, _) =>
        {
            try
            {
                await InstallDriverAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                if (!IsDisposed)
                    MessageBox.Show(this, "Sürücü kurulumu sırasında beklenmeyen bir hata oluştu.",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        footer.Controls.Add(driverLink, 1, 0);
        layout.Controls.Add(footer, 0, 2);

        initialOverlayAppearance = appearance ?? OverlayPreferences.Default;

        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DialGauge.PanelColor,
            Padding = Padding.Empty,
            WrapContents = false,
            Margin = Padding.Empty,
            AccessibleRole = AccessibleRole.PageTabList
        };
        navigation.Controls.Add(CreateTabButton("Donanım paneli", true));
        navigation.Controls.Add(CreateTabButton("Oyun göstergesi", false));

        startupCheckBox = new CheckBox
        {
            Text = "Windows ile başlat",
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            ForeColor = DialGauge.MutedColor,
            BackColor = DialGauge.PanelColor,
            Margin = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand,
            Enabled = false
        };
        startupCheckBox.CheckedChanged += OnStartupCheckBoxChanged;

        var navigationBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DialGauge.PanelColor,
            Padding = new Padding(18, 2, 18, 1),
            Margin = Padding.Empty,
            ColumnCount = 2,
            RowCount = 1
        };
        navigationBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        navigationBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        navigationBar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        navigationBar.Paint += (_, args) =>
        {
            using var line = new Pen(DialGauge.BorderColor);
            args.Graphics.DrawLine(line, 0, navigationBar.Height - 1, navigationBar.Width, navigationBar.Height - 1);
        };
        navigationBar.Resize += (_, _) => navigationBar.Invalidate();
        navigationBar.Controls.Add(navigation, 0, 0);
        navigationBar.Controls.Add(startupCheckBox, 1, 0);

        pages = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        pages.Controls.Add(layout);
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.Controls.Add(navigationBar, 0, 0);
        shell.Controls.Add(pages, 0, 1);
        Controls.Add(shell);
        DpiChanged += (_, _) => BeginInvoke((Action)(() =>
        {
            if (!IsDisposed)
                ResizeGauges();
        }));
    }

    private RadioButton CreateTabButton(string name, bool opensDashboard)
    {
        Color accent = Color.FromArgb(83, 229, 180);
        var tab = new RadioButton
        {
            Text = name,
            Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat,
            AutoSize = true,
            Checked = opensDashboard,
            BackColor = DialGauge.PanelColor,
            ForeColor = opensDashboard ? accent : DialGauge.MutedColor,
            Padding = new Padding(12, 6, 12, 7),
            Margin = new Padding(0, 0, 5, 0),
            Cursor = Cursors.Hand
        };
        tab.FlatAppearance.BorderSize = 0;
        tab.FlatAppearance.CheckedBackColor = Color.FromArgb(24, 37, 49);
        tab.FlatAppearance.MouseOverBackColor = Color.FromArgb(31, 47, 63);
        tab.FlatAppearance.MouseDownBackColor = Color.FromArgb(35, 55, 73);
        tab.CheckedChanged += (_, _) =>
        {
            tab.ForeColor = tab.Checked ? accent : DialGauge.MutedColor;
            if (tab.Checked)
                ShowPage(opensDashboard);
        };
        tab.Paint += (_, args) =>
        {
            if (!tab.Checked)
                return;
            int thickness = Math.Max(1, ScalePixels(2));
            using var brush = new SolidBrush(accent);
            args.Graphics.FillRectangle(brush, 0, tab.Height - thickness, tab.Width, thickness);
        };
        return tab;
    }

    private void ShowPage(bool showDashboard)
    {
        if (showingDashboard == showDashboard)
            return;

        showingDashboard = showDashboard;
        dashboard.Visible = showDashboard;
        if (!showDashboard && overlayOptions is null)
        {
            overlayOptions = new OverlayOptionsPage(initialOverlayAppearance);
            overlayOptions.ToggleRequested += () => OverlayRequested?.Invoke();
            overlayOptions.ReliefRequested += () => ReliefRequested?.Invoke();
            overlayOptions.ApplyRequested += preferences => OverlayPreferencesRequested?.Invoke(preferences);
            pages.Controls.Add(overlayOptions);
        }
        if (overlayOptions is not null)
            overlayOptions.Visible = !showDashboard;
        if (showDashboard)
        {
            DashboardShown?.Invoke();
            if (cards.Count > 0)
            {
                ResizeGauges();
            }
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (SystemInformation.HighContrast)
            return;

        const int useImmersiveDarkMode = 20;
        const int captionColor = 35;
        const int captionTextColor = 36;
        int darkMode = 1;
        int caption = ColorTranslator.ToWin32(DialGauge.PanelColor);
        int text = ColorTranslator.ToWin32(DialGauge.MutedColor);
        DwmSetWindowAttribute(Handle, useImmersiveDarkMode, ref darkMode, sizeof(int));
        DwmSetWindowAttribute(Handle, captionColor, ref caption, sizeof(int));
        DwmSetWindowAttribute(Handle, captionTextColor, ref text, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    private static TableLayoutPanel CreateBar(Padding margin)
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = margin
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        return bar;
    }

    protected override void OnLoad(EventArgs e)
    {
        var area = Screen.FromControl(this).WorkingArea;
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        base.OnLoad(e);
        if (!startupInitialized)
        {
            startupInitialized = true;
            _ = LoadStartupStateAsync();
        }
    }

    private async Task LoadStartupStateAsync()
    {
        bool enabled = false;
        try
        {
            enabled = await Task.Run(WindowsStartup.IsEnabled);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }

        if (IsDisposed || startupCheckBox.IsDisposed)
            return;

        SetStartupCheckBoxState(enabled);
        startupCheckBox.Enabled = true;
    }

    private void SetStartupCheckBoxState(bool checkedState)
    {
        updatingStartupCheckBox = true;
        try
        {
            startupCheckBox.Checked = checkedState;
            startupCheckBox.ForeColor = checkedState ? DialGauge.TextColor : DialGauge.MutedColor;
        }
        finally
        {
            updatingStartupCheckBox = false;
        }
    }

    private async void OnStartupCheckBoxChanged(object? sender, EventArgs e)
    {
        if (updatingStartupCheckBox || !startupCheckBox.Enabled)
            return;

        bool targetState = startupCheckBox.Checked;
        startupCheckBox.Enabled = false;
        try
        {
            await Task.Run(() => WindowsStartup.SetEnabled(targetState));
            if (!IsDisposed && !startupCheckBox.IsDisposed)
                startupCheckBox.ForeColor = targetState ? DialGauge.TextColor : DialGauge.MutedColor;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed && !startupCheckBox.IsDisposed)
            {
                SetStartupCheckBoxState(!targetState);
                string message = ex is IOException
                    ? ex.Message
                    : "Windows başlangıç ayarı güncellenemedi.";
                MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            if (!IsDisposed && !startupCheckBox.IsDisposed)
                startupCheckBox.Enabled = true;
        }
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized && Visible)
        {
            // WinForms finishes applying WindowState after the resize notification.
            BeginInvoke((Action)(() =>
            {
                if (!IsDisposed && WindowState == FormWindowState.Minimized)
                {
                    Hide();
                    WindowState = FormWindowState.Normal;
                }
            }));
        }
    }

    public void Render(MeasurementSession session, ThresholdSettings settings, bool driverMissing, bool readFailed)
    {
        if (!showingDashboard)
            return;

        bool resize = false;
        gauges.SuspendLayout();
        try
        {
            foreach (IGrouping<string, Measurement> component in session.Rows.GroupBy(row => row.Sample.ComponentKey))
            {
                if (!cards.TryGetValue(component.Key, out DialGauge? gauge))
                {
                    gauge = new DialGauge { BackColor = Background, Margin = Padding.Empty };
                    gauge.MouseWheel += ScrollCards;
                    cards.Add(component.Key, gauge);
                    gauges.Controls.Add(gauge);
                    resize = true;
                }

                int oldHeight = gauge.CardHeight;
                if (!gauge.Update(component, settings))
                    continue;
                resize |= gauge.CardHeight != oldHeight;
                descriptions.SetToolTip(gauge, gauge.MeasurementDetails);
            }
        }
        finally
        {
            gauges.ResumeLayout(resize);
        }

        if (driverLink.Visible != driverMissing)
            driverLink.Visible = driverMissing;
        status.Text = driverMissing ? "CPU ölçümü için PawnIO gerekli."
            : readFailed ? "Bazı sensörler okunamadı. Ölçüm yeniden denenecek."
            : cards.Count == 0 ? "Sensörler okunuyor…" : "Min ve maks değerleri bu oturuma ait.";

        if (resize)
        {
            ResizeGauges();
        }
    }

    public void SetOverlayState(bool enabled, bool busy = false, string? message = null) =>
        overlayOptions?.SetOverlayState(enabled, busy, message);

    public void SetOverlayNotice(string message, bool error = false) => overlayOptions?.SetNotice(message, error);

    private int ScalePixels(int value) => (int)Math.Round(value * DeviceDpi / 96f);

    private Rectangle[] MeasureCards(int available)
    {
        DialGauge[] ordered = cards.Values.ToArray();
        if (ordered.Length == 0)
            return [];

        int gap = ScalePixels(12);
        int columnLimit = available >= ScalePixels(1130) ? 4 : 3;
        int columns = Math.Clamp((available + gap) / (ScalePixels(225) + gap), 1, columnLimit);
        int rows = (ordered.Length + columns - 1) / columns;
        int top = 0;
        int index = 0;
        var bounds = new Rectangle[ordered.Length];
        for (int row = 0; row < rows; row++)
        {
            int count = ordered.Length / rows + (row < ordered.Length % rows ? 1 : 0);
            int height = 0;
            for (int column = 0; column < count; column++)
                height = Math.Max(height, ScalePixels(ordered[index + column].CardHeight));

            int span = available - (count - 1) * gap;
            for (int column = 0; column < count; column++, index++)
            {
                int left = span * column / count;
                int right = span * (column + 1) / count;
                bounds[index] = new Rectangle(left + column * gap, top, right - left, height);
            }
            top += height + gap;
        }
        return bounds;
    }

    private static int ContentHeight(Rectangle[] bounds) => bounds.Length == 0 ? 0 : bounds[^1].Bottom;

    private void ResizeGauges()
    {
        if (arrangingCards || gauges.Width == 0)
            return;

        arrangingCards = true;
        gauges.SuspendLayout();
        try
        {
            int viewportWidth = gauges.ClientSize.Width;
            Rectangle[] bounds = MeasureCards(viewportWidth);
            if (ContentHeight(bounds) > gauges.Height)
                bounds = MeasureCards(Math.Max(1, viewportWidth - cardScroll.Width - ScalePixels(5)));

            int contentHeight = ContentHeight(bounds);
            int overflow = Math.Max(0, contentHeight - gauges.Height);
            cardScroll.Visible = overflow > 0;
            cardScroll.LargeChange = Math.Max(1, gauges.Height);
            cardScroll.SmallChange = ScalePixels(24);
            cardScroll.Maximum = Math.Max(0, contentHeight - 1);
            cardScroll.Value = Math.Min(cardScroll.Value, overflow);
            int index = 0;
            foreach (DialGauge gauge in cards.Values)
            {
                Rectangle position = bounds[index++];
                position.Offset(0, -cardScroll.Value);
                gauge.Bounds = position;
            }
        }
        finally
        {
            gauges.ResumeLayout();
            arrangingCards = false;
        }
    }

    private void ScrollCards(object? sender, MouseEventArgs e)
    {
        if (!cardScroll.Visible || e is HandledMouseEventArgs { Handled: true } ||
            !gauges.RectangleToScreen(gauges.ClientRectangle).Contains(Cursor.Position))
            return;

        int lines = SystemInformation.MouseWheelScrollLines;
        int step = lines < 0 ? cardScroll.LargeChange : lines * cardScroll.SmallChange;
        int offset = (int)Math.Round(e.Delta * step / 120f);
        cardScroll.Value = Math.Clamp(cardScroll.Value - offset, 0, cardScroll.Maximum - cardScroll.LargeChange + 1);
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;
    }

    protected override void OnFormClosing(FormClosingEventArgs args)
    {
        if (args.CloseReason == CloseReason.UserClosing)
        {
            args.Cancel = true;
            Hide();
        }

        base.OnFormClosing(args);
    }

    internal static Button CreateButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(8, 1, 8, 1),
            Margin = new Padding(0, 3, 6, 0)
        };
        button.Click += (_, _) => action();
        return button;
    }

    internal static Button CreateDashboardButton(string text, Action action)
    {
        Button button = CreateButton(text, action);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = DialGauge.BorderColor;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 51, 71);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(43, 63, 86);
        button.BackColor = DialGauge.PanelColor;
        button.ForeColor = DialGauge.TextColor;
        button.Padding = new Padding(10, 3, 10, 3);
        button.Margin = new Padding(6, 0, 0, 0);
        button.Cursor = Cursors.Hand;
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            descriptions.Dispose();
            titleFont.Dispose();
            dashboardFont.Dispose();
            panelIcon.Dispose();
        }
    }

    private async Task InstallDriverAsync()
    {
        if (!driverLink.Enabled)
            return;

        driverLink.Enabled = false;
        string runtimeRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MorPulse", "runtime");
        string directory = Path.Combine(runtimeRoot, "setup-" + Guid.NewGuid().ToString("N"));
        string installer = Path.Combine(directory, "PawnIO_setup.exe");
        try
        {
            CleanupStaleSetupDirectories(runtimeRoot);
            Directory.CreateDirectory(directory);
            using (var source = typeof(MonitorWindow).Assembly.GetManifestResourceStream("PawnIO_setup.exe")
                ?? throw new IOException("Kurulum dosyası bulunamadı."))
            using (var output = new FileStream(installer, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await source.CopyToAsync(output);

            using var process = Process.Start(new ProcessStartInfo(installer)
            {
                UseShellExecute = false,
                WorkingDirectory = directory
            }) ?? throw new IOException("Kurulum başlatılamadı.");
            await process.WaitForExitAsync();
            if (!IsDisposed && process.ExitCode is 0 or 3010)
                MessageBox.Show(this, "Kurulum tamamlandıysa MorPulse’u kapatıp yeniden aç.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (!IsDisposed)
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(ex);
            }
            if (!IsDisposed && !driverLink.IsDisposed)
                driverLink.Enabled = true;
        }
    }

    private static void CleanupStaleSetupDirectories(string runtimeRoot)
    {
        if (!Directory.Exists(runtimeRoot))
            return;

        try
        {
            foreach (string stale in Directory.EnumerateDirectories(runtimeRoot, "setup-*"))
            {
                try
                {
                    Directory.Delete(stale, recursive: true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(ex);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(ex);
        }
    }
}
