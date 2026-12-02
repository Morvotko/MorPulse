using System.Drawing.Imaging;

namespace MorPulse;

internal sealed class OverlayOptionsPage : Panel
{
    private readonly OverlayVisual visual = new();
    private readonly ToolTip tips = new();
    private readonly CheckBox cpu = CreateCheckBox("CPU");
    private readonly CheckBox gpu = CreateCheckBox("GPU");
    private readonly CheckBox fps = CreateCheckBox("FPS");
    private readonly CheckBox low1Percent = CreateCheckBox("1% Low");
    private readonly CheckBox frameTime = CreateCheckBox("Kare süresi (ms)");
    private readonly CheckBox temperatureWarnings = CreateCheckBox("Sıcaklık uyarı renkleri");
    private readonly ComboBox corner = CreateCornerPicker();
    private readonly NumericUpDown size = CreateNumber(OverlayPreferences.MinimumSize, OverlayPreferences.MaximumSize);
    private readonly NumericUpDown transparency = CreateNumber(0, 100 - OverlayPreferences.MinimumOpacity);
    private readonly Button toggle;
    private readonly Button foregroundButton;
    private readonly Button backgroundButton;
    private readonly Label notice;
    private readonly Panel preview;
    private int foregroundRgb;
    private int backgroundRgb;

    public event Action? ToggleRequested;
    public event Action? ReliefRequested;
    public event Action<OverlayPreferences>? ApplyRequested;

