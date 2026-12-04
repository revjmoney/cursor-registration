using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public class NoticeWin { public Sprite Win; public DateTime Dies; public string Title, Body; }

public class App {
    public const string Name = "Cursor Registration", Dept = "Department of Motor Pointers";
    public readonly IShell Shell; public readonly Random Rnd; public readonly Func<DateTime> Now;
    public Settings Set; public Odometer Odo = new Odometer(); public bool Ended, Holder;
    public DmvWindow Dmv; public Sprite Boot; public readonly List<NoticeWin> Notices = new List<NoticeWin>();
    public DateTime Started, LastMove, DemoBootUntil = DateTime.MinValue; public bool DemoBootAfterVisit;
    public List<List<Point>> LastSignature;
    public string LastNotice = "";
    DateTime lastTick, lastRetry, lastSave, lastTip, lastFull; bool full, ending, wasBooted, graceWarned; DateTime lastRaise; Icon trayIcon; string tip = "";
    Host host; ContextMenuStrip menu; ToolStripMenuItem odoItem, payItem;
    // boot physics
    PointF bootPos, bootVel; bool bootPlaced; int bootTickets = -1; float bootScale; double bootSwing = 99, travelSinceStop; DateTime lastClunk = DateTime.MinValue;

    public App(IShell s, Func<DateTime> now, Random r) { Shell = s; Now = now; Rnd = r; }
    public IntPtr HostHandle { get { return host.Handle; } }
    public Registration Reg { get { return Set.Reg; } }
    public double Miles { get { return Set.Miles; } }

    // Ctrl+Alt+Q is shared by every Office program: the first one holds it, later ones listen for the leave message.
    public bool Start() {
        host = new Host(this); IntPtr h = host.Handle;
        if (Shell.RegisterQuit(h)) { Holder = true; Shell.HoldOffice(); }
        else if (!Shell.OfficeHolds()) { host.Dispose(); Ended = true; return false; }
        Set = Settings.Load(Shell.SettingsDir);
        Odo.Miles = Set.Miles; Odo.Metres = Set.Metres;
        DateTime now = Now(); Started = lastTick = lastRetry = lastSave = LastMove = now; lastTip = lastFull = DateTime.MinValue;
        wasBooted = Reg.Booted; quietMiles = Set.Miles;
        BuildMenu();
        return true;
    }

