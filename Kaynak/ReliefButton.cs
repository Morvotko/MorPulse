using System.Drawing.Drawing2D;

namespace SicaklikGosterge;

internal sealed class ReliefButton : Button
{
    private readonly System.Windows.Forms.Timer animation = new() { Interval = 33 };
    internal const int DrainMilliseconds = 1000;
    private readonly System.Diagnostics.Stopwatch elapsed = new();
    public bool Busy { get; private set; }

    public ReliefButton()
    {
        AccessibleName = "Arka planı rahatlat";
        AccessibleDescription = "Windows genelinde yinelenen RAM sayfalarını birleştirir.";
        FlatStyle = FlatStyle.Flat;
        Size = new Size(52, 52);
        Margin = Padding.Empty;
        Anchor = AnchorStyles.Right;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        animation.Tick += (_, _) =>
        {
            if (elapsed.ElapsedMilliseconds >= DrainMilliseconds) animation.Stop();
            Invalidate();
        };
    }

    public void SetBusy(bool busy)
    {
        Busy = busy;
        Enabled = !busy;
        if (busy) elapsed.Restart();
        else elapsed.Reset();
        animation.Enabled = busy;
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width < 1 || Height < 1) return;
        using var path = new GraphicsPath();
        path.AddEllipse(ClientRectangle);
        var previous = Region;
        Region = new Region(path);
        previous?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Width / 52f, Height / 52f);
        using var fill = new SolidBrush(Color.FromArgb(23, 54, 52));
        using var rim = new Pen(Focused && ShowFocusCues ? Color.White : Color.FromArgb(60, 124, 107), 1.5f);
        using var ink = new Pen(Color.FromArgb(104, 237, 191), 2.6f) { LineJoin = LineJoin.Round, EndCap = LineCap.Round };
        g.FillEllipse(fill, 1, 1, 50, 50);
        if (Busy)
        {
            float progress = Math.Min(1f, elapsed.ElapsedMilliseconds / (float)DrainMilliseconds);
            float surface = 1 + 50 * progress * progress * (3 - 2 * progress);
            var state = g.Save();
            g.SetClip(new RectangleF(0, surface, 52, 52 - surface));
            using var liquid = new SolidBrush(ink.Color);
            g.FillEllipse(liquid, 1, 1, 50, 50);
            g.Restore(state);
        }
        else
        {
            g.DrawArc(ink, 16, 16, 20, 20, 0, 315);
            g.DrawLines(ink, new Point[] { new(33, 14), new(34, 20), new(28, 20) });
        }
        g.DrawEllipse(rim, 1, 1, 50, 50);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) animation.Dispose();
        base.Dispose(disposing);
    }
}
