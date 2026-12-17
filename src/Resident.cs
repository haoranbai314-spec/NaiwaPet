using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
partial class Parade
{
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    long freezeUntil;
    bool moved;
    Point dragOrigin;
    bool resident, dragging, roam = true, busy;
    public bool audible = true;
    int mode;
    Point pos, origin, grab, target;
    double elapsed;
    int[] tricks = { 2, 4, 5, 6 };
    int trickIndex = 4, previousTrick;
    int PickTrick()
    {
        if (trickIndex == tricks.Length)
        {
            for (int j = tricks.Length - 1; j > 0; j--)
            {
                int k = rng.Next(j + 1), temp = tricks[j];
                tricks[j] = tricks[k];
                tricks[k] = temp;
            }
            if (tricks[0] == previousTrick)
            {
                int tmp = tricks[0];
                tricks[0] = tricks[1];
                tricks[1] = tmp;
            }
            trickIndex = 0;
        }
        return previousTrick = tricks[trickIndex++];
    }

    Image jumpFrames = Image.FromStream(typeof(Desk).Assembly.GetManifestResourceStream("jumpframes.png"));
    Bitmap standing;
    NotifyIcon tray;
    ContextMenuStrip menu;
    Random rng = new Random();
    [DllImport("user32")]
    static extern bool DestroyIcon(IntPtr h);
    protected override bool ShowWithoutActivation
    {
        get {
            return resident;
        }
    }
    public Parade()
    {
        resident = true;
        Text = "奶蛙桌宠";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        pic = Image.FromStream(typeof(Desk).Assembly.GetManifestResourceStream("pet.png"));
        standing = new Bitmap(560, 915);
        using (var im = Image.FromStream(typeof(Desk).Assembly.GetManifestResourceStream("turn.png"))) using (
            var g = Graphics.FromImage(standing)) using (var key = new System.Drawing.Imaging.ImageAttributes())
        {
            key.SetColorKey(Color.FromArgb(239, 239, 239), Color.White);
            g.DrawImage(im, new Rectangle(0, 0, 560, 915), 35, 55, 560, 915, GraphicsUnit.Pixel, key);
        }
        Tone();
        int sz = 224;
        Size = new Size(sz, sz);
        pos = new Point(area.Right - sz - 16, area.Bottom - sz);
        Location = pos;
        timer.Tick += PetTick;
        MouseDown += (s, e) =>
        {
            if (e.Button != MouseButtons.Left || busy)
                return;
            if (e.Clicks == 2)
            {
                dragging = false;
                Capture = false;
                freezeUntil = 0;
                BeginInvoke((Action)(() => Tour(true, true)));
                return;
            }
            dragging = true;
            Capture = true;
            grab = Cursor.Position;
            dragOrigin = pos;
            moved = false;
        };
        MouseMove += (s, e) =>
        {
            if (dragging)
            {
                var q = Cursor.Position;
                if (!moved && Math.Abs(q.X - grab.X) + Math.Abs(q.Y - grab.Y) < 6)
                    return;
                if (!moved)
                {
                    moved = true;
                    Rest();
                }
                pos = Bound(new Point(dragOrigin.X + q.X - grab.X, dragOrigin.Y + q.Y - grab.Y));
                Render(pos);
            }
        };
        MouseUp += (s, e) =>
        {
            if (dragging && !moved)
                freezeUntil = clock.ElapsedMilliseconds + SystemInformation.DoubleClickTime;
            dragging = false;
            Capture = false;
            if (e.Button == MouseButtons.Right)
                menu.Show(Cursor.Position);
        };
        MouseWheel += (s, e) => ResizePet(Width + Math.Sign(e.Delta) * 28);
    }
    static int Channel(double x)
    {
        return (int)Math.Max(0, Math.Min(255, x));
    }
    void Tone()
    {
        for (int y = 0; y < standing.Height; y++)
            for (int x = 0; x < standing.Width; x++)
            {
                Color c = standing.GetPixel(x, y);
                if (c.A == 0)
                    continue;
                if (x > 2 && y > 2 && x < standing.Width - 3 && y < standing.Height - 3 &&
                    (standing.GetPixel(x - 2, y).A == 0 || standing.GetPixel(x, y - 2).A == 0 ||
                     standing.GetPixel(x + 2, y).A == 0 || standing.GetPixel(x, y + 2).A == 0))
                {
                    standing.SetPixel(x, y, Color.FromArgb(32, c.R, c.G, c.B));
                    continue;
                }
                double f = E((c.R - c.B - 20) / 65.0) * E((c.R - 65) / 95.0) * E((c.R - c.G + 12) / 25.0);
                double hi = E((c.R - 180) / 65.0);
                double r = c.R + f * (24 - hi * 11), g = c.G + f * (8 - hi * 31), b = c.B - f * (8 + hi * 25);
                standing.SetPixel(x, y, Color.FromArgb(c.A, Channel(r), Channel(g), Channel(b)));
            }
    }
    void ResizePet(int size)
    {
        size = Math.Min(Math.Min(480, area.Height / 2), Math.Max(136, size));
        pos.Offset((Width - size) / 2, Height - size);
        Size = new Size(size, size);
        pos = Bound(pos);
        Rest();
        Render(pos);
    }
    Point Bound(Point p)
    {
        return new Point(Math.Max(area.Left, Math.Min(area.Right - Width, p.X)),
                         Math.Max(area.Top, Math.Min(area.Bottom - Height, p.Y)));
    }
    void Rest()
    {
        mode = 0;
        elapsed = 0;
        laugh.Stop();
        watch.Restart();
    }
    void Act(int n)
    {
        if (busy)
            return;
        if (!Visible)
            Show();
        freezeUntil = 0;
        Rest();
        mode = n;
        origin = pos;
        target =
            new Point(pos.X + Width / 2 < area.Left + area.Width / 2 ? area.Right - Width - 20 : area.Left + 20, pos.Y);
        target = Bound(target);
        if (n == 1 && audible)
            laugh.Play();
        sorted = false;
        phase = 0;
        timer.Interval = 33;
        Render(pos);
    }
    void BeginPet()
    {
        menu = new ContextMenuStrip();
        menu.ShowImageMargin = true;
        menu.Items.Add("捧腹大笑", null, (s, e) => Act(1));
        menu.Items.Add("眨眼原地跳", null, (s, e) => Act(6));
        menu.Items.Add("爬一爬", null, (s, e) => Act(5));
        menu.Items.Add("跑一跑", null, (s, e) => Act(2));
        menu.Items.Add("鼓个掌", null, (s, e) => Act(3));
        menu.Items.Add("披风飞行", null, (s, e) => Act(4));
        menu.Items.Add("回到右下角", null,
                       (s, e) =>
                       {
                           Rest();
                           pos = Bound(new Point(area.Right - Width - 16, area.Bottom - Height));
                           Show();
                           Render(pos);
                       });
        menu.Items.Add(new ToolStripSeparator());
        var dim = new ToolStripMenuItem("桌宠大小");
        foreach (int px in new int[] { 168, 224, 304, 384, 464 })
        {
            int val = px;
            dim.DropDownItems.Add(val + " px", null, (s, e) => ResizePet(val));
        }
        menu.Items.Add(dim);
        var walk = new ToolStripMenuItem("自动活动（跑、飞、爬、跳）") { Checked = true, CheckOnClick = true };
        walk.CheckedChanged += (s, e) =>
        {
            roam = walk.Checked;
            Rest();
        };
        menu.Items.Add(walk);
        var audio = new ToolStripMenuItem("原版笑声") { Checked = true, CheckOnClick = true };
        audio.CheckedChanged += (s, e) =>
        {
            audible = audio.Checked;
            if (!audible)
                laugh.Stop();
        };
        menu.Items.Add(audio);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("吃图标    双击", null, (s, e) => Tour(true));

        var settings = new ToolStripMenuItem("更多");
        menu.Items.Add(settings);
        var restore = settings.DropDownItems.Add("恢复原布局…", null,
                                                 (s, e) =>
                                                 {
                                                     if (MessageBox.Show("恢复最近一次巡游前的桌面布局？", "奶蛙桌宠",
                                                                         MessageBoxButtons.OKCancel) != DialogResult.OK)
                                                         return;
                                                     try
                                                     {
                                                         var desk = new Desk();
                                                         desk.Read();
                                                         desk.Restore();
                                                     }
                                                     catch (Exception err)
                                                     {
                                                         MessageBox.Show(err.Message);
                                                     }
                                                 });
        menu.Items.Add(new ToolStripSeparator());
        var hide = menu.Items.Add("隐藏桌宠", null, (s, e) => Toggle());
        menu.Items.Add("退出桌宠", null, (s, e) => Close());
        menu.Opening += (s, e) =>
        {
            e.Cancel = busy;
            restore.Enabled = File.Exists(Desk.file);
            hide.Text = Visible ? "隐藏桌宠" : "显示桌宠";
        };
        using (var bmp = new Bitmap(standing, 32, 48))
        {
            var h = bmp.GetHicon();
            Icon = (Icon)Icon.FromHandle(h).Clone();
            DestroyIcon(h);
        }
        tray = new NotifyIcon { Icon = Icon, Text = "奶蛙桌宠 · 右键菜单", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (s, e) =>
        {
            if (!busy)
                Toggle();
        };
        Rest();
        Render(pos);
        timer.Interval = 100;
        timer.Start();
    }
    void Toggle()
    {
        Rest();
        if (Visible)
            Hide();
        else
        {
            Show();
            Render(pos);
        }
    }
    void Tour(bool hunt, bool direct = false)
    {
        if (busy)
            return;
        Rest();
        timer.Stop();
        busy = true;
        try
        {
            var child = Desk.StartTour(audible, hunt);
            if (child == null)
            {
                ResumePet();
                return;
            }
            child.direct = direct;
            System.Threading.EventWaitHandle signal;
            if (hunt && System.Threading.EventWaitHandle.TryOpenExisting("NaiwaRecordingActive", out signal))
            {
                signal.Dispose();
                child.recording = true;
                child.standing = standing;
            }
            Hide();
            child.FormClosed += (s, e) => BeginInvoke((Action)ResumePet);
            child.Show();
        }
        catch (Exception ex)
        {
            ResumePet();
            MessageBox.Show(ex.Message);
        }
    }
    void ResumePet()
    {
        busy = false;
        Show();
        Rest();
        Render(pos);
        timer.Start();
    }
    void EndPet()
    {
        timer.Stop();
        if (tray != null)
        {
            tray.Visible = false;
            tray.Dispose();
        }
        if (menu != null)
            menu.Dispose();
        standing.Dispose();
        jumpFrames.Dispose();
    }
    void PetTick(object s, EventArgs e)
    {
        if (!Visible || dragging || menu.Visible || clock.ElapsedMilliseconds < freezeUntil)
        {
            watch.Restart();
            return;
        }
        area = Screen.PrimaryScreen.WorkingArea;
        pos = Bound(pos);
        double dt = Math.Min(.2, watch.Elapsed.TotalSeconds);
        elapsed += dt;
        watch.Restart();
        if (mode == 0 && roam)
            Act(PickTrick());
        if (mode == 6)
            pos = JumpPoint(elapsed);
        double duration = mode == 6   ? 2.16
                          : mode == 5 ? 6
                          : mode == 4 ? 3.2
                          : mode == 2 ? 5
                          : mode == 3 ? 2.35
                          : mode == 1 ? 4
                                      : 0;
        if (mode == 2 || mode == 4 || mode == 5)
        {
            double u = Math.Min(1, elapsed / duration);
            pos = Mix(origin, target, E(u));
            if (mode == 4)
                pos.Y -= (int)(Math.Min(area.Height * .29, origin.Y - area.Top) * Math.Sin(u * Math.PI));
            pos = Bound(pos);
        }
        if (mode != 0 && elapsed >= duration)
        {
            if (roam)
                Act(PickTrick());
            else
                Rest();
        }
        phase = elapsed;
        sorted = mode == 3;
        timer.Interval = mode == 0 && !roam ? 100 : 33;
        Render(pos);
    }
    Point JumpPoint(double t)
    {
        double u = Math.Max(0, Math.Min(1, (t - .78) / .87));
        double height = Math.Min(Height * 1.52, Math.Max(0, origin.Y - area.Top));
        return Bound(new Point(origin.X, origin.Y - (int)Math.Round(height * 4 * u * (1 - u))));
    }
    void Jump(Graphics g)
    {
        double t = elapsed;
        double blink = E((t - .18) / .095) * (1 - E((t - .36) / .095));
        if (t >= .46 && t < 1.99)
        {
            int pose = t < .56    ? 0
                       : t < .735 ? 1
                       : t < .775 ? 0
                       : t < .92  ? 2
                       : t < 1.51 ? 3
                       : t < 1.65 ? 2
                       : t < 1.72 ? 0
                       : t < 1.86 ? 1
                                  : 0;
            int sy = pose < 2 ? 0 : 627, sx = (pose % 2) * 627;
            int ground = pose < 2 ? 552 : 587;
            float scale = .345f;
            float y = 207 - ground * scale;
            g.TranslateTransform(96 - 313.5f * scale, y);
            g.ScaleTransform(scale, scale);
            g.DrawImage(jumpFrames, new Rectangle(0, 0, 627, 627), sx, sy, 627, 627, GraphicsUnit.Pixel);
            return;
        }
        g.TranslateTransform(36, 11);
        g.DrawImage(standing, 0, 0, 120, 196);
        if (blink <= 0)
            return;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        foreach (float x in new float[] { 48.5f, 71.5f })
        {
            var state = g.Save();
            using (var clip = new System.Drawing.Drawing2D.GraphicsPath())
            {
                clip.AddEllipse(x - 5.8f, 9.7f, 11.6f, 12.4f);
                g.SetClip(clip);
                float top = 9.7f + 6.6f * (float)blink, bot = 22.1f - 5.8f * (float)blink;
                using (var skin = new System.Drawing.Drawing2D.LinearGradientBrush(new PointF(0, 9), new PointF(0, 23),
                                                                                   Color.FromArgb(255, 215, 100),
                                                                                   Color.FromArgb(240, 177, 71)))
                {
                    g.FillRectangle(skin, x - 6, 9, 12, top - 9);
                    g.FillRectangle(skin, x - 6, bot, 12, 23 - bot);
                }
                if (blink > .5)
                    using (var pen = new Pen(Color.FromArgb((int)(255 * blink), 75, 49, 20), 1.45f))
                    {
                        pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawBezier(pen, x - 3.8f, 15.8f, x - 2, 17.6f, x + 2, 17.6f, x + 3.8f, 15.8f);
                    }
            }
            g.Restore(state);
        }
    }
    void DrawResident(Graphics g)
    {
        if (mode == 6)
        {
            Jump(g);
            return;
        }
        if (mode == 4)
        {
            if (target.X < origin.X)
            {
                g.TranslateTransform(192, 0);
                g.ScaleTransform(-1, 1);
            }
            Fly(g, elapsed / 3.2);
            return;
        }
        if (mode == 5)
        {
            Crawl(g, elapsed, target.X < origin.X);
            return;
        }
        if (mode == 1 || mode == 2)
        {
            DrawStep(g, (int)(elapsed * (mode == 1 ? 7 : 10)) % 4, mode == 2, target.X < origin.X);
            return;
        }
        float h = 196 + (float)Math.Sin(elapsed * 2.35) * 1.5f;
        g.DrawImage(standing, 36, 207 - h, 120, h);
    }
}
