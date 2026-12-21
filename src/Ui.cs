using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HuaDiao
{
    public static class Palette
    {
        public static readonly Color BgTop = Color.FromArgb(248, 246, 240);
        public static readonly Color BgBottom = Color.FromArgb(242, 238, 230);
        public static readonly Color Bg = Color.FromArgb(245, 242, 235);
        public static readonly Color Surface = Color.FromArgb(255, 254, 251);
        public static readonly Color SurfaceHover = Color.FromArgb(255, 255, 253);
        public static readonly Color CompletedSurface = Color.FromArgb(241, 238, 231);
        public static readonly Color CompletedHover = Color.FromArgb(243, 240, 234);
        public static readonly Color Ink = Color.FromArgb(38, 35, 31);
        public static readonly Color InkStrong = Color.FromArgb(43, 40, 36);
        public static readonly Color InkSoft = Color.FromArgb(74, 69, 62);
        public static readonly Color Muted = Color.FromArgb(134, 127, 116);
        public static readonly Color Faint = Color.FromArgb(169, 161, 148);
        public static readonly Color Placeholder = Color.FromArgb(172, 164, 151);
        public static readonly Color Line = Color.FromArgb(228, 222, 211);
        public static readonly Color LineStrong = Color.FromArgb(204, 195, 181);
        public static readonly Color CompletedBorder = Color.FromArgb(225, 219, 208);
        public static readonly Color Accent = Color.FromArgb(212, 87, 67);
        public static readonly Color AccentDark = Color.FromArgb(187, 70, 54);
        public static readonly Color Slash = Color.FromArgb(211, 81, 62);
        public static readonly Color InkHover = Color.FromArgb(57, 52, 46);
        public static readonly Color DisabledBg = Color.FromArgb(234, 229, 219);
        public static readonly Color DisabledText = Color.FromArgb(171, 163, 150);
        public static readonly Color GroupBg = Color.FromArgb(242, 238, 230);
        public static readonly Color RingTrack = Color.FromArgb(228, 222, 211);
        public static readonly Color SageDot = Color.FromArgb(118, 149, 121);
        public static readonly Color Danger = Color.FromArgb(198, 75, 58);
        public static readonly Color ToastBg = Color.FromArgb(39, 36, 32);
        public static readonly Color ToastText = Color.FromArgb(250, 246, 239);
        public static readonly Color ToastAction = Color.FromArgb(255, 173, 151);
        public static readonly Color ToastActionHover = Color.FromArgb(255, 214, 200);
        public static readonly Color MenuBorder = Color.FromArgb(216, 209, 196);
        public static readonly Color WindowBorder = Color.FromArgb(219, 212, 200);

        private static readonly Color[] HighText = { Color.FromArgb(195, 75, 56), Color.FromArgb(156, 106, 26), Color.FromArgb(79, 110, 87) };
        private static readonly Color[] HighBg = { Color.FromArgb(251, 234, 230), Color.FromArgb(250, 241, 222), Color.FromArgb(233, 240, 233) };
        private static readonly Color[] HighBorder = { Color.FromArgb(240, 206, 197), Color.FromArgb(232, 212, 175), Color.FromArgb(202, 217, 204) };
        private static readonly Color[] SoftText = { Color.FromArgb(197, 143, 132), Color.FromArgb(184, 154, 102), Color.FromArgb(128, 151, 134) };

        public static Color PriorityText(int p) { return HighText[ClampPriority(p)]; }
        public static Color PriorityBg(int p) { return HighBg[ClampPriority(p)]; }
        public static Color PriorityBorder(int p) { return HighBorder[ClampPriority(p)]; }
        public static Color PrioritySoftText(int p) { return SoftText[ClampPriority(p)]; }

        public static readonly Color CompletedPillBg = Color.FromArgb(232, 227, 217);
        public static readonly Color CompletedPillBorder = Color.FromArgb(222, 216, 204);
        public static readonly Color CompletedPillText = Color.FromArgb(150, 143, 131);
        public static readonly Color CompletedText = Color.FromArgb(148, 141, 130);

        private static int ClampPriority(int p)
        {
            if (p < 0) return 0;
            if (p > 2) return 2;
            return p;
        }

        public static int ToColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }
    }

    public static class Gfx
    {
        public const TextFormatFlags SingleLineLeft = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        public const TextFormatFlags SingleLineCenter = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        public static void HighQuality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.CompositingQuality = CompositingQuality.HighQuality;
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Max(0.1f, radius * 2f);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0.2f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRounded(Graphics g, Brush brush, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using (GraphicsPath p = RoundedRect(rect, radius)) g.FillPath(brush, p);
        }

        public static void FillRounded(Graphics g, Color color, RectangleF rect, float radius)
        {
            using (SolidBrush b = new SolidBrush(color)) FillRounded(g, b, rect, radius);
        }

        public static void DrawRounded(Graphics g, Pen pen, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            float inset = pen.Width / 2f;
            RectangleF r = new RectangleF(rect.X + inset, rect.Y + inset, rect.Width - pen.Width, rect.Height - pen.Width);
            float rad = Math.Max(0.1f, radius - inset);
            using (GraphicsPath p = RoundedRect(r, rad)) g.DrawPath(pen, p);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Size Measure(Graphics g, string text, Font font, TextFormatFlags flags)
        {
            return TextRenderer.MeasureText(
                g, text ?? string.Empty, font, new Size(10000, 10000),
                flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        public static void Draw(Graphics g, string text, Font font, RectangleF rect, Color color, TextFormatFlags flags)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            TextRenderer.DrawText(
                g, text ?? string.Empty, font, Rectangle.Round(rect), color,
                flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        public static void DrawSoftShadow(Graphics g, RectangleF r, float radius, float strength)
        {
            if (strength <= 0) return;
            using (SolidBrush b1 = new SolidBrush(Color.FromArgb((int)(12 * strength), 55, 45, 32)))
                FillRounded(g, b1, new RectangleF(r.X, r.Y + 2.5f, r.Width, r.Height), radius);
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb((int)(8 * strength), 55, 45, 32)))
                FillRounded(g, b2, new RectangleF(r.X + 2f, r.Y + 4.5f, r.Width - 4f, r.Height), radius - 1f);
        }

        // 标题栏与空状态共用的小标志：深色圆角纸张 + 米白横线 + 珊瑚斜杠
        public static void DrawBrandMark(Graphics g, RectangleF r)
        {
            using (GraphicsPath p = RoundedRect(r, r.Width * 0.29f))
            using (LinearGradientBrush b = new LinearGradientBrush(
                new PointF(r.X, r.Y), new PointF(r.X, r.Bottom),
                Color.FromArgb(49, 45, 40), Color.FromArgb(30, 28, 25)))
                g.FillPath(b, p);

            float lineH = r.Height * 0.075f;
            using (SolidBrush cream = new SolidBrush(Color.FromArgb(245, 240, 230)))
            {
                FillRounded(g, cream, new RectangleF(r.X + r.Width * 0.27f, r.Y + r.Height * 0.31f, r.Width * 0.36f, lineH), lineH / 2f);
                FillRounded(g, cream, new RectangleF(r.X + r.Width * 0.27f, r.Y + r.Height * 0.53f, r.Width * 0.24f, lineH), lineH / 2f);
            }
            using (Pen slash = new Pen(Color.FromArgb(238, 102, 82), Math.Max(1.5f, r.Width * 0.105f)))
            {
                slash.StartCap = LineCap.Round;
                slash.EndCap = LineCap.Round;
                g.DrawLine(slash, r.X + r.Width * 0.22f, r.Y + r.Height * 0.20f, r.X + r.Width * 0.80f, r.Y + r.Height * 0.83f);
            }
        }
    }

    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Margins
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

        public static void ApplyWindowChrome(IntPtr hwnd, bool shadow)
        {
            try
            {
                int round = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
                int border = Palette.ToColorRef(Palette.WindowBorder);
                DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(int));
                if (shadow)
                {
                    Margins m = new Margins();
                    m.Bottom = 1;
                    DwmExtendFrameIntoClientArea(hwnd, ref m);
                }
            }
            catch
            {
            }
        }
    }
}