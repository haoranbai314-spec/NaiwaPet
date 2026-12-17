using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using P = System.IntPtr;
class Desk
{
    [DllImport("user32")]
    public static extern bool SetProcessDPIAware();
    [DllImport("user32")]
    public static extern bool RegisterHotKey(P h, int id, uint mod, uint key);
    [DllImport("user32")]
    public static extern bool UnregisterHotKey(P h, int id);
    [DllImport("shell32")]
    static extern int SHGetNameFromIDList(P id, uint mode, out P name);
    delegate int Find(P w, ref object a, ref object b, int c, out int h, int f, out P d);
    delegate int Service(P d, ref Guid s, ref Guid i, out P b);
    delegate int Get(P b, out P v);
    delegate int Count(P v, int f, out int n);
    delegate int Item(P v, int i, out P p);
    delegate int Pos(P v, P p, out Point x);
    delegate int Space(P v, out Point x);
    delegate int Move(P v, int n, P[] ids, Point[] pts, int f);
    delegate int Flags(P v, out uint f);
    delegate int Set(P v, uint mask, uint f);
    static T Fn<T>(P p, int i)
    {
        return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(p), i * P.Size),
                                                                typeof(T));
    }
    static void ok(int h)
    {
        Marshal.ThrowExceptionForHR(h);
    }
    P v;
    public Point step;
    public uint flags;
    int omitted;
    public int N()
    {
        return Total() - omitted;
    }
    int Total()
    {
        int n;
        ok(Fn<Count>(v, 7)(v, int.MinValue, out n));
        return n;
    }
    public Desk()
    {
        object sw = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        object windows =
            sw.GetType().InvokeMember("Windows", System.Reflection.BindingFlags.InvokeMethod, null, sw, null);
        P w, d, s, b, f;
        int h;
        object a = 0, z = null;
        Guid id = new Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85");
        ok(Marshal.QueryInterface(Marshal.GetIUnknownForObject(windows), ref id, out w));
        ok(Fn<Find>(w, 15)(w, ref a, ref z, 8, out h, 1, out d));
        id = new Guid("6d5140c1-7436-11ce-8034-00aa006009fa");
        ok(Marshal.QueryInterface(d, ref id, out s));
        Guid top = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
        id = new Guid("000214E2-0000-0000-C000-000000000046");
        ok(Fn<Service>(s, 3)(s, ref top, ref id, out b));
        ok(Fn<Get>(b, 15)(b, out f));
        view = f;
        id = new Guid("1af3a467-214f-4298-908e-06b03e0b39f9");
        ok(Marshal.QueryInterface(f, ref id, out v));
        ok(Fn<Space>(v, 12)(v, out step));
        ok(Fn<Flags>(v, 25)(v, out flags));
    }
    public P[] ids;
    public Point[] orig;
    public string[] keys;
    public void Read()
    {
        omitted = 0;
        int n = Total();
        ids = new P[n];
        orig = new Point[n];
        keys = new string[n];
        for (int i = 0; i < n; i++)
        {
            ok(Fn<Item>(v, 6)(v, i, out ids[i]));
            ok(Fn<Pos>(v, 11)(v, ids[i], out orig[i]));
            P str;
            ok(SHGetNameFromIDList(ids[i], 0x80028000, out str));
            keys[i] = Marshal.PtrToStringUni(str);
            Marshal.FreeCoTaskMem(str);
        }
        if (Path.GetFileName(file) == "NaiwaRealDemo.layout") return;
        System.Threading.EventWaitHandle demo;
        if (System.Threading.EventWaitHandle.TryOpenExisting("NaiwaRecordingActive", out demo))
        {
            demo.Dispose();
            var order = new List<int>();
            for (int j = 0; j < n; j++)
                if (orig[j].Y != -2600 || orig[j].X > -900)
                    order.Add(j);
            order.Sort((i, j) =>
                           orig[i].X == orig[j].X ? orig[i].Y.CompareTo(orig[j].Y) : orig[i].X.CompareTo(orig[j].X));
            omitted = n - order.Count;
            ids = order.ConvertAll(i => ids[i]).ToArray();
            keys = order.ConvertAll(i => keys[i]).ToArray();
            orig = order.ConvertAll(i => orig[i]).ToArray();
            file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "NaiwaRecordingTour.layout");
        }
        else
            file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "IconParade.layout");
    }
    public void Grid(uint f)
    {
        ok(Fn<Set>(v, 24)(v, 4, f & 4));
    }
    [DllImport("user32", CharSet = CharSet.Unicode)]
    static extern P FindWindowEx(P parent, P child, string cls, string name);
    [DllImport("user32")]
    static extern P SendMessage(P h, int msg, P w, P l);
    [DllImport("user32")]
    static extern bool RedrawWindow(P h, P rect, P region, int flags);
    delegate int Win(P v, out P h);
    P list, view;
    public void Setup()
    {
        P w, h;
        w = view;
        ok(Fn<Win>(w, 3)(w, out h));
        list = FindWindowEx(h, P.Zero, "SysListView32", null);
        if (list == P.Zero || SendMessage(list, 0x1004, P.Zero, P.Zero).ToInt32() != Total())
            throw new Exception("未能定位桌面图标列表");
    }
    public void Animate(Point[] pts)
    {
        Place(pts);
        SendMessage(list, 0x1015, P.Zero, (P)(ids.Length - 1));
        RedrawWindow(list, P.Zero, P.Zero, 0x101);
    }
    public Point GetPos(int i)
    {
        Point p;
        ok(Fn<Pos>(v, 11)(v, ids[i], out p));
        return p;
    }
    public void Place(Point[] pts)
    {
        ok(Fn<Move>(v, 16)(v, ids.Length, ids, pts, 0x80));
    }
    [STAThread]
    static void Main(string[] args)
    {
        bool fresh;
        using (var mutex = new System.Threading.Mutex(true, "Local\\IconParadeSolo", out fresh))
        {
            if (!fresh)
            {
                MessageBox.Show("奶蛙已经在运行，请先右键旧版奶蛙或托盘图标，选择退出桌宠。");
                return;
            }
            SetProcessDPIAware();
            try
            {
                Application.EnableVisualStyles();
                Application.Run(new Parade());
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message);
            }
        }
    }
    public static string file =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IconParade.layout");
    public void Save()
    {
        using (var b = new BinaryWriter(File.Create(file + ".tmp")))
        {
            b.Write(flags);
            b.Write(ids.Length);
            for (int i = 0; i < ids.Length; i++)
            {
                b.Write(keys[i]);
                b.Write(orig[i].X);
                b.Write(orig[i].Y);
            }
        }
        File.Copy(file + ".tmp", file, true);
        File.Delete(file + ".tmp");
    }
    public void Restore()
    {
        var map = new Dictionary<string, Point>();
        uint old;
        using (var b = new BinaryReader(File.OpenRead(file)))
        {
            old = b.ReadUInt32();
            int n = b.ReadInt32();
            while (n-- > 0)
                map.Add(b.ReadString(), new Point(b.ReadInt32(), b.ReadInt32()));
        }
        var pts = (Point[])orig.Clone();
        for (int i = 0; i < pts.Length; i++)
            if (map.ContainsKey(keys[i]))
                pts[i] = map[keys[i]];
        try
        {
            Grid(0);
            Place(pts);
        }
        finally
        {
            Grid(old);
        }
    }
    public static Parade StartTour(bool sound, bool hunt)
    {
        Desk d = new Desk();
        d.Read();
        if (Screen.AllScreens.Length != 1 || d.ids.Length == 0 || (d.flags & 1) != 0 ||
            new HashSet<string>(d.keys).Count != d.ids.Length)
            throw new Exception("需要单屏、关闭自动排列，并且桌面图标可唯一识别。");
        Image img = Image.FromStream(typeof(Desk).Assembly.GetManifestResourceStream("pet.png"));
        var form = new Parade(d, img);
        form.hunt = hunt;
        if (hunt)
        {
            int size = Math.Min(d.step.X, (int)(Screen.PrimaryScreen.WorkingArea.Height * .125));
            form.Size = new Size(size, size);
        }
        if (!hunt &&
            MessageBox.Show(
                "奶蛙将带着 " + d.ids.Length + " 个真实桌面图标" + (hunt ? "随机入队、返回地堡" : "沿曲线巡游") +
                    ("，约 24 秒后在左侧排齐，奶蛙鼓掌后回到桌面。\n确认后会自动最小化窗口，显示桌面。\n\n巡游时按 " +
                     "Esc 恢复。期间请勿增删图标。\n再次打开程序也可恢复上次布局。"),
                "开始奶蛙桌面巡游？", MessageBoxButtons.OKCancel) != DialogResult.OK)
        {
            form.Dispose();
            return null;
        }
        d.Setup();
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        shell.GetType().InvokeMember("MinimizeAll", System.Reflection.BindingFlags.InvokeMethod, null, shell, null);
        System.Threading.Thread.Sleep(550);
        form.audible = sound;
        return form;
    }
}
partial class Parade : Form
{
    public bool direct;
    Desk d;
    Image pic;
    Point[] goal, frame;
    Rectangle area = Screen.PrimaryScreen.WorkingArea;
    Timer timer = new Timer();
    System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    bool active, registered;
    public Parade(Desk desk, Image image)
    {
        d = desk;
        pic = image;
        int n = d.ids.Length, sx = d.step.X, sy = d.step.Y;
        int rows = area.Height / sy;
        if (rows < 1 || n > rows * (area.Width / sx))
            throw new Exception("桌面空间不足，请先缩小图标。");
        goal = new Point[n];
        frame = new Point[n];
        int ox = d.orig[0].X % sx, oy = d.orig[0].Y % sy;
        if (ox < 0 || ox > sx / 2)
            ox = sx / 3;
        if (oy < 0 || oy > sy / 4)
            oy = 2;
        for (int i = 0; i < n; i++)
            goal[i] = new Point(area.Left + ox + i / rows * sx, area.Top + oy + i % rows * sy);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        int dim = Math.Min(area.Height / 4, (int)(sx * 1.35));
        Size = new Size(dim, dim);
        Location = At(0);
        timer.Interval = 16;
        timer.Tick += Tick;
    }
    Point[] path;
    Point At(double t)
    {
        if (path == null)
        {
            path = new Point[4001];
            double[] lengths = new double[path.Length];
            for (int j = 0; j < path.Length; j++)
            {
                double a = j / 4000.0;
                path[j] = new Point(area.Left + (int)((area.Width - Width) * (.5 + .48 * Math.Cos(a * Math.PI * 5))),
                                    area.Top + (int)((area.Height - Height) * (.5 + .47 * Math.Sin(a * Math.PI * 11))));
                if (j > 0)
                {
                    double x = path[j].X - path[j - 1].X, y = path[j].Y - path[j - 1].Y;
                    lengths[j] = lengths[j - 1] + Math.Sqrt(x * x + y * y);
                }
            }
            var raw = path;
            path = new Point[4001];
            int m = 0;
            for (int j = 0; j <= 4000; j++)
            {
                while (m < 4000 && lengths[m] < lengths[4000] * j / 4000)
                    m++;
                path[j] = raw[m];
            }
        }
        return path[Math.Max(0, Math.Min(4000, (int)(t * 200)))];
    }
    Point Follow(int i, double t)
    {
        double f = (double)i / frame.Length;
        Point q = At(Math.Min(20, t) - (i + 1) * Math.Min(.12, 9.0 / frame.Length));
        q.Offset(Width / 3, Height / 4);
        return Mix(Mix(d.orig[i], q, E((t - f * 12) / .8)), goal[i], E((t - 20 - 2.9 * f) / 1.1));
    }
    Image run = CleanRun();
    static Image CleanRun()
    {
        var bm = new Bitmap(typeof(Desk).Assembly.GetManifestResourceStream("run.png"));
        using (var src = new Bitmap(typeof(Desk).Assembly.GetManifestResourceStream("clean.png"))) using (
            var g = Graphics.FromImage(bm))
        {
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            foreach (Rectangle box in new Rectangle[] {
                         new Rectangle(189, 121, 82, 56), new Rectangle(759, 125, 94, 55),
                         new Rectangle(1262, 123, 95, 54), new Rectangle(331, 656, 39, 42),
                         new Rectangle(817, 656, 36, 39), new Rectangle(1306, 655, 35, 40)
                     })
                for (int x = box.Left; x < box.Right; x++)
                    for (int y = box.Top; y < box.Bottom; y++)
                    {
                        Color o = bm.GetPixel(x, y), c = src.GetPixel(x, y);
                        if (o.A > 240 && o.B > 115 && c.B > 135 && o.R - o.B < 78)
                            bm.SetPixel(x, y, Color.FromArgb(o.A, c));
                    }
        }
        return bm;
    }
    Image art = Image.FromStream(typeof(Desk).Assembly.GetManifestResourceStream("action.png"));
    void Sprite(Graphics g, int index, Rectangle dest)
    {
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(index < 3 ? run : art, dest, index % 3 * 512, index / 3 * 512, 512, 512, GraphicsUnit.Pixel);
    }
    void Fly(Graphics g, double t)
    {
        g.TranslateTransform(96, 104);
        g.RotateTransform((float)(14 - 28 * Math.Cos(Math.PI * t)));
        Sprite(g, 4 + (int)(t * 15) % 2, new Rectangle(-91, -92, 190, 190));
    }
    void LaughRun(Graphics g, double t)
    {
        Point a = At(t - .085), b = At(t + .085);
        int dx = b.X - a.X, dy = b.Y - a.Y;
        DrawStep(g, (int)(t * 10) % 4, Math.Abs(dx) > .68 * Math.Abs(dy), dx < 0);
    }
    void DrawStep(Graphics g, int k, bool side, bool left)
    {
        int[] poses = { 0, 1, 2, 1 };
        int col = poses[k];
        if (left ^ (!side && col == 0))
        {
            g.TranslateTransform(192, 0);
            g.ScaleTransform(-1, 1);
        }
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        int[] shift = { -7, 1, 4 };
        g.DrawImage(run, new Rectangle(-6 + (side ? shift[col] : 0), k % 2 == 0 ? -5 : 1, 204, 204), col * 512,
                    side ? 512 : 0, 512, 512, GraphicsUnit.Pixel);
    }
    Trail trail;
    System.Media.SoundPlayer laugh =
        new System.Media.SoundPlayer(typeof(Desk).Assembly.GetManifestResourceStream("laugh.wav"));
    double phase;
    bool sorted;
    int missed;
    void HD(Graphics g, int pose, float shift)
    {
        int unit = pic.Width / 2;
        using (var attr = new System.Drawing.Imaging.ImageAttributes())
        {
            var mat = new System.Drawing.Imaging.ColorMatrix();
            mat.Matrix33 = 1.055f;
            mat.Matrix43 = -.045f;
            attr.SetColorMatrix(mat);
            var state = g.Save();
            g.TranslateTransform(0, shift);
            g.DrawImage(pic, new Rectangle(-13, -6, 218, 218), pose % 2 * unit, pose / 2 * unit, unit, unit,
                        GraphicsUnit.Pixel, attr);
            g.Restore(state);
        }
    }
    protected override CreateParams CreateParams
    {
        get {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80;
            return cp;
        }
    }
    [DllImport("user32", SetLastError = true)] static extern bool UpdateLayeredWindow(P h, P dst, ref Point loc,
                                                                                      ref Size size, P src,
                                                                                      ref Point origin, int key,
                                                                                      ref uint blend, int flags);
    [DllImport("gdi32")]
    static extern P CreateCompatibleDC(P dc);
    [DllImport("gdi32")]
    static extern P SelectObject(P dc, P obj);
    [DllImport("gdi32")]
    static extern bool DeleteObject(P obj);
    [DllImport("gdi32")]
    static extern bool DeleteDC(P dc);
    void Render(Point loc)
    {
        using (var bm = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        {
            using (var gr = Graphics.FromImage(bm))
            {
                gr.Clear(Color.Transparent);
                PaintPet(new PaintEventArgs(gr, ClientRectangle));
            }
            P dc = CreateCompatibleDC(P.Zero), hb = bm.GetHbitmap(Color.FromArgb(0)), prev = SelectObject(dc, hb);
            try
            {
                uint mix = 0x01ff0000;
                Point zero = Point.Empty;
                Size size = bm.Size;
                if (!UpdateLayeredWindow(Handle, P.Zero, ref loc, ref size, dc, ref zero, 0, ref mix, 2))
                    throw new System.ComponentModel.Win32Exception();
            }
            finally
            {
                SelectObject(dc, prev);
                DeleteObject(hb);
                DeleteDC(dc);
            }
        }
    }
    void PaintPet(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        g.TranslateTransform(Width / 2f, Height / 2f);
        float scale = Height / 216f;
        g.ScaleTransform(scale, scale);
        g.TranslateTransform(-96, -104);
        if ((resident || performing) && mode != 3)
        {
            DrawResident(g);
            return;
        }
        if (hunt && !sorted)
        {
            HuntPose(g);
            return;
        }
        if (!sorted)
        {
            if (phase < 20)
                LaughRun(g, phase);
            else if (phase < 23.2)
                Fly(g, (phase - 20) / 3.2);
            else
                HD(g, 0, 0);
            return;
        }
        if (phase >= 1.8)
        {
            HD(g, 1, 0);
            return;
        }
        double beat = phase % .6;
        bool clap = beat > .17 && beat < .39;
        HD(g, clap ? 3 : 2, (float)(2 - 2 * Math.Cos(beat * 10.47)));
        if (clap)
            using (var pen = new Pen(Color.Gold, 3))
            {
                for (int i = -1; i <= 1; i++)
                    g.DrawLine(pen, 96 + i * 10, 53, 96 + i * 17, 44 + Math.Abs(i) * 3);
            }
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (resident)
        {
            BeginPet();
            return;
        }
        try
        {
            registered = Desk.RegisterHotKey(Handle, 1, 0, 27);
            if (!registered)
                throw new Exception("Esc 被占用，未移动图标。");
            if (d.N() != goal.Length)
                throw new Exception("图标数量变化，请重新打开。");
            d.Read();
            if (d.orig.Length != goal.Length)
                throw new Exception("桌面已变化，请重新打开");
            trail = new Trail(d);
            if (hunt)
                Stage();
            if (recording)
                trail.TopMost = true;
            trail.Show();
            BringToFront();
            if (recording)
            {
                trail.Refresh();
                System.Threading.EventWaitHandle ready;
                if (System.Threading.EventWaitHandle.TryOpenExisting("NaiwaReady", out ready))
                {
                    ready.Set();
                    ready.Dispose();
                }
            }
            if (!hunt)
            {
                Go();
                if (!active)
                    return;
            }
            watch.Start();
            timer.Start();
        }
        catch (Exception ex)
        {
            Abort(ex.Message);
        }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && registered)
        {
            Abort(null);
            return;
        }
        base.WndProc(ref m);
    }
    void Abort(string msg)
    {
        Close();
        if (msg != null)
            MessageBox.Show(msg);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            laugh.Dispose();
            if (crawl != null)
                crawl.Dispose();
            if (pic != null)
                pic.Dispose();
            if (art != null)
                art.Dispose();
            if (run != null)
                run.Dispose();
            foreach (var im in bloated)
                if (im != null)
                    im.Dispose();
        }
        base.Dispose(disposing);
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        laugh.Stop();
        if (resident)
        {
            EndPet();
            base.OnFormClosing(e);
            return;
        }
        timer.Stop();
        if (trail != null)
            trail.Close();
        if (registered)
            Desk.UnregisterHotKey(Handle, 1);
        if (active)
            try
            {
                try
                {
                    d.Grid(0);
                    d.Animate(d.orig);
                }
                finally
                {
                    d.Grid(d.flags);
                }
            }
            catch
            {
                MessageBox.Show("恢复未完成，请重新打开程序选择恢复。");
            }
        base.OnFormClosing(e);
    }
    static double E(double x)
    {
        x = Math.Min(1, Math.Max(0, x));
        return x * x * (3 - 2 * x);
    }
    static Point Mix(Point a, Point b, double x)
    {
        return new Point((int)Math.Round(a.X + (b.X - a.X) * x), (int)Math.Round(a.Y + (b.Y - a.Y) * x));
    }
    bool recording, performing, finishing;
    void FinalAct(double t)
    {
        performing = true;
        var right = new Point(area.Right - Width - 10, area.Bottom - Height - 10);
        var left = new Point(area.Left + 14, right.Y);
        origin = right;
        target = left;
        Point here;
        if (t < 2.16)
        {
            mode = 6;
            elapsed = t;
            here = JumpPoint(t);
        }
        else if (t < 5.36)
        {
            mode = 4;
            elapsed = t - 2.16;
            double f = elapsed / 3.2;
            here = Mix(right, left, E(f));
            here.Y -= (int)(area.Height * .42 * Math.Sin(f * Math.PI));
        }
        else if (t < 10.36)
        {
            mode = 2;
            elapsed = t - 5.36;
            origin = left;
            target = right;
            here = Mix(left, right, E(elapsed / 5));
        }
        else
        {
            mode = 5;
            elapsed = Math.Min(6, t - 10.36);
            here = Mix(right, left, E(elapsed / 6));
        }
        Render(here);
        if (t >= 17.1)
        {
            if (!finishing)
            {
                finishing = true;
                active = false;
                System.Threading.EventWaitHandle done;
                if (System.Threading.EventWaitHandle.TryOpenExisting("NaiwaFinished", out done))
                {
                    done.Set();
                    done.Dispose();
                }
            }
            System.Threading.EventWaitHandle ok;
            bool restored = false;
            if (System.Threading.EventWaitHandle.TryOpenExisting("NaiwaRestored", out ok))
            {
                restored = ok.WaitOne(0);
                ok.Dispose();
            }
            if (restored || t > 23)
            {
                timer.Stop();
                Close();
            }
        }
    }
    void Tick(object sender, EventArgs e)
    {
        try
        {
            double t = watch.Elapsed.TotalSeconds;
            if (hunt && !sorted)
            {
                if (!active)
                    t = Math.Max(0, t - (recording ? 5.0 : .65));
                if (!active && t >= 1.48)
                {
                    if (direct)
                    {
                        Go();
                        return;
                    }
                    waiting = true;
                    trail.ask = true;
                    timer.Stop();
                    watch.Stop();
                    t = 1.48;
                }
                else if (active)
                    t = 1.6 + t * (t < 15.2 ? 17.4 / 15.2 : 1) + (t >= 15.2 ? 2.2 : 0);
            }
            if (!finishing && (d.N() != frame.Length || Screen.PrimaryScreen.WorkingArea != area))
                throw new Exception("桌面发生变化，已停止巡游。");
            if (!sorted && t >= (hunt ? Finish : 24))
            {
                d.Animate(goal);
                d.Grid(d.flags);
                for (int i = 0; i < goal.Length; i++)
                    if (d.GetPos(i) != goal[i])
                    {
                        d.Grid(0);
                        d.Animate(goal);
                        d.Grid(d.flags);
                        break;
                    }
                if (!recording)
                    trail.Hide();
                else
                {
                    laugh.Stop();
                    trail.coords = goal;
                    Array.Clear(trail.hidden, 0, trail.hidden.Length);
                    trail.lid = 0;
                    trail.Refresh();
                }
                sorted = true;
                watch.Restart();
                t = 0;
            }
            phase = t;
            if (sorted)
            {
                if (recording && t >= 2.35)
                {
                    FinalAct(t - 2.35);
                    return;
                }
                if (t >= 2.35)
                {
                    timer.Stop();
                    active = false;
                    Close();
                    return;
                }
                Render(new Point(area.Right - Width - 10, area.Bottom - Height - 10));
                return;
            }
            if (hunt)
            {
                Point head = HuntFrame(t);
                trail.coords = frame;
                trail.Refresh();
                Render(head);
                if (active)
                    d.Place(frame);
                return;
            }
            Point p = At(Math.Min(20, t));
            if (t >= 20)
            {
                double u = Math.Min(1, (t - 20) / 3.2);
                p = Mix(At(20), new Point(area.Right - Width - 10, area.Bottom - Height - 10), u);
                p.Y -= (int)(area.Height * .34 * Math.Sin(Math.PI * u));
            }
            Render(p);
            for (int i = 0; i < frame.Length; i++)
                frame[i] = Follow(i, t);
            trail.coords = frame;
            trail.Refresh();
            d.Place(frame);
            if (t > .9 && t < 19)
            {
                Point actual = d.GetPos(0);
                if (Math.Abs(actual.X - frame[0].X) + Math.Abs(actual.Y - frame[0].Y) > 32)
                    missed++;
                else
                    missed = 0;
                if (missed > 6)
                    throw new Exception("系统未按指定位置移动图标，已停止并尝试恢复原布局。");
            }
        }
        catch (Exception ex)
        {
            Abort(ex.Message);
        }
    }
}

