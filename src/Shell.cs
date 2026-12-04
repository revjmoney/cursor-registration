using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

public class Monitor {
    public Rectangle Bounds; public float Scale = 1f; public double MetresPerPixel = 0.0254 / 96;
    public Monitor(Rectangle b, float s) { Bounds = b; Scale = s; MetresPerPixel = 0.0254 / (96 * s); }
    public Monitor(Rectangle b, float s, double mpp) { Bounds = b; Scale = s; MetresPerPixel = mpp; }
}

// Everything that touches the real PC. Tests use a fake.
// The pointer is only ever read. Nothing here moves it, hides it or changes a Windows setting.
public interface IShell : IDisposable {
    List<Monitor> Monitors();
    bool TryCursor(out Point p);
    bool ButtonsDown { get; }
    int IdleSeconds { get; }
    bool FullScreen();
    Point Offset { get; }
    bool MayActivate { get; }
    bool RegisterQuit(IntPtr h);
    void UnregisterQuit(IntPtr h);
    bool OfficeHolds();
    void HoldOffice();
    void BroadcastLeave();
    bool OfficeQuiet();   // the Department of Quiet Hours (Office No. 7)
    int LeaveMessage { get; }
    void Play(byte[] wav);
    void ShowTray(ContextMenuStrip menu, Icon icon, string tip, Action doubleClick);
    void SetTip(string tip);
    string SettingsDir { get; }
}

