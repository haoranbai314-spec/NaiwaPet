using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

// A standalone sample skin. No downloads or third-party media are required.
class Sample
{
    static Color ink = Color.FromArgb(31, 53, 67);
    static void Pet(Graphics g, int pose, int step)
    {
        var save = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool crawl = pose == 4, fly = pose == 5, crouch = pose == 6;
        float stride = step == 1 ? 0 : step == 0 ? -16 : 16;
        if (crawl || fly)
        {
            g.TranslateTransform(50, fly ? 50 : 62);
            g.RotateTransform(80);
            g.TranslateTransform(-50, -50);
        }
        if (crouch)
            g.TranslateTransform(0, 20);
        using (var limb = new Pen(ink, 7))
        {
            limb.StartCap = limb.EndCap = LineCap.Round;
            for (int i = -1; i <= 1; i += 2)
            {
                float foot = 50 + i * 14 + stride;
                g.DrawLine(limb, 50 + i * 10, 64, foot, crouch ? 70 : 88);
                g.DrawLine(limb, foot, crouch ? 70 : 88, foot + 5, crouch ? 70 : 88);
                g.DrawLine(limb, 50 + i * 23, 47, 50 + i * 32, (pose == 1 || fly) ? 19 : 57 + i * stride * .45f);
            }
            using (var shell = new LinearGradientBrush(new Point(0, 8), new Point(0, 78), Color.Aquamarine, Color.Teal))
            {
                g.FillEllipse(shell, 21, 9, 58, 69);
                g.FillEllipse(Brushes.Ivory, 31, 41, 38, 32);
                for (int i = -1; i <= 1; i += 2)
                {
                    g.FillEllipse(shell, 30 + (i + 1) * 13, 4, 14, 17);
                    g.FillEllipse(Brushes.Black, 33 + (i + 1) * 13, 9, 8, 9);
                    g.FillEllipse(Brushes.White, 34 + (i + 1) * 13, 10, 3, 3);
                }
                using (var mouth = new Pen(ink, 2)) g.DrawArc(mouth, 43, 21, 14, 9, 5, 170);
            }
            if (pose == 2 || pose == 3)
                foreach (int i in new int[] { -1, 1 })
                {
                    g.DrawLine(limb, 50 + i * 22, 51, 50 + i * (pose == 3 ? 3 : 13), 43);
                }
        }
        g.Restore(save);
    }
    static void Sheet(string name, int cols, int rows, int size, int[] poses)
    {
        using (var b = new Bitmap(cols * size, rows * size)) using (var g = Graphics.FromImage(b))
        {
            for (int j = 0; j < poses.Length; j++)
            {
                g.ResetTransform();
                g.TranslateTransform(j % cols * size, j / cols * size);
                g.ScaleTransform(size / 100f, size / 100f);
                Pet(g, poses[j], j % 3);
            }
            b.Save(name + ".png", ImageFormat.Png);
        }
    }
    static void Main()
    {
        Sheet("hd", 2, 2, 627, new[] { 0, 1, 2, 3 });
        Sheet("jumpframes", 2, 2, 627, new[] { 6, 6, 1, 1 });
        Sheet("run", 3, 2, 512, new[] { 0, 0, 0, 0, 0, 0 });
        File.Copy("run.png", "clean.png", true);
        Sheet("action", 3, 2, 512, new[] { 0, 0, 0, 0, 5, 5 });
        Sheet("crawl", 2, 2, 512, new[] { 4, 4, 4, 4 });
        using (var b = new Bitmap(627, 1024)) using (var g = Graphics.FromImage(b))
        {
            g.TranslateTransform(35, 55);
            g.ScaleTransform(5.6f, 9.15f);
            Pet(g, 0, 1);
            b.Save("turn.png", ImageFormat.Png);
        }
        using (var b = new Bitmap(1920, 1080)) using (var g = Graphics.FromImage(b)) using (
            var bg = new LinearGradientBrush(new Point(0, 0), new Point(800, 1080), Color.MidnightBlue, Color.DarkCyan))
        {
            g.FillRectangle(bg, 0, 0, 1920, 1080);
            b.Save("wall.png", ImageFormat.Png);
        }
        using (var w = new BinaryWriter(File.Create("laugh.wav")))
        {
            int n = 44100;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + 2 * n);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(22050);
            w.Write(44100);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(2 * n);
            for (int i = 0; i < n; i++)
            {
                double t = i / 22050.0;
                w.Write((short)(t < .4 ? 3000 * Math.Sin(2 * Math.PI * (392 + 240 * t) * t) * Math.Sin(Math.PI * t / .4)
                                       : 0));
            }
        }
    }
}
