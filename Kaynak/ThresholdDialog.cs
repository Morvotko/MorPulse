namespace MorPulse;

internal sealed class ThresholdDialog : Form
{
    private readonly Font dialogFont = new("Segoe UI", 10);
    private readonly NumericUpDown cpu;
    private readonly NumericUpDown gpu;
    private readonly string path;

    public ThresholdSettings Settings { get; private set; }

    public ThresholdDialog(ThresholdSettings settings, string path)
    {
        Settings = settings;
        this.path = path;
        Text = "Sıcaklık eşikleri";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(310, 148);
        Font = dialogFont;

        var layout = new TableLayoutPanel
        {
            Padding = new Padding(14),
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        cpu = AddField(layout, 0, "CPU uyarı eşiği (°C)", settings.Cpu);
        gpu = AddField(layout, 1, "GPU uyarı eşiği (°C)", settings.Gpu);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, 8, 0, 0)
        };
        Button save = MonitorWindow.CreateButton("Kaydet", Save);
        Button cancel = MonitorWindow.CreateButton("İptal", Close);
        cancel.DialogResult = DialogResult.Cancel;
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        layout.Controls.Add(actions, 0, 2);
        layout.SetColumnSpan(actions, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private static NumericUpDown AddField(TableLayoutPanel layout, int row, string label, int value)
    {
        layout.Controls.Add(new Label { Text = label, Anchor = AnchorStyles.Left, AutoSize = true }, 0, row);
        var input = new NumericUpDown
        {
            AccessibleName = label,
            Minimum = ThresholdSettings.Minimum,
            Maximum = ThresholdSettings.Maximum,
            Value = value,
            Width = 70
        };
        layout.Controls.Add(input, 1, row);
        return input;
    }

    private void Save()
    {
        var next = new ThresholdSettings((int)cpu.Value, (int)gpu.Value);
        try
        {
            next.Save(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Eşikler kaydedilemedi.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Settings = next;
        DialogResult = DialogResult.OK;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            dialogFont.Dispose();
    }
}