    public void Tick() {
        if (Ended) return;
        DateTime now = Now(); double dt = Math.Max(0, Math.Min(1, (now - lastTick).TotalSeconds)); lastTick = now;
        if (!Holder && (now - lastRetry).TotalSeconds >= 5) { lastRetry = now; if (Shell.RegisterQuit(host.Handle)) { Holder = true; Shell.HoldOffice(); } }
        for (int i = Notices.Count - 1; i >= 0; i--) if (now >= Notices[i].Dies) { Kill(Notices[i].Win); Notices.RemoveAt(i); }
        if ((now - lastFull).TotalSeconds >= 1) { lastFull = now; full = Shell.FullScreen(); }

        // The odometer. Only the position is read.
        Point p; bool have = Shell.TryCursor(out p);
        List<Monitor> mons = Shell.Monitors();
        if (!have) Odo.Lost();
        else {
            Monitor m = On(mons, p);
            double d = Odo.Feed(p, m, Scale.MilesPerMetre(Set.Severity));
            if (d > 0) { LastMove = now; travelSinceStop += d; }
            if ((now - LastMove).TotalSeconds < 60) Set.ActiveSeconds += dt;   // time at the PC, for retuning the mile
            Set.Miles = Odo.Miles; Set.Metres = Odo.Metres;
        }

        if (Dmv != null) StepVisit(now);

        // Quiet hours: the odometer keeps counting, but nobody is inspected, booted or ticketed, and nothing is announced.
        bool hush = Hushed(now);
        // The grace period does not run down during quiet hours: miles driven then are added to it.
        if (hush && Reg.State == State.Grace && Miles > quietMiles) { Reg.GraceEnds += Miles - quietMiles; Reg.GraceVisitAt += Miles - quietMiles; }
        quietMiles = Miles;
        if (hush && Reg.Booted) Reg.LastTicket = now;   // the next citation is a full two minutes after quiet, never at once
        Change c = Reg.Update(Miles, now, (now - LastMove).TotalSeconds, full || hush);
        if (hush) c &= ~(Change.Lapsed | Change.GraceVisit);
        if ((c & Change.Lapsed) != 0) { Notice(Dept, "Your pointer's registration has expired. Do not park it.", 8); Set.Save(); }
        if ((c & Change.Booted) != 0) { Play("clunk"); Notice("Parking Enforcement", "Citation No. " + (Reg.License * 1000 + 412).ToString("00000") + ". Pointer parked in a no-parking zone with expired registration. Fine: " + Reg.Fine + " px. The ticket is under your wiper. You cannot reach it from inside the vehicle. Pay at the DMV (tray menu).", 12); Set.Save(); }
        if ((c & Change.GraceVisit) != 0 && !graceWarned) { graceWarned = true; Notice(Dept, "Reminder: your pointer's registration expires at " + Reg.GraceEnds.ToString("0") + " mi. Please come in.", 8); }
        if (Reg.State != State.Grace) graceWarned = false;
        if ((c & Change.Ticket) != 0 && (c & Change.Booted) == 0) { Notice("Parking Enforcement", "Another citation. Still parked. Fine now " + Reg.Fine + " px.", 8); Set.Save(); }

        if (Dmv == null && have && !hush && MayInterrupt(now)) {
            bool due = Reg.State == State.Due, graceVisit = Reg.State == State.Grace && !Reg.GraceOffered && Miles >= Reg.GraceVisitAt;
            if ((due || graceVisit) && Reg.GapOk(now, Set.Severity)) OpenVisit(false);
        }

        UpdateBoot(now, have && !(hush && now >= DemoBootUntil), p, mons);   // a boot is put away during quiet hours (a demonstration you asked for still shows)
        if (Reg.Booted != wasBooted) { wasBooted = Reg.Booted; SetTray(); }
        if ((now - lastSave).TotalSeconds >= 60) { lastSave = now; Save(); }
        if ((now - lastTip).TotalSeconds >= 1) { lastTip = now; string t = Tip(); if (t != tip) { tip = t; Shell.SetTip(t); } }
    }

    // The Department of Quiet Hours: asked at most once a second; quiet lasts 2 minutes past what it says.
    public const double QuietGrace = 120;
    public bool QuietNow; DateTime quietChecked, quietEnded; double quietMiles;
    public bool Hushed(DateTime now) {
        if ((now - quietChecked).TotalSeconds >= 1 || now < quietChecked) {
            quietChecked = now; bool q = false;
            try { q = Shell.OfficeQuiet(); } catch (Exception) { }
            if (QuietNow && !q) quietEnded = now;
            QuietNow = q;
        }
        if (now < quietEnded) quietEnded = now;   // the clock went back: the grace starts again, never ends early
        return QuietNow || (now - quietEnded).TotalSeconds < QuietGrace;
    }

    public bool MayInterrupt(DateTime now) {
        return (now - Started).TotalMinutes >= Scale.StartupMinutes && !full && !Shell.FullScreen() && (now - LastMove).TotalSeconds < 10 && !Shell.ButtonsDown && !DemoRunning;
    }
    public bool DemoRunning { get { return (Dmv != null && Dmv.Visit.Demo) || Lastly() < DemoBootUntil; } }
    DateTime Lastly() { return lastTick; }

    static Monitor On(List<Monitor> mons, Point p) {
        foreach (Monitor m in mons) if (m.Bounds.Contains(p)) return m;
        return null;
    }
    Monitor Under(Point p, List<Monitor> mons) {
        Monitor m = On(mons, p); if (m != null) return m;
        foreach (Monitor x in mons) if (x.Bounds.Contains(0, 0)) return x;
        return mons.Count > 0 ? mons[0] : null;
    }

