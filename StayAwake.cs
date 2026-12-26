// Stay Awake for Windows - port of https://github.com/MrSIHAB/caffeine
// Original Copyright (c) 2026 Shoaib Hossain (@MrSIHAB), MIT License (see license.txt)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Stay Awake - made by Tanim")]
[assembly: System.Reflection.AssemblyProduct("Stay Awake")]
[assembly: System.Reflection.AssemblyCompany("Tanim")]
[assembly: System.Reflection.AssemblyCopyright("Windows version by Tanim. Original (c) 2026 Shoaib Hossain, MIT License")]
[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]

namespace StayAwake
{
    static class Native
    {
        public const uint Continuous = 0x80000000, SystemRequired = 0x1, DisplayRequired = 0x2;
        public const int WM_HOTKEY = 0x0312;
        [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr handle);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

        public static readonly bool OnWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

        // Must always be called from the same (UI) thread.
        public static void KeepAwake(bool on)
        {
            if (OnWindows) SetThreadExecutionState(on ? Continuous | SystemRequired | DisplayRequired : Continuous);
        }
    }

    static class Settings
    {
        const string Key = @"Software\StayAwake";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static int Get(string name, int fallback)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
            {
                object v = k == null ? null : k.GetValue(name);
                return v is int ? (int)v : fallback;
            }
        }

