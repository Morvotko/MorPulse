using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace MorPulse;

internal static class DashboardIcon
{
    private static readonly Color Purple = Color.FromArgb(157, 124, 244);
    private static readonly Color PurpleBright = Color.FromArgb(182, 156, 255);
    private static readonly Color HotRed = Color.FromArgb(244, 63, 94);
    private static readonly Color Ink = Color.FromArgb(8, 10, 15);
    private static readonly Color Surface = Color.FromArgb(20, 24, 36);
    private static readonly Color Border = Color.FromArgb(53, 48, 77);
    private static readonly Color Track = Color.FromArgb(34, 41, 58);
    private static readonly Color White = Color.FromArgb(241, 245, 249);

    public static Bitmap Draw(int size, string? number = null, bool hot = false)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(size / 64f, size / 64f);

        using var shell = new GraphicsPath();
        shell.AddArc(2, 2, 28, 28, 180, 90);
        shell.AddArc(34, 2, 28, 28, 270, 90);
        shell.AddArc(34, 34, 28, 28, 0, 90);
        shell.AddArc(2, 34, 28, 28, 90, 90);
        shell.CloseFigure();
        using var surface = new LinearGradientBrush(new RectangleF(2, 2, 60, 60), Surface, Ink, 90);
        using var edge = new Pen(Border, 2);
        g.FillPath(surface, shell);
        g.DrawPath(edge, shell);

        if (number is null)
            DrawDial(g);
        else
            DrawTemperature(g, number, hot);

        return bitmap;
    }

    private static void DrawDial(Graphics g)
    {
        var arc = new RectangleF(11, 11, 42, 42);
        using var track = new Pen(Track, 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var active = new Pen(Purple, 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(track, arc, 150, 240);
        g.DrawArc(active, arc, 150, 185);

        PointF[] pulse =
        [
            new(16, 34),
            new(24, 34),
            new(28, 23),
            new(34, 43),
            new(38, 29),
            new(42, 34),
            new(48, 34)
        ];
        using var line = new Pen(White, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(line, pulse);
    }

    private static void DrawTemperature(Graphics g, string number, bool hot)
    {
        Color accent = hot ? HotRed : PurpleBright;
        using var rim = new Pen(accent, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(rim, new RectangleF(10, 10, 44, 33), 216, 108);

        using var font = new Font("Segoe UI", number.Length > 2 ? 30 : 38, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(hot ? HotRed : White);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.DrawString(number, font, brush, new RectangleF(0, 17, 64, 40), format);
    }
}