    public string Tip() {
        string mi = "Odometer: " + Miles.ToString("0.0") + " mi. ";
        switch (Reg.State) {
            case State.Due: return mi + "INSPECTION DUE";
            case State.Grace: return mi + "Expires at " + Reg.GraceEnds.ToString("0") + " mi";
            case State.Lapsed: return mi + "REGISTRATION LAPSED";
            case State.Booted: return mi + "BOOTED, fine " + Reg.Fine + " px";
            default: return mi + "Next inspection: " + Reg.NextDue.ToString("0") + " mi.";
        }
    }

    // The DMV comes to you.
    public void OpenVisit(bool demo) {
        if (Ended || Dmv != null) return;
        DateTime now = Now();
        Visit v = new Visit(Rnd, now, demo ? 0 : (Reg.Booted ? Reg.Tickets : 0), Miles, demo ? Reg.License : Reg.License + 1, demo);
        if (!demo) { Reg.LastVisit = now; if (Reg.State == State.Grace) Reg.GraceOffered = true; Save(); }
        Point p; if (!Shell.TryCursor(out p)) p = Point.Empty;
        List<Monitor> mons = Shell.Monitors(); Monitor m = Under(p, mons);
        float s = m == null ? 1f : m.Scale; Rectangle b = m == null ? new Rectangle(0, 0, 1920, 1080) : m.Bounds;
        int w = (int)Math.Round(Visit.W * s), h = (int)Math.Round(Visit.H * s);
        Rectangle at = new Rectangle(b.X + (b.Width - w) / 2, b.Y + (b.Height - h) / 2, w, h); at.Offset(Shell.Offset);
        Dmv = new DmvWindow(v, at, s);
        Dmv.Changed = delegate { if (!Ended && Dmv != null) Later(delegate { if (Dmv != null) StepVisit(Now()); }); };
        Dmv.Show();
        Play(v.Cashier ? "ding" : "chime");
    }

    void StepVisit(DateTime now) {
        DmvWindow d = Dmv; if (d == null) return;
        Visit v = d.Visit; v.Tick(now);
        if (v.Step != Step.License && !v.Finished) v.ExpiresAt = Miles + Scale.Interval;
        if (v.Sounds.Count > 0) { Play(v.Sounds[v.Sounds.Count - 1]); v.Sounds.Clear(); }
        d.Refresh2();
        if (!v.Finished) return;
        Dmv = null; Kill(d);
        if (v.Demo) {
            if (DemoBootAfterVisit) { DemoBootAfterVisit = false; DemoBootUntil = now.AddSeconds(20); Play("clunk"); Notice("Parking Enforcement", "Demonstration boot. It comes off by itself in 20 seconds. Real ones do not.", 6); }
            return;
        }
        if (v.Approved) {
            bool wasB = Reg.Booted;
            Reg.Renewed(v.ExpiresAt - Scale.Interval); LastSignature = v.Strokes;
            if (wasB) Play("clunk");
            Notice(Dept, (wasB ? "Fine paid. The boot has been removed. " : "") + "Registration renewed. License No. P-" + Reg.License.ToString("000000") + ". Next inspection at " + Reg.NextDue.ToString("0") + " mi.", 8);
        } else {
            if (Reg.State == State.Due) { Reg.Skipped(Miles); Notice(Dept, "You left the line. Your registration expires in " + Scale.Grace + " miles, at " + Reg.GraceEnds.ToString("0") + " mi.", 8); }
            else if (Reg.State == State.Grace) Notice(Dept, "You left the line again. Your registration expires at " + Reg.GraceEnds.ToString("0") + " mi.", 7);
            else if (Reg.Booted) Notice(Dept, "You left the line. The boot stays on.", 6);
            else Notice(Dept, "You left the line. Your registration is still expired.", 6);
        }
        Save();
    }

