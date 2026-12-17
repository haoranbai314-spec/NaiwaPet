using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Parade
{
    Bitmap[] bloated = new Bitmap[33];
    void StandingBelly(Graphics g)
    {
        int k = (int)Math.Round(insideCount * 32.0 / goal.Length);
        if (k == 0)
        {
            HD(g, 0, 0);
            return;
        }
        if (bloated[k] == null)
        {
            const int w = 460;
            double f = k / 32.0;
            var bm = new Bitmap(w, w, PixelFormat.Format32bppPArgb);
            using (var gr = Graphics.FromImage(bm))
            {
                gr.InterpolationMode = InterpolationMode.HighQualityBicubic;
                gr.ScaleTransform(w / 218f, w / 218f);
                gr.TranslateTransform(13, 6);
                HD(gr, 0, 0);
            }
            var data = bm.LockBits(new Rectangle(0, 0, w, w), ImageLockMode.ReadWrite, bm.PixelFormat);
            int[] a = new int[w * w], b = new int[w * w];
            Marshal.Copy(data.Scan0, a, 0, a.Length);
            Array.Copy(a, b, a.Length);
            for (int y = 112; y < 385; y++)
            {
                double t = (y - 249) / 133.0;
                double v = f * Math.Pow(Math.Max(0, 1 - t * t), 1.6);
                for (int x = 24; x < 436; x++)
                {
                    double u = (x - 230) / 196.0;
                    double stretch = 1 + v * (.54 - .25 * u * u);
                    double srcX = 230 + (x - 230) / stretch;
                    double srcY = 233 + (y - 233) / (1 + .32 * v * Math.Max(0, 1 - u * u));
                    b[y * w + x] = a[(int)Math.Round(srcY) * w + (int)Math.Round(srcX)];
                }
            }
            Marshal.Copy(b, 0, data.Scan0, b.Length);
            bm.UnlockBits(data);
            using (var gr = Graphics.FromImage(bm))
            {
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                for (int j = 0; j < 16; j++)
                    using (var brush = new SolidBrush(Color.FromArgb((int)(10 * f), 248, 78, 40)))
                    {
                        gr.FillEllipse(brush, 181 + j, 75 + j / 2, 36 - 2 * j, 19 - j);
                        gr.FillEllipse(brush, 243 + j, 75 + j / 2, 36 - 2 * j, 19 - j);
                    }
                if (k > 21)
                {
                    float y = 64 + (k - 21) * 1.5f;
                    using (var drop = new SolidBrush(Color.FromArgb(210, 148, 222, 255)))
                        gr.FillEllipse(drop, 276, y, 11, 18);
                    gr.FillEllipse(Brushes.White, 278, y + 3, 4, 6);
                }
            }
            bloated[k] = bm;
        }
        g.DrawImage(bloated[k], new Rectangle(-13, -6, 218, 218));
    }
}
