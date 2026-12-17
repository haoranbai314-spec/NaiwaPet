using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
partial class Parade
{
    public bool hunt;
    Image crawl = Image.FromStream(typeof(Desk).Assembly.GetManifestResourceStream("crawl.png"));
    void Crawl(Graphics g, double t, bool left)
    {
        if (left)
        {
            g.TranslateTransform(192, 0);
            g.ScaleTransform(-1, 1);
        }
        int k = (int)(t * 10) % 4, w = crawl.Width / 2, h = crawl.Height / 2;
        using (var attr = new System.Drawing.Imaging.ImageAttributes())
        {
            var mat = new System.Drawing.Imaging.ColorMatrix();
            mat.Matrix33 = 1.08f;
            mat.Matrix43 = -.07f;
            attr.SetColorMatrix(mat);
            g.DrawImage(crawl, new Rectangle(-7, 80, 206, 113), k % 2 * w, k / 2 * h, w, h, GraphicsUnit.Pixel, attr);
        }
    }
    List<Point> route = new List<Point>();
    List<double> dist = new List<double>();
    int[] rank;
    double[] eaten;
    double length, gap;
    Point home;
    bool low, leftward;
    static double Len(Point a, Point b)
    {
        return Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    }
    void AddNode(Point p)
    {
        if (route.Count > 0)
            length += Math.Max(1, Len(route[route.Count - 1], p));
        route.Add(p);
        dist.Add(length);
    }
    Point[] scattered;
    void Plan()
    {
        int n = frame.Length;
        rank = new int[n];
        eaten = new double[n];
        gap = d.step.X * .61;
        home = new Point(area.Left + (int)(area.Width * .79), area.Top + (int)(area.Height * .71));
        scattered = new Point[n];
        int cols = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(n * area.Width / (double)area.Height)));
        int rows = (n + cols - 1) / cols;
        int[] order = new int[n];
        for (int j = 0; j < n; j++)
        {
            int k = rng.Next(j + 1);
            order[j] = order[k];
            order[k] = j;
        }
        double dx = (area.Width - d.step.X * .9) / cols, dy = (area.Height - d.step.Y * .7) / rows;
        for (int j = 0; j < n; j++)
        {
            int x = j % cols, y = j / cols;
            var p = new Point(area.Left + (int)(dx * (x + .30 + rng.NextDouble() * .52) + d.step.X * .18),
                              area.Top + (int)(dy * (y + .1 + rng.NextDouble() * .62)));
            if (Math.Abs(p.X - home.X) < Width * 1.55 && Math.Abs(p.Y - home.Y) < Width * 1.12)
                p.X -= Width * 2;
            scattered[order[j]] = p;
        }
        AddNode(home);
        var pool = new List<int>();
        for (int j = 0; j < n; j++)
            pool.Add(j);
        Point here = home;
        double vx = 0, vy = 1;
        while (pool.Count > 0)
        {
            int id = -1;
            double best = double.MaxValue;
            foreach (int j in pool)
            {
                var z = scattered[j];
                double score =
                    Len(z, here) * (.85 + rng.NextDouble() * .33) - .58 * ((z.X - here.X) * vx + (z.Y - here.Y) * vy);
                if (score < best)
                {
                    id = j;
                    best = score;
                }
            }
            Point end = scattered[id];
            double span = Math.Max(1, Len(here, end));
            var control = new Point(here.X + (int)(vx * span * .32), here.Y + (int)(vy * span * .32));
            int parts = Math.Max(6, (int)(span / 10));
            for (int k = 1; k <= parts; k++)
            {
                double u = k / (double)parts;
                Point q = Mix(Mix(here, control, u), Mix(control, end, u), u);
                q.X = Math.Max(area.Left + 32, Math.Min(area.Right - 92, q.X));
                q.Y = Math.Max(area.Top + 5, Math.Min(area.Bottom - 120, q.Y));
                AddNode(q);
                for (int m = pool.Count - 1; m >= 0; m--)
                {
                    int j = pool[m];
                    if (Len(q, scattered[j]) < d.step.X * .29 || k == parts && j == id)
                    {
                        rank[j] = n - pool.Count;
                        eaten[j] = length;
                        pool.RemoveAt(m);
                    }
                }
            }
            double v = Math.Max(1, Len(end, control));
            vx = (end.X - control.X) / v;
            vy = (end.Y - control.Y) / v;
            here = end;
        }
        AddNode(new Point(home.X - Width * 2, home.Y));
        AddNode(home);
        trail.hidden = new bool[n];
        trail.door = home;
        trail.unit = Width;
    }
    Point Along(double x)
    {
        if (x <= 0)
            return home;
        if (x >= length)
            return home;
        int k = dist.BinarySearch(x);
        if (k >= 0)
            return route[k];
        k = ~k;
        return Mix(route[k - 1], route[k], (x - dist[k - 1]) / (dist[k] - dist[k - 1]));
    }
    const double ReleaseAt = 24.18, Interval = .155, Glide = .83;
    double LastLanding
    {
        get {
            return ReleaseAt + (goal.Length - 1) * Interval + Glide;
        }
    }
    double Finish
    {
        get {
            return LastLanding + 1.25;
        }
    }
    Point LaunchSpot()
    {
        return Bound(new Point(area.Right - Width - 18, area.Top + (int)(area.Height * .41)));
    }
    void Deliver(double t)
    {
        Point rear = LaunchSpot();
        rear.Offset((int)(Width * .19) - d.step.X / 6, (int)(Height * .57) - d.step.Y / 6);

        for (int i = 0; i < goal.Length; i++)
        {
            double u = (t - ReleaseAt - i * Interval) / Glide;
            trail.hidden[i] = u < 0;
            if (u < 0)
            {
                frame[i] = home;
                continue;
            }
            if (u >= 1)
            {
                frame[i] = goal[i];
                continue;
            }
            Point lip = new Point(rear.X - Width / 2, rear.Y - 8);
            double v = Math.Max(0, (u - .12) / .88);
            Point p = u < .12 ? Mix(rear, lip, u / .12) : Mix(lip, goal[i], v * (1.55 - .55 * v));
            p.Y -= (int)(Math.Min(Width * .78, Math.Max(0, p.Y - area.Top)) * Math.Sin(Math.PI * v));
            frame[i] = p;
        }
    }
    int insideCount;
    Point HuntFrame(double t)
    {
        insideCount = 0;
        double s = length * Math.Max(0, Math.Min(1, (t - 1.6) / 17.4));
        double drain = Math.Max(0, (t - 19) / 4.3) * (frame.Length + 1) * gap;
        Point q = Along(s), prev = Along(s - 28), nextPoint = Along(s + 28);
        if (Math.Abs(nextPoint.X - prev.X) > 3)
            leftward = nextPoint.X < prev.X;
        low = t >= 1.6 && t < 19 && (t < 2.8 || (t - 1.6) % 4.1 < 1.17);
        trail.lid = E(t / .64) * (1 - E((t - LastLanding - .48) / .58));
        for (int j = 0; j < frame.Length; j++)
        {
            double delay = gap * (rank[j] + 1);
            double delta = s - eaten[j] + drain;
            trail.hidden[j] = drain >= delay;
            if (trail.hidden[j])
            {
                frame[j] = home;
                insideCount++;
            }
            else if (delta <= 0)
                frame[j] = Mix(d.orig[j], scattered[j], E(t / .64));
            else
            {
                double offset = delay * E((s - eaten[j]) / Math.Max(300, delay * 1.35));
                Point spot = Along(s - offset);
                if (t >= 18.75)
                {
                    double remain = delay - drain;
                    Point line = Along(length - remain);
                    double weight = E((t - 18.75) / .55);
                    spot = Mix(spot, line, weight);
                }
                frame[j] = Mix(scattered[j], spot, E(delta / 65));
            }
        }
        if (t >= ReleaseAt)
            Deliver(t);
        int cx = q.X + d.step.X / 6, cy = q.Y + d.step.Y / 6;
        Point head = Bound(new Point(cx - Width / 2, cy - (int)(Height * (t < 1.6 || t >= 19 ? .90
                                                                          : low              ? .68
                                                                                             : .55))));
        if (t > 23.32)
        {
            double v = E((t - 23.32) / .64) * (1 - E((t - LastLanding + .56) / .56));
            head = Mix(head, LaunchSpot(), v);
            head.Y -= (int)(Height * .62 * 4 * v * (1 - v));
        }
        return Bound(head);
    }
    void HuntPose(Graphics g)
    {
        if (phase >= 23.32 && phase < LastLanding)
        {
            if (phase < 23.96 || phase > LastLanding - .56)
            {
                DrawStep(g, (int)(phase * 11) % 4, true, phase > LastLanding - .56);
                return;
            }
            double beat = Math.Max(0, phase - ReleaseAt) % Interval / Interval;
            float kick = (float)Math.Sin(beat * Math.PI);
            g.TranslateTransform(149, 184);
            g.RotateTransform(9 + kick * 4);
            g.TranslateTransform(-149, -184);
            Crawl(g, .1, false);
            return;
        }
        if (phase < 1.6 || phase >= 19)
        {
            double rise = E((phase - .4) / .56) * (1 - E((phase - LastLanding) / .48));
            g.SetClip(new RectangleF(-12, -10, 220, 211));
            g.TranslateTransform(0, (float)((1 - rise) * 216));
            if (phase >= 19 && phase < 23.32 && insideCount > 0)
                StandingBelly(g);
            else
                HD(g, (phase > 1 && phase < 1.6) || (phase > 23.4 && phase < LastLanding) ? 1 : 0, 0);
            return;
        }
        if (low)
            Crawl(g, phase, leftward);
        else
            DrawStep(g, (int)(phase * 10) % 4, true, leftward);
    }
}
partial class Trail
{
    public bool[] hidden;
    public Point door;
    public double lid;
    public int unit;
    void Hatch(Graphics g)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(door.X + side / 2 - Left, door.Y + side / 2 - Top);
        g.ScaleTransform(unit / 200f, unit / 200f);
        using (var shade = new SolidBrush(Color.FromArgb(95, 50, 31, 17))) g.FillEllipse(shade, -116, -18, 239, 60);
        using (var sand = new SolidBrush(Color.FromArgb(244, 214, 164)))
        {
            for (int i = 0; i < 30; i++)
            {
                double a = i * Math.PI / 15;
                g.FillEllipse(sand, (int)(104 * Math.Cos(a)) - 13, (int)(28 * Math.Sin(a)) - 7, 26, 17);
            }
            g.FillEllipse(sand, -108, -30, 216, 62);
        }
        using (var pit = new LinearGradientBrush(new Point(0, -29), new Point(0, 32), Color.FromArgb(35, 19, 21),
                                                 Color.FromArgb(105, 66, 46))) g.FillEllipse(pit, -91, -24, 182, 49);
        using (var speck = new SolidBrush(Color.FromArgb(191, 142, 88))) for (int i = 0; i < 40; i++)
        {
            double a = i * Math.PI / 20;
            g.FillEllipse(speck, (float)((98 + 6 * Math.Sin(7 * a)) * Math.Cos(a)) - 2, (float)(29 * Math.Sin(a)) - 1,
                          3, 2);
        }
        var rock = g.Save();
        g.TranslateTransform(-99, 0);
        g.RotateTransform((float)(-92 * lid));
        using (var outline =
                   new Pen(Color.FromArgb(61, 32, 28), 3)) using (var rod = new Pen(Color.FromArgb(246, 192, 60), 3))
        {
            rod.StartCap = rod.EndCap = LineCap.Round;
            g.DrawLine(outline, 99, -94, 99, -166);
            g.DrawLine(rod, 99, -94, 99, -166);
            for (int i = 0; i < 3; i++)
            {
                float y = -132 - i * 13;
                float w = 25 - i * 4;
                g.DrawLines(rod,
                            new PointF[] { new PointF(99 - w, y - 11), new PointF(99, y), new PointF(99 + w, y - 11) });
            }
            g.FillEllipse(Brushes.Goldenrod, 94, -114, 10, 14);
        }
        using (var dome = new GraphicsPath())
        {
            dome.AddBezier(0, 0, -1, -50, 28, -108, 97, -108);
            dome.AddBezier(97, -108, 161, -108, 196, -58, 198, 0);
            dome.AddBezier(198, 0, 164, 18, 36, 19, 0, 0);
            dome.CloseFigure();
            using (var gradient = new PathGradientBrush(dome))
            {
                gradient.CenterPoint = new PointF(57, -76);
                gradient.CenterColor = Color.FromArgb(185, 100, 72);
                gradient.SurroundColors = new Color[] { Color.FromArgb(111, 51, 43) };
                g.FillPath(gradient, dome);
            }
            using (var pen = new Pen(Color.FromArgb(58, 31, 32), 3)) g.DrawPath(pen, dome);
            using (var spot = new SolidBrush(Color.FromArgb(100, 78, 35, 34)))
            {
                int[] pts = { 27,  -44, 7, 44,  -56, 4, 50, -31, 5, 120, -78, 9, 136, -65, 5,
                              162, -26, 8, 152, -16, 4, 83, -87, 3, 103, -32, 4, 75,  -12, 6 };
                for (int i = 0; i < pts.Length; i += 3)
                    g.FillEllipse(spot, pts[i], pts[i + 1], pts[i + 2] * 1.3f, pts[i + 2]);
            }
            using (var glint = new Pen(Color.FromArgb(75, 255, 190, 137), 4))
            {
                glint.StartCap = glint.EndCap = LineCap.Round;
                g.DrawBezier(glint, 18, -49, 28, -79, 56, -99, 85, -99);
            }
        }
        using (var edge = new SolidBrush(Color.FromArgb(76, 34, 32))) g.FillEllipse(edge, 1, -10, 196, 22);
        using (var underside = new SolidBrush(Color.FromArgb(116, 57, 44))) g.FillEllipse(underside, 6, -6, 186, 14);
        g.Restore(rock);
        using (var hinge = new SolidBrush(Color.FromArgb(202, 131, 55))) g.FillRectangle(hinge, -111, -8, 23, 17);
        g.Restore(state);
    }
}