    // Tray: Visit the DMV, or Pay my tickets.
    public void VisitNow() {
        if (Ended) return;
        if (Dmv != null) { Dmv.Raise(); return; }
        if (Reg.State == State.Valid) { Notice(Dept, "Your registration is current. Please do not come in.", 6); return; }
        OpenVisit(false);
    }
    void DoubleClick() { if (!Ended) Later(VisitNow); }

    public void ShowLicense() {
        if (Ended) return;
        List<Monitor> ms = Shell.Monitors(); if (ms.Count == 0) return;
        Monitor m = Under(Point.Empty, ms);
        double expires = Reg.State == State.Valid ? Reg.NextDue : Reg.NextDue;
        Bitmap b = Pictures.License(Reg.License, expires, LastSignature, m.Scale);
        AddNotice("License", Reg.State == State.Valid ? "valid" : "expired", b, m, 8);
        if (Reg.State != State.Valid) Notice(Dept, "This license is expired. Doris is aware.", 8);
    }

    public void RunDemo() { if (Ended || Dmv != null) return; DemoBootAfterVisit = true; OpenVisit(true); }
    public void RunBootDemo() { if (Ended) return; DemoBootUntil = Now().AddSeconds(20); Play("clunk"); }

    // The boot follows the pointer, a little late, and never covers the tip.
    void UpdateBoot(DateTime now, bool have, Point p, List<Monitor> mons) {
        bool want = (Reg.Booted || now < DemoBootUntil) && have && !full;
        if (!want) { if (Boot != null) { Kill(Boot); Boot = null; bootPlaced = false; } return; }
        Monitor m = Under(p, mons); float s = m == null ? 1f : m.Scale;
        PointF target = new PointF(p.X + 10 * s, p.Y + 20 * s);
        if (!bootPlaced) { bootPos = target; bootVel = PointF.Empty; bootPlaced = true; }
        bootVel = new PointF(bootVel.X * 0.62f + (target.X - bootPos.X) * 0.16f, bootVel.Y * 0.62f + (target.Y - bootPos.Y) * 0.16f);
        bootPos = new PointF(bootPos.X + bootVel.X, bootPos.Y + bootVel.Y);
        bootPos = new PointF(Math.Max(bootPos.X, p.X + 4 * s), Math.Max(bootPos.Y, p.Y + 4 * s));
        double speed = Math.Sqrt(bootVel.X * bootVel.X + bootVel.Y * bootVel.Y);
        if (speed < 0.4 && travelSinceStop > 0) {
            if (travelSinceStop > 400 * s && (now - lastClunk).TotalSeconds > 8) { lastClunk = now; Play("clunk"); }
            travelSinceStop = 0;
        }
        double swing = Math.Round(Math.Max(-1, Math.Min(1, -bootVel.X / 30.0)) * 5) / 5;
        int tickets = Reg.Booted ? Reg.Tickets : 1;
        Point at = new Point((int)bootPos.X + Shell.Offset.X, (int)bootPos.Y + Shell.Offset.Y);
        if (Boot == null) Boot = new Sprite();
        else if ((now - lastRaise).TotalSeconds >= 1) { lastRaise = now; Boot.Raise(); }   // stay above the DMV and other topmost windows
        if (tickets != bootTickets || s != bootScale || swing != bootSwing || !Boot.Visible) {
            bootTickets = tickets; bootScale = s; bootSwing = swing;
            using (Bitmap b = Pictures.Boot(tickets, Registration.FineFor(tickets), s, swing)) Boot.Picture(b, at);
        } else Boot.MoveTo(at);
    }
    // For tests: where the boot is, in real screen coordinates.
    public Rectangle BootArea { get { if (Boot == null) return Rectangle.Empty; Rectangle r = Boot.Area; r.Offset(-Shell.Offset.X, -Shell.Offset.Y); return r; } }

