using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// 生成多尺寸应用图标：深色圆角纸张 + 米白待办横线 + 珊瑚色斜杠
public static class IconGen
{
    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        GraphicsPath p = new GraphicsPath();
        float d = radius * 2f;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static Bitmap Render(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float k = size / 256f;

            RectangleF body = new RectangleF(12f * k, 12f * k, 232f * k, 232f * k);
            using (GraphicsPath path = RoundRect(body, 58f * k))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    new PointF(0, 12f * k), new PointF(0, 244f * k),
                    Color.FromArgb(255, 48, 45, 40), Color.FromArgb(255, 29, 27, 24)))
                {
                    g.FillPath(bg, path);
                }
                if (size >= 32)
                {
                    using (Pen inner = new Pen(Color.FromArgb(42, 255, 248, 235), Math.Max(1f, 2.4f * k)))
                        g.DrawPath(inner, path);
                }
            }

            // 三条待办横线
            float[] ys = { 72f, 118f, 164f };
            float[] ws = { 118f, 76f, 100f };
            for (int i = 0; i < 3; i++)
            {
                RectangleF line = new RectangleF(64f * k, ys[i] * k, ws[i] * k, 18f * k);
                using (GraphicsPath lp = RoundRect(line, 9f * k))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 245, 240, 230)))
                    g.FillPath(b, lp);
            }

            // 左上到右下的珊瑚色斜杠
            using (Pen slash = new Pen(Color.FromArgb(255, 234, 98, 78), 25f * k))
            {
                slash.StartCap = LineCap.Round;
                slash.EndCap = LineCap.Round;
                g.DrawLine(slash, 52f * k, 46f * k, 204f * k, 210f * k);
            }
        }
        return bmp;
    }

    public static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: IconGen <output.ico>");
            Environment.Exit(2);
        }
        string output = args[0];
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        List<byte[]> frames = new List<byte[]>();
        foreach (int size in sizes)
        {
            using (Bitmap bmp = Render(size))
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                frames.Add(ms.ToArray());
            }
        }

        using (FileStream fs = new FileStream(output, FileMode.Create, FileAccess.Write))
        using (BinaryWriter w = new BinaryWriter(fs))
        {
            w.Write((ushort)0); // reserved
            w.Write((ushort)1); // icon
            w.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                w.Write((byte)(s >= 256 ? 0 : s));
                w.Write((byte)(s >= 256 ? 0 : s));
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write((ushort)1);
                w.Write((ushort)32);
                w.Write((uint)frames[i].Length);
                w.Write((uint)offset);
                offset += frames[i].Length;
            }
            foreach (byte[] frame in frames) w.Write(frame);
        }
        Console.WriteLine("icon written: " + output);
    }
}