partial class Trail : Form
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public P icon;
        public int index;
        public uint attr;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string type;
    }
    [DllImport("shell32", CharSet = CharSet.Unicode)]
    static extern P SHGetFileInfo(P id, uint a, out Info info, uint size, uint flags);
    [DllImport("user32")]
    static extern bool DestroyIcon(P icon);
    Bitmap wall;
    Bitmap[] icons;
    string[] captions;
    Font title = SystemFonts.IconTitleFont;
    static readonly TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter |
                                            TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis |
                                            TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
    static Bitmap Shadow(string text, Font f, int w, int h)
    {
        using (var mask = new Bitmap(w, h))
        {
            using (var g = Graphics.FromImage(mask))
            {
                g.Clear(Color.Black);
                TextRenderer.DrawText(g, text, f, new Rectangle(4, 0, w - 8, h), Color.White, flags);
            }
            var sh = new Bitmap(w, h + 6);
            var a = new int[w, h + 6];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    a[x, y + 2] = mask.GetPixel(x, y).G;
            for (int y = 2; y < h + 4; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    int v = 0;
                    for (int j = -2; j <= 2; j++)
                        for (int k = -2; k <= 2; k++)
                            v += a[x + k, y + j] * (3 - Math.Abs(j)) * (3 - Math.Abs(k));
                    if (v > 0)
                        sh.SetPixel(x, y, Color.FromArgb(Math.Min(221, v / 39), 0, 0, 0));
                }
            return sh;
        }
    }
    int labelH, offset;
    public Point[] coords;
    int side;
    public Trail(Desk d)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        Bounds = Screen.PrimaryScreen.WorkingArea;
        wall = new Bitmap(Width, Height);
        var screen = Screen.PrimaryScreen.Bounds;
        using (var g = Graphics.FromImage(wall))
        {
            g.Clear(SystemColors.Desktop);
            string path =
                (string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", "");
            System.Threading.EventWaitHandle signal;
            if (System.Threading.EventWaitHandle.TryOpenExisting("NaiwaRecordingActive", out signal))
            {
                signal.Dispose();
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "NaiwaRealDemo.layout.png");
            }
            if (File.Exists(path))
                using (var im = Image.FromFile(path))
                {
                    double k = Math.Max(screen.Width / (double)im.Width, screen.Height / (double)im.Height);
                    int w = (int)(im.Width * k), h = (int)(im.Height * k);
                    g.DrawImage(im, (screen.Width - w) / 2 - Left, (screen.Height - h) / 2 - Top, w, h);
                }
        }
        coords = d.orig;
        side = SystemInformation.IconSize.Width;
        icons = new Bitmap[coords.Length];
        captions = new string[coords.Length];
        labelH = TextRenderer.MeasureText("Hg", title, new Size(500, 200), TextFormatFlags.NoPadding).Height * 2 + 1;
        offset = side + 8;
        for (int i = 0; i < icons.Length; i++)
        {
            Info info;
            SHGetFileInfo(d.ids[i], 0, out info, (uint)Marshal.SizeOf(typeof(Info)), 0x100 | 0x200 | 8);
            icons[i] = new Bitmap(d.step.X, offset + labelH + 6);
            using (var g = Graphics.FromImage(icons[i]))
            {
                if (info.icon != P.Zero)
                {
                    using (var ic = Icon.FromHandle(info.icon))
                        g.DrawIcon(ic, new Rectangle((d.step.X - side) / 2, 5, side, side));
                    DestroyIcon(info.icon);
                }
                if (String.IsNullOrEmpty(info.name))
                    info.name = Path.GetFileName(d.keys[i]);
                captions[i] = info.name;
                using (var sh = Shadow(info.name, title, d.step.X, labelH)) g.DrawImageUnscaled(sh, 0, offset);
            }
        }
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.DrawImageUnscaled(wall, 0, 0);
        for (int i = coords.Length - 1; i >= 0; i--)
        {
            if (hidden != null && hidden[i])
                continue;
            int x = coords[i].X - (icons[i].Width - side) / 2 - Left, y = coords[i].Y - Top;
            e.Graphics.DrawImageUnscaled(icons[i], x, y);
            TextRenderer.DrawText(e.Graphics, captions[i], title,
                                  new Rectangle(x + 4, y + offset, icons[i].Width - 8, labelH), Color.White, flags);
        }
        if (hidden != null)
            Hatch(e.Graphics);
        if (ask)
            Bubble(e.Graphics);
    }
}