        public static void Set(string name, int value)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(name, value);
        }

        public static bool RunAtLogin
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("StayAwake") != null;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue("StayAwake", "\"" + Application.ExecutablePath + "\" --tray");
                    else k.DeleteValue("StayAwake", false);
                }
            }
        }
    }

    static class Art
    {
        public static readonly Color Black = Color.FromArgb(0, 0, 0), Surface = Color.FromArgb(28, 28, 32),
            Border = Color.FromArgb(42, 42, 47), White = Color.FromArgb(245, 245, 247),
            Muted = Color.FromArgb(142, 142, 147), Red = Color.FromArgb(215, 25, 33);

        // Coffee cup in a 100x100 box; fill is the share of time left.
        public static void Cup(Graphics g, RectangleF box, bool active, float fill)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 100f, box.Height / 100f);
            Color line = active ? White : Muted;
            using (GraphicsPath body = new GraphicsPath())
            using (Pen pen = new Pen(line, 7f))
            {
                body.AddLine(14, 30, 74, 30);
                body.AddLine(74, 30, 70, 74);
                body.AddArc(46, 62, 24, 24, 0, 90);
                body.AddArc(18, 62, 24, 24, 90, 90);
                body.CloseFigure();
                if (active)
                {
                    GraphicsState inner = g.Save();
                    g.SetClip(body);
                    using (Brush b = new SolidBrush(Red))
                        g.FillRectangle(b, 0, 86 - 56 * fill, 100, 56 * fill);
                    g.Restore(inner);
                }
                pen.LineJoin = LineJoin.Round;
                g.DrawPath(pen, body);
                g.DrawArc(pen, 62, 40, 28, 24, -90, 180);
                using (Pen steam = new Pen(active ? Red : Border, 6f))
                {
                    steam.StartCap = steam.EndCap = LineCap.Round;
                    foreach (int x in new[] { 30, 48, 66 }) g.DrawBezier(steam, x, 19, x - 6, 14, x + 6, 10, x, 5);
                }
            }
            g.Restore(state);
        }

        // 5x7 dot-matrix glyphs, one string per row group.
        static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            {'0', "01110 10001 10011 10101 11001 10001 01110"},
            {'1', "00100 01100 00100 00100 00100 00100 01110"},
            {'2', "01110 10001 00001 00010 00100 01000 11111"},
            {'3', "11110 00001 00001 01110 00001 00001 11110"},
            {'4', "00010 00110 01010 10010 11111 00010 00010"},
            {'5', "11111 10000 11110 00001 00001 10001 01110"},
            {'6', "00110 01000 10000 11110 10001 10001 01110"},
            {'7', "11111 00001 00010 00100 01000 01000 01000"},
            {'8', "01110 10001 10001 01110 10001 10001 01110"},
            {'9', "01110 10001 10001 01111 00001 00010 01100"},
            {':', "0 0 1 0 1 0 0"},
            {'m', "00000 00000 11010 10101 10101 10101 10101"},
            {'h', "10000 10000 10110 11001 10001 10001 10001"},
            {'\u221E', "000000000 000000000 011000110 100101001 011000110 000000000 000000000"}
        };

        public static void Dots(Graphics g, string text, float centerX, float top, float cell, Color color)
        {
            int columns = -1;
            foreach (char c in text) columns += Glyphs[c].IndexOf(' ') + 1;
            float x = centerX - columns * cell / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush b = new SolidBrush(color))
                foreach (char c in text)
                {
                    string[] rows = Glyphs[c].Split(' ');
                    for (int r = 0; r < rows.Length; r++)
                        for (int i = 0; i < rows[r].Length; i++)
                            if (rows[r][i] == '1') g.FillEllipse(b, x + i * cell, top + r * cell, cell * .82f, cell * .82f);
                    x += (rows[0].Length + 1) * cell;
                }
        }

        public static Icon TrayIcon(bool active, float fill)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Brush b = new SolidBrush(Surface)) g.FillEllipse(b, 0, 0, 31, 31);
                    Cup(g, new RectangleF(3, 3, 27, 27), active, fill);
                }
                IntPtr h = bmp.GetHicon();
                Icon icon = (Icon)Icon.FromHandle(h).Clone();
                if (Native.OnWindows) Native.DestroyIcon(h);
                return icon;
            }
        }
    }

    class MainForm : Form
    {
        const int W = 360, H = 544;
        readonly Session session = new Session(Settings.Get("Selected", 15));
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        bool stopOnLock = Settings.Get("StopOnLock", 1) == 1;
        bool onTop = Settings.Get("OnTop", 0) == 1;
        int guard = Settings.Get("BatteryGuard", 15);
        bool exiting, startHidden;
        string iconKey = "";
        float scale = 1f;

        public MainForm(bool hidden)
        {
            startHidden = hidden;
            Text = "Stay Awake";
            BackColor = Art.Black;
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
            ClientSize = new Size((int)(W * scale), (int)(H * scale));
            TopMost = onTop;
            Icon = Art.TrayIcon(true, 1f);

            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Toggle(); };
            tray.DoubleClick += delegate { ShowWindow(); };
            menu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e) { BuildMenu(); e.Cancel = false; };
            BuildMenu();

            timer.Interval = 500;
            timer.Tick += delegate { Tick(); };
            timer.Start();

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerMode;
            tray.Visible = true;
            Refresh_();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (startHidden)
            {
                startHidden = false;
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Ctrl+Alt+C toggles from anywhere (stands in for the Quick Settings tile).
            if (Native.OnWindows) Native.RegisterHotKey(Handle, 1, 0x0002 | 0x0001 | 0x4000, (uint)Keys.C);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY) Toggle();
            base.WndProc(ref m);
        }

        // ---- actions ----

        bool BatteryLow()
        {
            if (guard == 0 || !Native.OnWindows) return false;
            PowerStatus p = SystemInformation.PowerStatus;
            float level = p.BatteryLifePercent;
            int percent = level >= 0f && level <= 1f ? (int)Math.Round(level * 100) : -1;
            return Session.BatteryTooLow(guard, p.PowerLineStatus == PowerLineStatus.Offline, percent);
        }

        void Start(int minutes)
        {
            if (BatteryLow())
            {
                Notify("Not started: battery is at or below " + guard + "%.");
                return;
            }
            session.Start(minutes, DateTime.UtcNow);
            Settings.Set("Selected", session.Selected);
            Native.KeepAwake(true);
            Refresh_();
        }

        void Stop(string reason)
        {
            if (!session.Active) return;
            session.Stop();
            Native.KeepAwake(false);
            if (reason != null) Notify(reason);
            Refresh_();
        }

        void Toggle()
        {
            if (session.Active) Stop(null); else Start(session.Selected);
        }

        void StepPreset(int direction)
        {
            int next = Session.Step(session.Selected, direction);
            if (next == session.Selected) return;
            if (session.Active) { Start(next); return; }
            session.Select(next);
            Settings.Set("Selected", next);
            Refresh_();
        }

        void Extend()
        {
            session.Extend(5, DateTime.UtcNow);
            Refresh_();
        }

        void Tick()
        {
            if (session.Expire(DateTime.UtcNow))
            {
                Native.KeepAwake(false);
                Notify("Time is up. Your normal sleep settings apply again.");
            }
            else if (session.Active && BatteryLow())
                Stop("Stopped: battery is at or below " + guard + "%.");
            Refresh_();
        }

        void Notify(string text)
        {
            tray.ShowBalloonTip(4000, "Stay Awake", text, ToolTipIcon.Info);
        }

        void OnSessionSwitch(object s, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock && stopOnLock)
                BeginInvoke((MethodInvoker)delegate { Stop(null); });
        }

        void OnPowerMode(object s, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend && stopOnLock)
                BeginInvoke((MethodInvoker)delegate { Stop(null); });
        }

        void ShowWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        // ---- menu ----

        ToolStripMenuItem Item(string text, bool check, EventHandler click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text, null, click);
            item.Checked = check;
            return item;
        }

        void BuildMenu()
        {
            menu.Items.Clear();
            menu.Items.Add(Item(session.Active ? "Stop" : "Start", false, delegate { Toggle(); }));
            if (session.Active && !session.Infinite)
                menu.Items.Add(Item("+5 minutes", false, delegate { Extend(); }));
            menu.Items.Add(new ToolStripSeparator());
            foreach (int p in Session.Presets)
            {
                int minutes = p;
                menu.Items.Add(Item(p == 0 ? "Infinite" : p + " minutes",
                    session.Active && session.Selected == p, delegate { Start(minutes); }));
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Stop on screen lock or sleep", stopOnLock, delegate
            {
                stopOnLock = !stopOnLock;
                Settings.Set("StopOnLock", stopOnLock ? 1 : 0);
                Invalidate();
            }));
            ToolStripMenuItem battery = new ToolStripMenuItem("Low battery cutoff");
            foreach (int p in Session.Guards)
            {
                int value = p;
                battery.DropDownItems.Add(Item(p == 0 ? "Off" : p + "%", guard == p, delegate
                {
                    guard = value;
                    Settings.Set("BatteryGuard", value);
                    Invalidate();
                }));
            }
            menu.Items.Add(battery);
            menu.Items.Add(Item("Keep window on top", onTop, delegate
            {
                onTop = !onTop;
                TopMost = onTop;
                Settings.Set("OnTop", onTop ? 1 : 0);
            }));
            menu.Items.Add(Item("Start with Windows", Settings.RunAtLogin, delegate
            {
                Settings.RunAtLogin = !Settings.RunAtLogin;
            }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Open window", false, delegate { ShowWindow(); }));
            menu.Items.Add(Item("Exit", false, delegate { exiting = true; Close(); }));
        }

        // ---- drawing and input ----

        void Refresh_()
        {
            DateTime now = DateTime.UtcNow;
            string status = !session.Active ? "off" : session.Infinite ? "on (infinite)"
                : Session.Clock(session.Remaining(now)) + " left";
            tray.Text = "Stay Awake: " + status;
            float fill = session.Progress(now);
            string key = session.Active + ":" + (int)(fill * 20);
            if (key != iconKey)
            {
                iconKey = key;
                Icon old = tray.Icon;
                tray.Icon = Art.TrayIcon(session.Active, fill);
                if (old != null) old.Dispose();
            }
            if (Visible) Invalidate();
        }

        static RectangleF PresetBox(int i) { return new RectangleF(20 + i * 65, 390, 60, 40); }
        static readonly RectangleF CupBox = new RectangleF(100, 40, 160, 160);
        static readonly RectangleF ExtendBox = new RectangleF(120, 446, 120, 32);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DateTime now = DateTime.UtcNow;
            Art.Cup(g, CupBox, session.Active, session.Progress(now));

            string time = session.Active && !session.Infinite
                ? Session.Clock(session.Remaining(now)) : Session.Label(session.Selected);
            Art.Dots(g, time, W / 2f, 240, time.Length > 5 ? 7f : 9f, session.Active ? Art.White : Art.Muted);

            Caption(g, session.Active ? "AWAKE  \u00B7  click the cup to stop" : "OFF  \u00B7  click the cup to start",
                new RectangleF(0, 330, W, 24), session.Active ? Art.Red : Art.Muted);
            Caption(g, "Lock stop " + (stopOnLock ? "on" : "off") + "  \u00B7  Battery cutoff " + (guard == 0 ? "off" : guard + "%"),
                new RectangleF(0, 354, W, 20), Art.Muted);

            for (int i = 0; i < Session.Presets.Length; i++)
                Button(g, PresetBox(i), Session.Label(Session.Presets[i]), Session.Presets[i] == session.Selected);
            if (session.Active && !session.Infinite) Button(g, ExtendBox, "+5 MIN", false);
            Caption(g, "Right-click for settings  \u00B7  Ctrl+Alt+C", new RectangleF(0, 490, W, 20), Art.Muted);
            Caption(g, "Made by Tanim", new RectangleF(0, 514, W, 20), Art.White);
        }

        static void Caption(Graphics g, string text, RectangleF box, Color color)
        {
            using (Font f = new Font("Segoe UI", 12f, GraphicsUnit.Pixel))
            using (Brush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, b, box, sf);
            }
        }

        static void Button(Graphics g, RectangleF r, string text, bool selected)
        {
            using (Brush b = new SolidBrush(selected ? Art.Red : Art.Surface)) g.FillRectangle(b, r);
            using (Pen p = new Pen(selected ? Art.Red : Art.Border)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            Caption(g, text, r, Art.White);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Right) { BuildMenu(); menu.Show(this, e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            PointF p = new PointF(e.X / scale, e.Y / scale);
            if (CupBox.Contains(p)) { Toggle(); return; }
            if (session.Active && !session.Infinite && ExtendBox.Contains(p)) { Extend(); return; }
            for (int i = 0; i < Session.Presets.Length; i++)
                if (PresetBox(i).Contains(p))
                {
                    if (session.Active) Start(Session.Presets[i]);
                    else { session.Select(Session.Presets[i]); Settings.Set("Selected", session.Selected); Refresh_(); }
                }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            StepPreset(Math.Sign(e.Delta));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) StepPreset(-1);
            else if (e.KeyCode == Keys.Right) StepPreset(1);
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Toggle();
            else if (e.KeyCode == Keys.Escape) Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // The X button hides to the tray; Exit (or Windows shutting down) really closes.
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            Native.KeepAwake(false);
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerMode;
            if (Native.OnWindows && IsHandleCreated) Native.UnregisterHotKey(Handle, 1);
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosing(e);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            using (Mutex mutex = new Mutex(true, "StayAwake.SingleInstance", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Stay Awake is already running. Look for the cup icon in the system tray.", "Stay Awake");
                    return;
                }
                if (Native.OnWindows) Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(Array.IndexOf(args, "--tray") >= 0));
            }
        }
    }
}