public class RealShell : IShell {
    public const string OfficeMutex = "Local\\OfficeOfUselessSoftware.QuitKey", OfficeLeave = "OfficeOfUselessSoftware.Leave";
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public uint Size, Time; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUT i);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, uint flags);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateDC(string driver, string device, string output, IntPtr mode);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc, int i);

    NotifyIcon tray; SoundPlayer player; MemoryStream wav; Mutex office; readonly int leave;
    List<Monitor> mons; DateTime monsAt;

    public RealShell() { leave = RegisterWindowMessage(OfficeLeave); }

    // Re-read at most every 5 seconds (monitors are rarely plugged in or out).
    public List<Monitor> Monitors() {
        if (mons != null && (DateTime.Now - monsAt).TotalSeconds < 5) return new List<Monitor>(mons);
        List<Monitor> l = new List<Monitor>();
        foreach (Screen s in Screen.AllScreens) {
            float scale = 1f;
            try { uint dx, dy; if (GetDpiForMonitor(MonitorFromPoint(new Point(s.Bounds.X + s.Bounds.Width / 2, s.Bounds.Y + s.Bounds.Height / 2), 2), 0, out dx, out dy) == 0) scale = dx / 96f; } catch (Exception) { }
            l.Add(new Monitor(s.Bounds, scale, MetresPerPixel(s, scale)));
        }
        mons = l; monsAt = DateTime.Now;
        return new List<Monitor>(l);
    }
    // The monitor's real width, as the monitor reports it. Implausible answers (TVs, projectors, zero) fall back to 96 dpi times the scale.
    static double MetresPerPixel(Screen s, float scale) {
        double fallback = 0.0254 / (96 * scale);
        IntPtr dc = IntPtr.Zero;
        try {
            dc = CreateDC("DISPLAY", s.DeviceName, null, IntPtr.Zero); if (dc == IntPtr.Zero) return fallback;
            int mm = GetDeviceCaps(dc, 4), px = s.Bounds.Width;
            if (mm <= 0 || px <= 0) return fallback;
            double dpi = px / (mm / 25.4);
            return dpi >= 50 && dpi <= 400 ? 0.0254 / dpi : fallback;
        } catch (Exception) { return fallback; }
        finally { if (dc != IntPtr.Zero) DeleteDC(dc); }
    }
    // GetCursorPos fails on the lock screen and secure desktop; those samples are dropped.
    public bool TryCursor(out Point p) {
        POINT q; if (GetCursorPos(out q)) { p = new Point(q.X, q.Y); return true; }
        p = Point.Empty; return false;
    }
    // Only reads whether a mouse button is held this moment. No hook.
    public bool ButtonsDown { get { return (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0 || (GetAsyncKeyState(4) & 0x8000) != 0; } }
    public int IdleSeconds {
        get { LASTINPUT i = new LASTINPUT(); i.Size = 8; return GetLastInputInfo(ref i) ? (int)(unchecked((uint)Environment.TickCount - i.Time) / 1000) : 0; }
    }
    // A real full-screen app, on any monitor. Maximized windows fill the monitor when the taskbar auto-hides, so they never count.
    public bool FullScreen() {
        IntPtr h = GetForegroundWindow(); RECT r;
        if (h == IntPtr.Zero || IsZoomed(h) || !GetWindowRect(h, out r)) return false;
        StringBuilder c = new StringBuilder(64); GetClassName(h, c, 64); string n = c.ToString();
        if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd" || n.StartsWith("XamlExplorerHost")) return false;
        Rectangle w = Rectangle.FromLTRB(r.L, r.T, r.R, r.B), m = Screen.FromRectangle(w).Bounds;
        return w.Contains(m);
    }
    public Point Offset { get { return Point.Empty; } }
    public bool MayActivate { get { return true; } }
    public bool RegisterQuit(IntPtr h) { return RegisterHotKey(h, 95, 0x4003, 0x51); }
    public void UnregisterQuit(IntPtr h) { UnregisterHotKey(h, 95); }
    public bool OfficeHolds() { Mutex m; if (Mutex.TryOpenExisting(OfficeMutex, out m)) { m.Dispose(); return true; } return false; }
    public void HoldOffice() { if (office == null) office = new Mutex(false, OfficeMutex); }
    public void BroadcastLeave() { PostMessage((IntPtr)0xFFFF, leave, IntPtr.Zero, IntPtr.Zero); }
    public int LeaveMessage { get { return leave; } }
    // Quiet Hours protocol v1 (see the catalog's docs/quiet-protocol.md): is the Department of Quiet Hours asking us to keep quiet?
    // Never keeps a handle and never creates one; any trouble means "not quiet".
    public bool OfficeQuiet() { return QuietName(@"Local\OfficeOfUselessSoftware.Quiet") || QuietName(@"Local\OfficeOfUselessSoftware.Quiet.CursorRegistration"); }
    static bool QuietName(string name) {
        System.Threading.Mutex m = null;
        try { return System.Threading.Mutex.TryOpenExisting(name, System.Security.AccessControl.MutexRights.Synchronize, out m); }
        catch (Exception) { return false; }
        finally { if (m != null) m.Dispose(); }
    }
    public void Play(byte[] d) {
        try { if (player != null) { player.Stop(); player.Dispose(); } wav = new MemoryStream(d); player = new SoundPlayer(wav); player.Play(); } catch (Exception) { }
    }
    public void ShowTray(ContextMenuStrip menu, Icon icon, string tip, Action doubleClick) {
        if (tray == null) { tray = new NotifyIcon(); tray.DoubleClick += delegate { if (doubleClick != null) doubleClick(); }; }
        tray.Icon = icon; tray.ContextMenuStrip = menu; SetTip(tip); tray.Visible = true;
    }
    public void SetTip(string tip) { if (tray != null) tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip; }
    public string SettingsDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CursorRegistration"); } }
    public void Dispose() {
        try { if (player != null) { player.Stop(); player.Dispose(); player = null; } } catch (Exception) { }
        if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
        if (office != null) { office.Dispose(); office = null; }
    }
}