    public OverlayOptionsPage(OverlayPreferences preferences)
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(17, 12, 17, 10),
            ColumnCount = 1,
            RowCount = 4
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < 4; row++)
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = InlineRow();
        var headerTitle = Stack(Padding.Empty);
        headerTitle.Controls.Add(Heading("Gösterge ayarları"), 0, 0);
        headerTitle.Controls.Add(new Label
        {
            Text = "Kısayol: Ctrl+Shift+O",
            AutoSize = true,
            ForeColor = DialGauge.MutedColor,
            Margin = Padding.Empty
        }, 0, 1);
        header.Controls.Add(headerTitle, 0, 0);
        toggle = MonitorWindow.CreateDashboardButton("Göstergeyi aç", () => ToggleRequested?.Invoke());
        toggle.Anchor = AnchorStyles.Right;
        tips.SetToolTip(toggle, "Oyun göstergesini aç/kapat (Ctrl+Shift+O)");
        header.Controls.Add(toggle, 1, 0);
        content.Controls.Add(header, 0, 0);

        var columns = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2,
            RowCount = 1, Margin = new Padding(0, 14, 0, 12) };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var metrics = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = Padding.Empty
        };
        metrics.Controls.AddRange([cpu, gpu, fps, low1Percent, frameTime]);
        var controls = Stack(new Padding(0, 0, 10, 0));
        controls.Controls.Add(Heading("Görünen ölçümler"), 0, 0);
        controls.Controls.Add(metrics, 0, 1);
        controls.Controls.Add(temperatureWarnings, 0, 2);
        controls.Controls.Add(SettingRow("Boyut (%)", size), 0, 3);
        controls.Controls.Add(SettingRow("Saydamlık (%)", transparency), 0, 4);
        controls.Controls.Add(SettingRow("Konum", corner), 0, 5);
        columns.Controls.Add(controls, 0, 0);

        var appearance = Stack(new Padding(10, 0, 0, 0));
        appearance.Controls.Add(Heading("Önizleme"), 0, 0);
        preview = new Panel { Dock = DockStyle.Fill, Height = 85, BackColor = Color.FromArgb(36, 49, 67),
            Margin = new Padding(0, 5, 0, 5), AccessibleName = "Oyun göstergesi önizlemesi" };
        preview.Paint += PaintPreview;
        preview.Resize += (_, _) => preview.Invalidate();
        appearance.Controls.Add(preview, 0, 1);
        foregroundButton = MonitorWindow.CreateDashboardButton("Yazı rengi", () => ChooseColor(background: false));
        backgroundButton = MonitorWindow.CreateDashboardButton("Arka plan rengi", () => ChooseColor(background: true));
        appearance.Controls.Add(SettingRow("Yazı rengi", foregroundButton), 0, 2);
        appearance.Controls.Add(SettingRow("Arka plan", backgroundButton), 0, 3);
        columns.Controls.Add(appearance, 1, 0);
        content.Controls.Add(columns, 0, 1);

        var footer = InlineRow();
        notice = new Label { AutoEllipsis = true, Height = 32, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft, ForeColor = DialGauge.MutedColor, Margin = Padding.Empty };
        footer.Controls.Add(notice, 0, 0);
        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        actions.Controls.Add(MonitorWindow.CreateDashboardButton("Varsayılanlar", () => LoadControls(OverlayPreferences.Default)));
        var apply = MonitorWindow.CreateDashboardButton("Uygula", () => ApplyRequested?.Invoke(ReadControls()));
        apply.ForeColor = Color.FromArgb(83, 229, 180);
        actions.Controls.Add(apply);
        footer.Controls.Add(actions, 1, 0);
        content.Controls.Add(footer, 0, 2);
        var relief = InlineRow();
        relief.BackColor = DialGauge.PanelColor;
        relief.Padding = new Padding(12, 8, 12, 8);
        relief.Margin = new Padding(0, 12, 0, 0);
        var details = Stack(new Padding(0, 0, 10, 0));
        details.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        details.Dock = DockStyle.None;
        details.Controls.Add(Heading("Arka planı rahatlat"), 0, 0);
        var result = new Label { Text = "Windows genelinde yinelenen RAM sayfalarını birleştirir.",
            AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = DialGauge.MutedColor };
        details.Controls.Add(result, 0, 1);
        var clean = new ReliefButton();
        clean.Click += async (_, _) =>
        {
            if (clean.Busy) return;
            clean.SetBusy(true);
            result.Text = "Windows, RAM sayfalarını tarıyor…";
            try
            {
                ReliefRequested?.Invoke();
                var work = Task.Run(WindowsMemory.CombinePages);
                await Task.WhenAll(work, Task.Delay(ReliefButton.DrainMilliseconds + 120));
                if (!IsDisposed)
                    result.Text = await work;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                if (!IsDisposed) result.Text = "Bellek temizliği tamamlanamadı.";
            }
            finally { if (!clean.IsDisposed) clean.SetBusy(false); }
        };
        relief.Controls.Add(details, 0, 0);
        relief.Controls.Add(clean, 1, 0);
        content.Controls.Add(relief, 0, 3);
        Controls.Add(content);

        foreach (CheckBox checkBox in new[] { cpu, gpu, fps, low1Percent, frameTime, temperatureWarnings })
            checkBox.CheckedChanged += (_, _) => preview.Invalidate();
        corner.SelectedIndexChanged += (_, _) => preview.Invalidate();
        size.ValueChanged += (_, _) => preview.Invalidate();
        transparency.ValueChanged += (_, _) => preview.Invalidate();
        LoadControls(preferences);
    }

    public void SetOverlayState(bool enabled, bool busy, string? message)
    {
        toggle.Enabled = !busy;
        toggle.Text = enabled ? "Göstergeyi kapat" : "Göstergeyi aç";
        toggle.ForeColor = enabled ? Color.FromArgb(83, 229, 180) : DialGauge.TextColor;
        SetNotice(message ?? (enabled ? "Gösterge açık. Oyuna geç." : string.Empty), message is not null);
    }

    public void SetNotice(string message, bool error = false)
    {
        notice.Text = message;
        notice.ForeColor = error ? Color.FromArgb(255, 105, 114) : DialGauge.MutedColor;
    }

    private void LoadControls(OverlayPreferences preferences)
    {
        cpu.Checked = preferences.ShowCpu;
        gpu.Checked = preferences.ShowGpu;
        fps.Checked = preferences.ShowFps;
        low1Percent.Checked = preferences.ShowLow1Percent;
        frameTime.Checked = preferences.ShowFrameTime;
        temperatureWarnings.Checked = preferences.TemperatureWarnings;
        corner.SelectedIndex = (int)preferences.Corner is >= 0 and < 4 ? (int)preferences.Corner : 0;
        size.Value = preferences.SizePercent;
        transparency.Value = 100 - preferences.OpacityPercent;
        foregroundRgb = preferences.TextRgb;
        backgroundRgb = preferences.BackgroundRgb;
        UpdateColorButtons();
        preview.Invalidate();
    }

    private OverlayPreferences ReadControls() => new()
    {
        ShowCpu = cpu.Checked,
        ShowGpu = gpu.Checked,
        ShowFps = fps.Checked,
        ShowLow1Percent = low1Percent.Checked,
        ShowFrameTime = frameTime.Checked,
        TemperatureWarnings = temperatureWarnings.Checked,
        Corner = corner.SelectedIndex is >= 0 and < 4 ? (OverlayCorner)corner.SelectedIndex : OverlayCorner.TopLeft,
        SizePercent = (int)size.Value,
        OpacityPercent = 100 - (int)transparency.Value,
        TextRgb = foregroundRgb,
        BackgroundRgb = backgroundRgb
    };

    private void ChooseColor(bool background)
    {
        OverlayPreferences current = ReadControls();
        using var dialog = new ColorDialog { FullOpen = true, Color = background ? current.BackgroundColor : current.TextColor };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        if (background)
            backgroundRgb = dialog.Color.ToArgb() & 0xFFFFFF;
        else
            foregroundRgb = dialog.Color.ToArgb() & 0xFFFFFF;

        UpdateColorButtons();
        preview.Invalidate();
    }

    private void UpdateColorButtons()
    {
        OverlayPreferences current = ReadControls();
        SetColorButton(foregroundButton, "Yazı rengi", current.TextColor);
        SetColorButton(backgroundButton, "Arka plan rengi", current.BackgroundColor);
    }

    private static void SetColorButton(Button button, string name, Color color)
    {
        button.AccessibleName = name;
        button.Text = $"#{color.ToArgb() & 0xFFFFFF:X6}";
        button.BackColor = color;
        button.ForeColor = color.GetBrightness() >= 0.52f ? Color.Black : Color.White;
        button.FlatAppearance.MouseOverBackColor = color;
        button.FlatAppearance.MouseDownBackColor = color;
    }

    private void PaintPreview(object? sender, PaintEventArgs args)
    {
        OverlayPreferences current = ReadControls();
        Size space = new(preview.ClientSize.Width - 14, preview.ClientSize.Height - 12);
        float dpi = preview.DeviceDpi / 96f;
        Size maximum = OverlayVisual.ScaledSize(current with { SizePercent = OverlayPreferences.MaximumSize }, dpi,
            new Size(int.MaxValue, int.MaxValue));
        float previewScale = maximum.IsEmpty ? dpi : dpi * Math.Min(1,
            Math.Min(space.Width / (float)maximum.Width, space.Height / (float)maximum.Height));
        Size imageSize = OverlayVisual.ScaledSize(current, previewScale, space);
        if (imageSize.IsEmpty)
        {
            TextRenderer.DrawText(args.Graphics, "Ölçüm seçilmedi", Font, preview.ClientRectangle,
                DialGauge.MutedColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        using var image = new Bitmap(imageSize.Width, imageSize.Height);
        using (Graphics graphics = Graphics.FromImage(image))
            visual.Draw(graphics, new Rectangle(Point.Empty, imageSize), current, 69, 83, 120, ThresholdSettings.Default, 94, 8.3);

        const int padX = 7;
        const int padY = 6;
        int x = current.Corner is OverlayCorner.TopRight or OverlayCorner.BottomRight
            ? Math.Max(padX, preview.ClientSize.Width - padX - image.Width)
            : padX;
        int y = current.Corner is OverlayCorner.BottomLeft or OverlayCorner.BottomRight
            ? Math.Max(padY, preview.ClientSize.Height - padY - image.Height)
            : padY;
        var target = new Rectangle(x, y, image.Width, image.Height);
        using var blend = new ImageAttributes();
        blend.SetColorMatrix(new ColorMatrix { Matrix33 = current.OpacityPercent / 100f });
        args.Graphics.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, blend);
    }

    private static TableLayoutPanel Stack(Padding margin)
    {
        var stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = margin };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return stack;
    }

    private static TableLayoutPanel InlineRow()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        return row;
    }

    private static Control SettingRow(string name, Control editor)
    {
        var row = InlineRow();
        row.Margin = new Padding(0, 4, 0, 0);
        row.Controls.Add(new Label { Text = name, AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty }, 0, 0);
        editor.Anchor = AnchorStyles.Right;
        editor.AccessibleName = name;
        row.Controls.Add(editor, 1, 0);
        return row;
    }

    private static Label Heading(string name) => new() { Text = name, AutoSize = true,
        ForeColor = DialGauge.TextColor, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 0, 3) };

    private static CheckBox CreateCheckBox(string name) => new() { Text = name, AutoSize = true, Margin = new Padding(0, 3, 9, 2) };

    private static ComboBox CreateCornerPicker()
    {
        var picker = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Width = 104,
            BackColor = DialGauge.PanelColor,
            ForeColor = DialGauge.TextColor
        };
        picker.Items.AddRange(["Sol üst", "Sağ üst", "Sol alt", "Sağ alt"]);
        picker.SelectedIndex = 0;
        return picker;
    }

    private static NumericUpDown CreateNumber(int minimum, int maximum) => new()
    {
        Minimum = minimum, Maximum = maximum, Increment = 5, Width = 76,
        BackColor = DialGauge.PanelColor, ForeColor = DialGauge.TextColor
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            visual.Dispose();
            tips.Dispose();
        }
        base.Dispose(disposing);
    }
}
