using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace SicaklikGosterge;

internal static class DashboardIcon
{
    private static readonly Color Mint = Color.FromArgb(83, 229, 180);
    private static readonly Color Amber = Color.FromArgb(255, 183, 89);
    private static readonly Color Ink = Color.FromArgb(10, 16, 25);
    private static readonly Color White = Color.FromArgb(237, 243, 251);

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
        using var surface = new LinearGradientBrush(new RectangleF(2, 2, 60, 60),
            Color.FromArgb(31, 45, 63), Ink, 90);
        using var edge = new Pen(Color.FromArgb(65, 89, 112), 2);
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
        var arc = new RectangleF(11, 13, 42, 42);
        using var track = new Pen(Color.FromArgb(68, 91, 114), 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var active = new Pen(Mint, 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var warm = new Pen(Amber, 4.5f) { EndCap = LineCap.Round };
        g.DrawArc(track, arc, 150, 240);
        g.DrawArc(active, arc, 150, 148);
        g.DrawArc(warm, arc, 340, 50);

        using var needle = new Pen(White, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(needle, 31, 37, 42, 23);
        using var hub = new SolidBrush(Mint);
        g.FillEllipse(hub, 28, 32, 8, 8);
    }

    private static void DrawTemperature(Graphics g, string number, bool hot)
    {
        Color accent = hot ? Amber : Mint;
        using var rim = new Pen(accent, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(rim, new RectangleF(10, 10, 44, 33), 216, 108);

        using var font = new Font("Segoe UI", number.Length > 2 ? 30 : 38, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(hot ? Amber : White);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.DrawString(number, font, brush, new RectangleF(0, 17, 64, 40), format);
    }
}