// settings.txt: plain key=value lines. Anything unreadable falls back to the default.
public class Settings {
    public Severity Severity = Severity.Standard; public bool Mute;
    public double Miles, Metres, ActiveSeconds;
    public Registration Reg = new Registration();
    string path;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static Settings Load(string dir) {
        Settings s = new Settings(); s.path = Path.Combine(dir, "settings.txt");
        try {
            if (File.Exists(s.path)) foreach (string line in File.ReadAllLines(s.path)) {
                int i = line.IndexOf('='); if (i < 0) continue;
                string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                s.Read(k, v);
            }
        } catch (Exception) { }
        Registration r = s.Reg;
        if (r.NextDue <= 0 || r.NextDue > s.Miles + Scale.Interval) r.NextDue = Math.Floor(s.Miles / Scale.Interval) * Scale.Interval + Scale.Interval;
        if (r.State == State.Grace && (r.GraceEnds <= 0 || r.GraceEnds > s.Miles + Scale.Grace)) { r.GraceEnds = s.Miles + Scale.Grace; r.GraceVisitAt = s.Miles + Scale.GraceVisit; }
        if (r.State == State.Booted && r.Tickets < 1) r.Tickets = 1;
        if (r.State != State.Booted) r.Tickets = 0;
        return s;
    }
    static bool Num(string v, out double d) { return double.TryParse(v, NumberStyles.Float, Inv, out d) && d >= 0 && d < 1e12 && !double.IsNaN(d); }
    static DateTime When(string v) { long t; return long.TryParse(v, NumberStyles.Integer, Inv, out t) && t > 0 && t < DateTime.MaxValue.Ticks ? new DateTime(t) : DateTime.MinValue; }
    void Read(string k, string v) {
        double d; int n;
        switch (k) {
            case "severity": { Severity sv; if (Enum.TryParse(v, out sv) && Enum.IsDefined(typeof(Severity), sv)) Severity = sv; break; }
            case "mute": Mute = v == "1"; break;
            case "miles": if (Num(v, out d)) Miles = d; break;
            case "metres": if (Num(v, out d)) Metres = d; break;
            case "active": if (Num(v, out d)) ActiveSeconds = d; break;
            case "state": { State st; if (Enum.TryParse(v, out st) && Enum.IsDefined(typeof(State), st)) Reg.State = st; break; }
            case "nextdue": if (Num(v, out d)) Reg.NextDue = d; break;
            case "graceends": if (Num(v, out d)) Reg.GraceEnds = d; break;
            case "gracevisit": if (Num(v, out d)) Reg.GraceVisitAt = d; break;
            case "graceoffered": Reg.GraceOffered = v == "1"; break;
            case "tickets": if (int.TryParse(v, NumberStyles.Integer, Inv, out n) && n >= 0) Reg.Tickets = Math.Min(n, Scale.MaxTickets); break;
            case "license": if (int.TryParse(v, NumberStyles.Integer, Inv, out n) && n >= 1 && n < 1000000) Reg.License = n; break;
            case "lastvisit": Reg.LastVisit = When(v); break;
            case "lastticket": Reg.LastTicket = When(v); break;
        }
    }
    public void Save() {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Registration r = Reg;
            string s = string.Join("\r\n", new string[] {
                "severity=" + Severity, "mute=" + (Mute ? 1 : 0),
                "miles=" + Miles.ToString("R", Inv), "metres=" + Metres.ToString("R", Inv), "active=" + Math.Round(ActiveSeconds).ToString(Inv),
                "state=" + r.State, "nextdue=" + r.NextDue.ToString("R", Inv), "graceends=" + r.GraceEnds.ToString("R", Inv),
                "gracevisit=" + r.GraceVisitAt.ToString("R", Inv), "graceoffered=" + (r.GraceOffered ? 1 : 0),
                "tickets=" + r.Tickets, "license=" + r.License,
                "lastvisit=" + (r.LastVisit == DateTime.MinValue ? 0 : r.LastVisit.Ticks), "lastticket=" + (r.LastTicket == DateTime.MinValue ? 0 : r.LastTicket.Ticks) }) + "\r\n";
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, s);
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        } catch (Exception) { }
    }
}