    public void Notice(string title, string body, double secs) {
        LastNotice = body;
        if (Ended) return;
        List<Monitor> ms = Shell.Monitors(); if (ms.Count == 0) return;
        Monitor m = Under(Point.Empty, ms);
        AddNotice(title, body, Pictures.Notice(title, body, m.Scale), m, secs);
    }
    void AddNotice(string title, string body, Bitmap b, Monitor m, double secs) {
        int pad = (int)(16 * m.Scale), y = m.Bounds.Bottom - pad;
        foreach (NoticeWin n in Notices) y = Math.Min(y, n.Win.At.Y - Shell.Offset.Y - pad / 2);
        if (y - b.Height < m.Bounds.Top) { foreach (NoticeWin n in Notices) Kill(n.Win); Notices.Clear(); y = m.Bounds.Bottom - pad; }
        Point at = new Point(m.Bounds.Right - b.Width - pad + Shell.Offset.X, y - b.Height + Shell.Offset.Y);
        Sprite o = new Sprite(); o.Picture(b, at); b.Dispose();
        NoticeWin w = new NoticeWin(); w.Title = title; w.Body = body; w.Win = o; w.Dies = Now().AddSeconds(secs); Notices.Add(w);
    }
    static void Kill(Form f) { try { f.Close(); f.Dispose(); } catch (Exception) { } }
    public void Later(Action a) { try { if (!Ended && host != null && host.IsHandleCreated) host.BeginInvoke(a); } catch (Exception) { End(); } }
    public void Play(string name) { if (Ended || Set == null || Set.Mute) return; byte[] w = Sounds.Named(name); if (w != null) Shell.Play(w); }
    void Save() { if (Set != null) Set.Save(); }

    void BuildMenu() {
        menu = new ContextMenuStrip();
        odoItem = new ToolStripMenuItem("Odometer"); odoItem.Enabled = false;
        payItem = Item("Pay my tickets", VisitNow);
        menu.Opening += delegate { odoItem.Text = Tip(); payItem.Visible = Reg.Booted; };
        ToolStripMenuItem sev = new ToolStripMenuItem("Severity");
        foreach (Severity s in Enum.GetValues(typeof(Severity))) {
            Severity v = s; ToolStripMenuItem i = new ToolStripMenuItem(s.ToString()); i.Checked = Set.Severity == s;
            i.Click += delegate { if (Ended) return; Set.Severity = v; Save(); foreach (ToolStripMenuItem o in sev.DropDownItems) o.Checked = o.Text == v.ToString(); };
            sev.DropDownItems.Add(i);
        }
        ToolStripMenuItem demo = new ToolStripMenuItem("Demonstration");
        demo.DropDownItems.Add(Item("Full visit, then a boot", RunDemo));
        demo.DropDownItems.Add(Item("Boot only (20 seconds)", RunBootDemo));
        ToolStripMenuItem mute = new ToolStripMenuItem("Mute"); mute.Checked = Set.Mute;
        mute.Click += delegate { if (Ended) return; Set.Mute = !Set.Mute; mute.Checked = Set.Mute; Save(); };
        menu.Items.Add(odoItem); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item("Visit the DMV", VisitNow)); menu.Items.Add(payItem); menu.Items.Add(Item("Show my license", ShowLicense));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(sev); menu.Items.Add(demo); menu.Items.Add(mute); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item("Leave the DMV (Ctrl+Alt+Q)", Quit));
        SetTray();
    }
    void SetTray() { Icon old = trayIcon; trayIcon = Pictures.TrayIcon(Reg.Booted); Shell.ShowTray(menu, trayIcon, Tip(), DoubleClick); if (old != null) old.Dispose(); }
    ToolStripMenuItem Item(string text, Action a) { ToolStripMenuItem i = new ToolStripMenuItem(text); i.Click += delegate { if (!Ended) a(); }; return i; }
    public ContextMenuStrip Menu { get { return menu; } }

    // Ctrl+Alt+Q: every Office program leaves.
    public void Quit() { if (Ended) return; if (Holder) Shell.BroadcastLeave(); End(); }

    public void End() {
        if (Ended || ending) return;
        ending = true;
        try { Save(); } catch (Exception) { }
        Ended = true;
        Action[] steps = {
            delegate { if (Holder) Shell.UnregisterQuit(host.Handle); Holder = false; },
            delegate { if (Dmv != null) { DmvWindow d = Dmv; Dmv = null; Kill(d); } },
            delegate { if (Boot != null) { Kill(Boot); Boot = null; } },
            delegate { foreach (NoticeWin n in Notices) Kill(n.Win); Notices.Clear(); },
            delegate { List<Form> left = new List<Form>(); foreach (Form f in Application.OpenForms) if (f is Sprite || f is DmvWindow) left.Add(f); foreach (Form f in left) Kill(f); },
            delegate { Shell.Dispose(); },
            delegate { if (menu != null) menu.Dispose(); },
            delegate { if (trayIcon != null) trayIcon.Dispose(); },
            delegate { host.Dispose(); } };
        foreach (Action s in steps) { try { s(); } catch (Exception) { } }
    }

    // A hidden top-level window (not message-only, and not owned), so the Office leave broadcast reaches it.
    class Host : Form {
        readonly App a;
        // Never shown. ShowInTaskbar = false would give it a hidden owner, and broadcasts skip owned windows.
        public Host(App app) { a = app; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Location = new Point(-32000, -32000); Size = new Size(1, 1); }
        protected override void WndProc(ref Message m) {
            try {
                if (m.Msg == 0x312) { if (m.WParam.ToInt32() == 95) a.Quit(); return; }
                if (a.Shell != null && m.Msg == a.Shell.LeaveMessage && m.Msg != 0) { a.End(); return; }
            } catch (Exception) { a.End(); return; }
            base.WndProc(ref m);
        }
    }
}

