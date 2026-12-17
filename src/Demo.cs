using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
class RealStart
{
    delegate bool CB(IntPtr h, IntPtr l);
    [DllImport("user32")]
    static extern bool EnumWindows(CB cb, IntPtr l);
    [DllImport("user32")]
    static extern int GetWindowLong(IntPtr h, int id);
    static IntPtr OldPet()
    {
        IntPtr result = IntPtr.Zero;
        foreach (var proc in System.Diagnostics.Process.GetProcessesByName("NaiwaPet-Jump"))
        {
            int id = proc.Id;
            EnumWindows(
                (hw, l) =>
                {
                    int owner;
                    GetWindowThreadProcessId(hw, out owner);
                    if (owner == id && IsWindowVisible(hw) && (GetWindowLong(hw, -20) & 0x80080) == 0x80080)
                    {
                        result = hw;
                        return false;
                    }
                    return true;
                },
                IntPtr.Zero);
        }
        return result;
    }
    [DllImport("user32")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")]
    static extern bool ShowWindowAsync(IntPtr h, int cmd);
    [DllImport("user32")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

    [DllImport("user32")]
    static extern bool PostMessage(IntPtr h, int msg, IntPtr wp, IntPtr lp);
    [DllImport("user32")]
    static extern short GetAsyncKeyState(int k);
    static bool Pause(int ms)
    {
        for (int i = 0; i < ms; i += 50)
        {
            if (GetAsyncKeyState(27) < 0)
                return false;
            System.Threading.Thread.Sleep(50);
        }
        return true;
    }
    [STAThread]
    static void Main()
    {
        Desk.SetProcessDPIAware();
        Desk.file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                 "NaiwaRealDemo.layout");
        bool fresh;
        using (var gate = new System.Threading.Mutex(true, "NaiwaExplorerShow", out fresh))
        {
            if (!fresh)
                return;
            try
            {
                if (File.Exists(Desk.file) || File.Exists(Backup))
                {
                    ResetShow();
                    MessageBox.Show("上次演示布局已还原。请再次双击启动。");
                    return;
                }
                var exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "NaiwaPet-Jump.exe");
                if (System.Diagnostics.Process.GetProcessesByName("NaiwaPet-Jump").Length == 0)
                    System.Diagnostics.Process.Start(exe);
                for (int i = 0; i < 100 && OldPet() == IntPtr.Zero; i++)
                    System.Threading.Thread.Sleep(60);
                if (OldPet() == IntPtr.Zero)
                    throw new Exception("请先显示常驻奶蛙，再打开一键演示。");
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                shell.GetType().InvokeMember("MinimizeAll", System.Reflection.BindingFlags.InvokeMethod, null, shell,
                                             null);

                var d = new Desk();
                d.Read();
                d.Setup();
                if (Screen.AllScreens.Length != 1 || d.N() == 0 || (d.flags & 1) != 0 ||
                    new HashSet<string>(d.keys).Count != d.N())
                    throw new Exception("请使用单屏并关闭桌面自动排列。");
                IntPtr h = OldPet();
                if (h == IntPtr.Zero)
                    throw new Exception("未找到正在活动的奶蛙。");
                d.Save();
                try
                {
                    Prepare(d);
                    using (var ready = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.ManualReset, "NaiwaReady")) using (
                        var finished = new System.Threading.EventWaitHandle(
                            false, System.Threading.EventResetMode.ManualReset,
                            "NaiwaFinished")) using (var restored =
                                                         new System.Threading.EventWaitHandle(
                                                             false, System.Threading.EventResetMode.ManualReset,
                                                             "NaiwaRestored")) using (var signal =
                                                                                          new System.Threading
                                                                                              .EventWaitHandle(
                                                                                                  false,
                                                                                                  System.Threading
                                                                                                      .EventResetMode
                                                                                                      .ManualReset,
                                                                                                  "NaiwaRecordingActi" +
                                                                                                  "ve"))
                    {
                        IntPtr pos = (IntPtr)0x00500050;
                        if (!PostMessage(h, 0x203, (IntPtr)1, pos) || !PostMessage(h, 0x202, IntPtr.Zero, pos))
                            throw new Exception("双击未送达。");
                        for (int i = 0; i < 100 && IsWindowVisible(h); i++)
                            System.Threading.Thread.Sleep(50);
                        if (IsWindowVisible(h))
                            throw new Exception("常驻奶蛙没有响应双击。");
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        if (ready.WaitOne(4500))
                        {
                            File.WriteAllText(Backup, Wall());
                            ApplyWall(Desk.file + ".png");
                        }
                        while (!IsWindowVisible(h))
                        {
                            if (finished.WaitOne(80))
                            {
                                try
                                {
                                    ResetShow();
                                }
                                finally
                                {
                                    restored.Set();
                                }
                                break;
                            }
                            if (System.Diagnostics.Process.GetProcessesByName("NaiwaPet-Jump").Length == 0)
                                break;
                            if (sw.Elapsed.TotalSeconds > 150)
                                throw new Exception("桌宠未按时返回。");
                        }
                    }
                }
                finally
                {
                    ResetShow();
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "奶蛙一键演示");
            }
        }
    }

    static string Backup
    {
        get {
            return Desk.file + ".wall";
        }
    }
    [DllImport("user32", CharSet = CharSet.Unicode,
               SetLastError = true)] static extern bool SystemParametersInfo(int action, int value, string path,
                                                                             int flags);
    static string Wall()
    {
        return (string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", "");
    }
    static void ApplyWall(string path)
    {
        if (!SystemParametersInfo(20, 0, path, 3))
            throw new System.ComponentModel.Win32Exception();
        for (int i = 0; i < 20; i++)
        {
            System.Threading.Thread.Sleep(120);
            if (string.Equals(Wall(), path, StringComparison.OrdinalIgnoreCase))
                return;
        }
        throw new Exception("壁纸未完成切换。");
    }
    static void ResetShow()
    {
        try
        {
            if (File.Exists(Backup))
            {
                ApplyWall(File.ReadAllText(Backup));
                System.Threading.Thread.Sleep(900);
                File.Delete(Backup);
            }
        }
        finally
        {
            if (File.Exists(Desk.file))
                Recover();
        }
    }
    static void Prepare(Desk d)
    {
        string old = Wall();
        if (!File.Exists(old))
            throw new Exception("找不到当前壁纸，已取消切换。");
        string target = Desk.file + ".png";
        using (var src = typeof(RealStart).Assembly.GetManifestResourceStream("meadow.png")) using (
            var output = File.Create(target)) src.CopyTo(output);
        var pts = new Point[d.keys.Length];
        var selected = new List<int>();
        for (int i = 0; i < pts.Length; i++)
            pts[i] = new Point(-900 - i * 3, -2600);
        // Never ship a machine-specific list of desktop files.
        int rows = Screen.PrimaryScreen.WorkingArea.Height / d.step.Y;
        int columns = Screen.PrimaryScreen.WorkingArea.Width / d.step.X;
        int capacity = Math.Min(41, rows * columns);
        for (int j = 0; j < pts.Length && selected.Count < capacity; j++)
        {
            string key = d.keys[j];
            if (key.StartsWith("::") || key.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ||
                key.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
                selected.Add(j);
        }
        if (selected.Count == 0)
            throw new Exception("桌面上没有可演示的快捷方式或系统图标。");
        for (int j = 0; j < selected.Count; j++)
            pts[selected[j]] = new Point((d.step.X - SystemInformation.IconSize.Width) / 2 + j / rows * d.step.X,
                                         2 + j % rows * d.step.Y);
        d.Grid(0);
        d.Animate(pts);
        System.Threading.Thread.Sleep(300);
        for (int i = 0; i < pts.Length; i++)
            if (d.GetPos(i) != pts[i])
                throw new Exception("未能暂时整理图标，演示已停止。");
    }
    static void Recover()
    {
        var d = new Desk();
        d.Read();
        d.Setup();
        for (int pass = 0; pass < 3; pass++)
        {
            d.Restore();
            System.Threading.Thread.Sleep(120);
            var map = new Dictionary<string, Point>();
            using (var b = new BinaryReader(File.OpenRead(Desk.file)))
            {
                b.ReadUInt32();
                int n = b.ReadInt32();
                while (n-- > 0)
                    map.Add(b.ReadString(), new Point(b.ReadInt32(), b.ReadInt32()));
            }
            int bad = 0;
            for (int i = 0; i < d.keys.Length; i++)
                if (map.ContainsKey(d.keys[i]) && map[d.keys[i]] != d.GetPos(i))
                    bad++;
            if (bad == 0)
            {
                File.Delete(Desk.file);
                return;
            }
        }
        throw new Exception("部分图标未恢复，请再次启动演示程序恢复布局。");
    }
}
