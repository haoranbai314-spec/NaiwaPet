using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Parade
{
    bool waiting;
    void Go()
    {
        try
        {
            if (d.N() != frame.Length)
                throw new Exception("桌面图标已变化，请重新打开。");
            d.Save();
            active = true;
            d.Grid(0);
            if (audible)
            {
                laugh.Load();
                laugh.PlayLooping();
            }
            if (hunt)
            {
                waiting = false;
                trail.ask = false;
                watch.Restart();
                timer.Start();
            }
        }
        catch (Exception e)
        {
            Abort(e.Message);
        }
    }
    void Stage()
    {
        Plan();
        trail.coords = frame;
        HuntFrame(0);
        trail.MouseClick += (s, e) =>
        {
            if (!waiting)
                return;
            if (trail.yes.Contains(e.Location))
                Go();
            else if (trail.no.Contains(e.Location))
                Abort(null);
        };
        trail.MouseMove += (s, e) =>
        {
            trail.Cursor = waiting && (trail.yes.Contains(e.Location) || trail.no.Contains(e.Location))
                               ? Cursors.Hand
                               : Cursors.Default;
        };
    }
}
partial class Trail
{
    public bool ask;
    public Rectangle yes { get; set; }
    public Rectangle no { get; set; }
    static void Pill(Graphics g, Rectangle r, int rad, Color c)
    {
        using (var p = new GraphicsPath()) using (var b = new SolidBrush(c))
        {
            int z = rad * 2;
            p.AddArc(r.Left, r.Top, z, z, 180, 90);
            p.AddArc(r.Right - z, r.Top, z, z, 270, 90);
            p.AddArc(r.Right - z, r.Bottom - z, z, z, 0, 90);
            p.AddArc(r.Left, r.Bottom - z, z, z, 90, 90);
            p.CloseFigure();
            g.FillPath(b, p);
        }
    }
    void Bubble(Graphics g)
    {
        int w = (int)(unit * 2.35), h = (int)(unit * 1.14), x = door.X - Left - w / 2, y = door.Y - Top - unit - h - 12;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var box = new Rectangle(x, y, w, h);
        for (int i = 6; i > 0; i--)
        {
            var r = box;
            r.Inflate(i, i);
            r.Offset(0, 4);
            Pill(g, r, w / 16 + i, Color.FromArgb(15, 0, 0, 0));
        }
        Pill(g, box, w / 16, Color.FromArgb(255, 251, 249, 245));
        g.FillPolygon(Brushes.FloralWhite,
                      new Point[] { new Point(x + w / 2, y + h - 1), new Point(x + w / 2 + 14, y + h + 14),
                                    new Point(x + w / 2 + 23, y + h - 1) });
        yes = new Rectangle(x + w / 7, y + 62 * h / 100, 43 * w / 100, 27 * h / 100);
        no = new Rectangle(x + 61 * w / 100, yes.Y, w / 4, yes.Height);
        Pill(g, yes, yes.Height / 2, Color.FromArgb(105, 158, 63));
        Pill(g, no, no.Height / 2, Color.Gainsboro);
        using (var f = new Font("Microsoft YaHei UI", w * .051f, FontStyle.Bold, GraphicsUnit.Pixel)) using (
            var fmt = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            g.DrawString("要不要整理桌面呀？", f, Brushes.Black, new Rectangle(x, y + h / 12, w, h / 4), fmt);
            g.DrawString("让我把图标全吃掉排整齐～", f, Brushes.Black, new Rectangle(x, y + h / 3, w, h / 4), fmt);
            g.DrawString("来吧，开吃！", f, Brushes.White, yes, fmt);
            g.DrawString("算了", f, Brushes.DimGray, no, fmt);
        }
    }
}