static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static App app;
    static void Crash() { try { if (app != null) app.End(); } catch (Exception) { } Environment.Exit(1); }
    [STAThread]
    static void Main(string[] args) {
        try { if (!SetProcessDpiAwarenessContext((IntPtr)(-4))) SetProcessDPIAware(); } catch (Exception) { try { SetProcessDPIAware(); } catch (Exception) { } }
        Application.EnableVisualStyles(); OfficeIcon.UseForWindows();
        // Installed before any window exists: any fault anywhere removes every window at once.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate { Crash(); };
        AppDomain.CurrentDomain.UnhandledException += delegate { Crash(); };
        string sw = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        RealShell shell = new RealShell();
        if (sw == "/forget") {
            System.Threading.Mutex running;
            if (System.Threading.Mutex.TryOpenExisting(@"Local\CursorRegistration", out running)) { running.Dispose(); shell.Dispose(); MessageBox.Show("Cursor Registration is still running. Leave the DMV first (Ctrl+Alt+Q), then run /forget again.", App.Name); return; }
            try { if (Directory.Exists(shell.SettingsDir)) Directory.Delete(shell.SettingsDir, true); } catch (Exception) { }
            MessageBox.Show("Your pointer's records have been shredded.", App.Name); shell.Dispose(); return;
        }
        bool mine; System.Threading.Mutex one = new System.Threading.Mutex(true, @"Local\CursorRegistration", out mine);
        if (!mine) { shell.Dispose(); MessageBox.Show("The Department of Motor Pointers is already open. Please take a number.", App.Name); return; }
        app = new App(shell, delegate { return DateTime.Now; }, new Random());
        if (!app.Start()) {
            shell.Dispose();
            MessageBox.Show("Ctrl+Alt+Q is in use by another program. Cursor Registration will not start without a way out.", App.Name);
            return;
        }
        Timer t = new Timer(); t.Interval = 33;
        t.Tick += delegate { if (app.Ended) { t.Stop(); Application.ExitThread(); return; } try { app.Tick(); } catch (Exception) { app.End(); } };
        t.Start();
        if (sw == "/demo") app.RunDemo();
        else if (sw == "/boot") app.RunBootDemo();
        Application.Run();
        GC.KeepAlive(one);
    }
}
