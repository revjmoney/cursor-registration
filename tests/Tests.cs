using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A pretend PC: Rev's two monitors, a pointer we move by hand, and every window kept far off-screen.
class FakeShell : IShell {
    public List<Monitor> Mons = new List<Monitor> { new Monitor(new Rectangle(0, 0, 1920, 1080), 1.25f), new Monitor(new Rectangle(-1360, 0, 1360, 768), 1f) };
    public bool QuitFree = true, OfficeHeld, Disposed, Full, Buttons, CursorOk = true, Quiet; public int QuietChecks;
    public bool OfficeQuiet() { QuietChecks++; return Quiet; }
    public int QuitHeld, Broadcasts, Plays, Held, Tips; public string Dir; public ContextMenuStrip Menu; public Action Dbl;
    public Point Cur = new Point(500, 400);
    public List<Monitor> Monitors() { return new List<Monitor>(Mons); }
    public bool TryCursor(out Point p) { p = CursorOk ? Cur : Point.Empty; return CursorOk; }
    public bool ButtonsDown { get { return Buttons; } }
    public int IdleSeconds { get { return 0; } }
    public bool FullScreen() { return Full; }
    public Point Offset { get { return new Point(-30000, -30000); } }
    public bool MayActivate { get { return false; } }
    public bool RegisterQuit(IntPtr h) { if (QuitFree) QuitHeld++; return QuitFree; }
    public void UnregisterQuit(IntPtr h) { QuitHeld--; }
    public bool OfficeHolds() { return OfficeHeld; }
    public void HoldOffice() { Held++; }
    public void BroadcastLeave() { Broadcasts++; }
    public int LeaveMessage { get { return 0xC0DE; } }
    public void Play(byte[] w) { Plays++; }
    public void ShowTray(ContextMenuStrip m, Icon i, string t, Action dbl) { Menu = m; Dbl = dbl; }
    public void SetTip(string t) { Tips++; }
    public string SettingsDir { get { return Dir; } }
    public void Dispose() { Disposed = true; }
}

static class Tests {
    static bool SamePixels(Icon a, Icon b) {
        using (Bitmap x = a.ToBitmap()) using (Bitmap y = b.ToBitmap()) {
            if (x.Size != y.Size) return false;
            for (int i = 0; i < x.Width; i++) for (int j = 0; j < x.Height; j++) if (x.GetPixel(i, j) != y.GetPixel(i, j)) return false;
            return true;
        }
    }

    static int passes, fails, dirs; static DateTime clock = new DateTime(2026, 12, 4, 9, 0, 0); static string root, srcDir;
    static void Ok(bool b, string what) { if (b) passes++; else { fails++; Console.WriteLine("FAIL " + what); } }
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    class Rig {
        public FakeShell S = new FakeShell(); public App A;
        public Rig() { S.Dir = Path.Combine(root, "s" + (++dirs)); }
        public Rig Go() { A = new App(S, delegate { return clock; }, new Random(7)); Ok(A.Start(), "starts"); return this; }
        public void Run(double sec, double step) { for (double i = 0; i < sec - 1e-9; i += step) { clock = clock.AddSeconds(step); A.Tick(); Application.DoEvents(); } }
        // Wiggle the pointer for a while (someone is at the PC).
        public void Wiggle(double sec) { for (double i = 0; i < sec - 1e-9; i += 0.5) { S.Cur = new Point(S.Cur.X == 500 ? 503 : 500, 400); clock = clock.AddSeconds(0.5); A.Tick(); Application.DoEvents(); } }
        public void PastStartup() { Run(Scale.StartupMinutes * 60 + 1, 30); }
        public void Key(int id) { SendMessage(A.HostHandle, 0x312, (IntPtr)id, IntPtr.Zero); }
        public Visit V { get { return A.Dmv == null ? null : A.Dmv.Visit; } }
        public void Click(string id) {
            Visit v = V; Rectangle r = v.HitRect(id); Ok(!r.IsEmpty, "has button " + id + " in " + v.Step);
            v.Click(new Point(r.X + r.Width / 2, r.Y + r.Height / 2)); A.Tick(); Application.DoEvents();
        }
        public void Sign() { Visit v = V; Rectangle s = Visit.SigBox; v.Pointer(0, new Point(s.X + 10, s.Y + 30)); for (int i = 1; i < 20; i++) v.Pointer(1, new Point(s.X + 10 + i * 12, s.Y + 30 + (i % 2) * 15)); v.Pointer(2, new Point(s.Right - 10, s.Y + 30)); }
        // Do the whole visit properly, from wherever it is.
        public void Complete() {
            for (int guard = 0; guard < 200 && V != null; guard++) {
                Visit v = V;
                switch (v.Step) {
                    case Step.Notice: Run(1.1, 0.1); Click("take"); break;
                    case Step.Cashier: Run(1.1, 0.1); Click("pay"); break;
                    case Step.Receipt: case Step.Waiting: case Step.Approved: case Step.Photo: Run(1, 0.25); break;
                    case Step.Eye: for (int i = 0; i < v.Chart[v.EyeLine].Length; i++) Click("eye:" + v.EyeLine + ":" + i); break;
                    case Step.Test: Click("ans:" + v.Qs[v.Qi].Right); break;
                    case Step.Result: Click(v.Score >= 4 ? "next" : "retake"); break;
                    case Step.Form: Click("init"); Click("use:1"); Click("col:2"); Sign(); Click("submit"); break;
                    case Step.Rejected: Click("fix"); break;
                    case Step.License: Click("done"); break;
                }
            }
            Ok(V == null, "visit completed");
        }
        public void Gone(string what) {
            Ok(A.Ended && S.QuitHeld == 0 && S.Disposed, what + ": ended, key released");
            Application.DoEvents(); Ok(Application.OpenForms.Count == 0, what + ": no window left (" + Application.OpenForms.Count + ")");
        }
    }

    static void FineTests() {
        Ok(Registration.FineFor(0) == 0 && Registration.FineFor(1) == 40 && Registration.FineFor(2) == 100 && Registration.FineFor(3) == 160, "fines 0/40/100/160");
        Ok(Registration.FineFor(10) == 580 && Registration.FineFor(11) == 580, "fine capped at 10 tickets");
        Ok(Scale.MinGap(Severity.Mild) == TimeSpan.FromHours(12) && Scale.MinGap(Severity.Standard) == TimeSpan.FromHours(2) && Scale.MinGap(Severity.Hostile) == TimeSpan.FromMinutes(40), "minimum gaps");
        Ok(Scale.MetresPerMile(Severity.Mild) > Scale.MetresPerMile(Severity.Standard) && Scale.MetresPerMile(Severity.Standard) > Scale.MetresPerMile(Severity.Hostile), "miles smaller on harsher severity");
    }

    static void OdometerTests() {
        FakeShell f = new FakeShell(); Monitor prim = f.Mons[0], left = f.Mons[1];
        Odometer o = new Odometer(); double k = Scale.MilesPerMetre(Severity.Standard);
        Ok(o.Feed(new Point(100, 100), prim, k) == 0 && o.Miles == 0, "first sample counts nothing");
        o.Feed(new Point(400, 500), prim, k);
        Ok(Math.Abs(o.Metres - 500 * prim.MetresPerPixel) < 1e-9, "3-4-5 step counted in metres");
        Ok(Math.Abs(o.Miles - o.Metres * k) < 1e-9, "metres become miles");
        double m0 = o.Metres; o.Feed(new Point(5, 400), prim, k); double m1 = o.Metres;
        o.Feed(new Point(-5, 400), left, k);
        Ok(Math.Abs(o.Metres - m1 - 10 * left.MetresPerPixel) < 1e-9, "crossing to the left monitor counts with its own size");
        double before = o.Metres; o.Feed(new Point(1900, 1000), prim, k); o.Feed(new Point(-1300, 20), left, k);
        Ok(o.Metres - before < 1e-9 || o.Towed, "a warp longer than the monitor is towing, not mileage");
        o.Feed(new Point(-1300, 20), left, k); before = o.Metres; o.Feed(new Point(-1290, 20), null, k);
        Ok(o.Metres == before && o.Towed, "a position on no monitor is not counted");
        o.Lost(); before = o.Metres; o.Feed(new Point(800, 800), prim, k);
        Ok(o.Metres == before, "after a lost sample the next one only restarts");
        Ok(new Monitor(new Rectangle(0, 0, 10, 10), 1.25f).MetresPerPixel > 0, "fallback size from scale");
        Ok(m0 > 0, "odometer moved");
    }

    static void RegistrationTests() {
        Registration r = new Registration(); DateTime t = clock;
        Ok(r.Update(499.9, t, 0, false) == Change.None && r.State == State.Valid, "valid below 500");
        Ok((r.Update(500, t, 0, false) & Change.Due) != 0 && r.State == State.Due, "due at 500");
        r.Skipped(503); Ok(r.State == State.Grace && r.GraceEnds == 553 && r.GraceVisitAt == 528, "leaving the line: grace to 553");
        Ok((r.Update(528, t, 0, false) & Change.GraceVisit) != 0, "grace reminder visit at +25");
        r.GraceOffered = true; Ok((r.Update(530, t, 0, false) & Change.GraceVisit) == 0, "grace reminder offered once");
        Ok(r.Update(552.9, t, 500, false) == Change.None && r.State == State.Grace, "grace: no tickets yet even parked");
        Ok((r.Update(553, t, 0, false) & Change.Lapsed) != 0 && r.State == State.Lapsed, "lapses at 553");
        Ok(r.Update(553, t, 119, false) == Change.None, "parked 119 s: nothing");
        Ok(r.Update(553, t, 300, true) == Change.None && r.State == State.Lapsed, "no tickets while a full-screen program is in front");
        Change c = r.Update(553, t, 120, false);
        Ok((c & Change.Booted) != 0 && r.State == State.Booted && r.Tickets == 1 && r.Fine == 40, "parked 120 s while lapsed: booted, 1 ticket");
        Ok(r.Update(553, t.AddSeconds(60), 180, false) == Change.None && r.Tickets == 1, "no second ticket within 2 minutes");
        Ok((r.Update(553, t.AddSeconds(120), 240, false) & Change.Ticket) != 0 && r.Tickets == 2 && r.Fine == 100, "second ticket after 2 more minutes");
        Ok(r.Update(553, t.AddSeconds(240), 30, false) == Change.None && r.Tickets == 2, "moving again: no ticket");
        DateTime late = t.AddHours(5); r.Update(553, late, 18000, false);
        Ok(r.Tickets == 3, "a long sleep adds one ticket, not a pile");
        for (int i = 1; i < 30; i++) r.Update(553, late.AddMinutes(2 * i), 18000 + 120 * i, false);
        Ok(r.Tickets == Scale.MaxTickets, "tickets capped at 10");
        int lic = r.License; r.Renewed(620);
        Ok(r.State == State.Valid && r.NextDue == 1120 && r.Tickets == 0 && r.License == lic + 1, "renewal: valid, next due +500, tickets cleared");
        Registration g = new Registration(); g.LastVisit = t;
        Ok(!g.GapOk(t.AddMinutes(119), Severity.Standard) && g.GapOk(t.AddMinutes(120), Severity.Standard), "standard: 2 hour gap");
        g.State = State.Grace; Ok(g.GapOk(t.AddMinutes(20), Severity.Mild), "grace reminder: 20 minute gap");
        Registration fu = new Registration(); fu.LastVisit = t.AddYears(50); fu.LastTicket = t.AddYears(50); fu.Update(0, t, 0, false);
        Ok(fu.LastVisit == t && fu.LastTicket == t, "times in the future are pulled back to now");
        Registration n = new Registration(); n.Skipped(10); Ok(n.State == State.Valid, "skip only means something when due");
    }

    static void SettingsTests() {
        string d = Path.Combine(root, "set1"); Settings s = Settings.Load(d);
        Ok(s.Severity == Severity.Standard && s.Reg.State == State.Valid && s.Miles == 0 && s.Reg.NextDue == 500, "defaults");
        s.Severity = Severity.Hostile; s.Mute = true; s.Miles = 612.25; s.Metres = 61.2; s.Reg.State = State.Booted; s.Reg.Tickets = 3; s.Reg.License = 4;
        s.Reg.NextDue = 600; s.Reg.LastVisit = clock; s.Save();
        Settings b = Settings.Load(d);
        Ok(b.Severity == Severity.Hostile && b.Mute && b.Miles == 612.25 && b.Reg.State == State.Booted && b.Reg.Tickets == 3 && b.Reg.License == 4 && b.Reg.LastVisit == clock, "round trip");
        Ok(File.ReadAllLines(Path.Combine(d, "settings.txt")).Length == 14, "fourteen lines, nothing else");
        string g = Path.Combine(root, "set2"); Directory.CreateDirectory(g);
        File.WriteAllText(Path.Combine(g, "settings.txt"), "miles=-5\nstate=Exploded\nnextdue=NaN\ntickets=999\nlicense=0\nlastvisit=-1\ngarbage\n=\nseverity=99\n");
        Settings x = Settings.Load(g);
        Ok(x.Miles == 0 && x.Reg.State == State.Valid && x.Reg.NextDue == 500 && x.Reg.Tickets == 0 && x.Reg.License == 1 && x.Reg.LastVisit == DateTime.MinValue && x.Severity == Severity.Standard, "garbage file loads defaults");
        string h = Path.Combine(root, "set3"); Directory.CreateDirectory(h);
        File.WriteAllText(Path.Combine(h, "settings.txt"), "miles=1234\nnextdue=99999\nstate=Booted\ntickets=0\n");
        Settings y = Settings.Load(h);
        Ok(y.Reg.NextDue == 1500 && y.Reg.Tickets == 1, "impossible next-due and ticketless boot repaired");
    }

    static void VisitTests() {
        DateTime t = clock; Visit v = new Visit(new Random(3), t, 0, 503.2, 2, false);
        Ok(v.Step == Step.Notice && !v.Cashier, "starts at the notice");
        Rectangle take = v.HitRect("take"); v.Click(Mid(take));
        Ok(v.Step == Step.Notice, "clicks in the first second are ignored");
        t = t.AddSeconds(1.1); v.Tick(t); v.Click(Mid(take));
        Ok(v.Step == Step.Waiting, "take a number");
        int serving = v.Serving; bool changed = false;
        for (int i = 0; i < 200 && v.Step == Step.Waiting; i++) { t = t.AddSeconds(0.25); v.Tick(t); if (v.Serving != serving) changed = true; }
        Ok(v.Step == Step.Eye && changed && v.Serving == v.YourNumber, "waiting room calls numbers, then yours");
        Ok(v.WaitSeconds >= 20 && v.WaitSeconds <= 40, "wait 20 to 40 s");
        int wrongRow = v.EyeLine == 0 ? 1 : 0; v.Click(Mid(v.HitRect("eye:" + wrongRow + ":0")));
        Ok(v.Step == Step.Eye && v.EyeTyped == 0 && v.Message.Contains("sighs"), "wrong letter: Doris sighs");
        for (int i = 0; i < v.Chart[v.EyeLine].Length; i++) v.Click(Mid(v.HitRect("eye:" + v.EyeLine + ":" + i)));
        Ok(v.Step == Step.Test && v.Qs.Count == 5, "eye exam passed, five questions");
        for (int i = 0; i < 5; i++) v.Click(Mid(v.HitRect("ans:" + ((v.Qs[v.Qi].Right + 1) % 3))));
        Ok(v.Step == Step.Result && v.Score == 0, "all wrong: results");
        Ok(!v.HitRect("retake").IsEmpty && v.HitRect("next").IsEmpty, "failing offers only a retake");
        v.Click(Mid(v.HitRect("retake"))); Ok(v.Step == Step.Test && v.Qi == 0 && v.Score == 0, "retake starts over");
        for (int i = 0; i < 5; i++) v.Click(Mid(v.HitRect("ans:" + (i == 0 ? (v.Qs[v.Qi].Right + 1) % 3 : v.Qs[v.Qi].Right))));
        Ok(v.Step == Step.Result && v.Score == 4, "4 of 5");
        v.Click(Mid(v.HitRect("next"))); Ok(v.Step == Step.Form, "on to Form 500-P");
        v.Click(Mid(v.HitRect("submit"))); Ok(v.Step == Step.Form && v.Message.Contains("initial"), "empty form: told what is missing");
        v.Click(Mid(v.HitRect("init"))); v.Click(Mid(v.HitRect("use:3"))); v.Click(Mid(v.HitRect("col:1")));
        v.Click(Mid(v.HitRect("submit"))); Ok(v.Message.Contains("Unsigned"), "unsigned form refused");
        Rectangle s = Visit.SigBox; v.Pointer(0, new Point(s.X + 5, s.Y + 5)); for (int i = 0; i < 12; i++) v.Pointer(1, new Point(s.X + 5 + i * 9, s.Y + 5 + i * 3));
        v.Pointer(1, new Point(-500, 9000)); v.Pointer(2, Point.Empty);
        bool inside = true; foreach (List<Point> st in v.Strokes) foreach (Point p in st) if (p.X < s.Left || p.X > s.Right || p.Y < s.Top || p.Y > s.Bottom) inside = false;
        Ok(v.Signed && inside, "signature drawn, kept inside the box");
        int planned = v.RejectsPlanned; Ok(planned >= 1 && planned <= 2, "Doris plans 1 or 2 rejections");
        for (int i = 0; i < planned; i++) {
            v.Click(Mid(v.HitRect("submit"))); Ok(v.Step == Step.Rejected && v.Reason != "", "rejected with a reason (" + (i + 1) + ")");
            v.Click(Mid(v.HitRect("fix"))); Ok(v.Step == Step.Form && !v.Initialed && !v.Signed && v.Use == 3, "back to the form, initials and signature cleared");
            v.Click(Mid(v.HitRect("init"))); v.Pointer(0, new Point(s.X + 5, s.Y + 5)); for (int j = 0; j < 12; j++) v.Pointer(1, new Point(s.X + 8 + j * 9, s.Y + 9)); v.Pointer(2, Point.Empty);
        }
        v.Click(Mid(v.HitRect("submit"))); Ok(v.Step == Step.Approved, "approved");
        Ok(v.HitRect("leave").IsEmpty, "no leaving once approved");
        for (int i = 0; i < 40 && v.Step != Step.License; i++) { t = t.AddSeconds(0.25); v.Tick(t); }
        Ok(v.Step == Step.License && v.Sounds.Contains("flash"), "photo with flash, then the license");
        v.Click(Mid(v.HitRect("done"))); Ok(v.Finished && v.Approved, "visit done");

        Visit c = new Visit(new Random(4), clock, 2, 600, 3, false);
        Ok(c.Step == Step.Cashier && c.Fine == 100 && c.Tickets == 2, "with tickets the visit starts at the cashier");
        c.Tick(clock.AddSeconds(1.5)); c.Click(Mid(c.HitRect("pay"))); Ok(c.Step == Step.Receipt, "paid: receipt");
        c.Tick(clock.AddSeconds(4.1)); Ok(c.Step == Step.Waiting && c.WaitSeconds <= 15, "then a shorter wait");

        // Leave works on every step that has a counter.
        foreach (Step want in new[] { Step.Notice, Step.Waiting, Step.Eye, Step.Test, Step.Result, Step.Form, Step.Rejected }) {
            Visit l = Reach(want); Ok(l.Step == want, "reached " + want);
            l.Click(Mid(Visit.Close)); Ok(l.Step == Step.Left && !l.Approved, "the X leaves the line at " + want);
        }
        Visit ph = Reach(Step.Rejected); ph.Click(Mid(ph.HitRect("fix")));
        for (int i = 0; i < 3 && ph.Step != Step.Approved; i++) { if (ph.Step == Step.Rejected) ph.Click(Mid(ph.HitRect("fix"))); ph.Click(Mid(ph.HitRect("init"))); ph.Pointer(0, Mid(Visit.SigBox)); for (int j = 0; j < 10; j++) ph.Pointer(1, new Point(Visit.SigBox.X + 10 + j * 7, Visit.SigBox.Y + 20)); ph.Pointer(2, Point.Empty); ph.Click(Mid(ph.HitRect("submit"))); }
        Ok(ph.Step == Step.Approved, "reached approval"); ph.Click(Mid(Visit.Close)); Ok(ph.Finished && ph.Approved, "the X after approval keeps the approval");
        Visit rc = new Visit(new Random(6), clock, 1, 600, 3, false); rc.Tick(clock.AddSeconds(1.5)); rc.Click(Mid(rc.HitRect("pay"))); rc.Click(Mid(Visit.Close));
        Ok(rc.Step == Step.Left, "the X works on the receipt too");
        Visit d = new Visit(new Random(5), clock, 0, 1, 1, true); Ok(d.WaitSeconds == 6 && d.RejectsPlanned == 1, "demo is short");
    }
    static Point Mid(Rectangle r) { return new Point(r.X + r.Width / 2, r.Y + r.Height / 2); }
    static Visit Reach(Step want) {
        DateTime t = clock.AddSeconds(2); Visit v = new Visit(new Random(9), clock, 0, 510, 2, false); v.Tick(t);
        for (int guard = 0; guard < 400 && v.Step != want; guard++) {
            switch (v.Step) {
                case Step.Notice: v.Click(Mid(v.HitRect("take"))); break;
                case Step.Waiting: t = t.AddSeconds(0.5); v.Tick(t); break;
                case Step.Eye: v.Click(Mid(v.HitRect("eye:" + v.EyeLine + ":" + v.EyeTyped))); break;
                case Step.Test: v.Click(Mid(v.HitRect("ans:" + v.Qs[v.Qi].Right))); break;
                case Step.Result: v.Click(Mid(v.HitRect("next"))); break;
                case Step.Form:
                    v.Click(Mid(v.HitRect("init"))); v.Click(Mid(v.HitRect("use:0"))); v.Click(Mid(v.HitRect("col:0")));
                    v.Pointer(0, Mid(Visit.SigBox)); for (int i = 0; i < 10; i++) v.Pointer(1, new Point(Visit.SigBox.X + 10 + i * 7, Visit.SigBox.Y + 20)); v.Pointer(2, Point.Empty);
                    v.Click(Mid(v.HitRect("submit"))); break;
                default: return v;
            }
        }
        return v;
    }

    static void PictureTests() {
        int bad = 0;
        foreach (float sc in new[] { 1f, 1.25f }) foreach (Step want in Enum.GetValues(typeof(Step))) {
            if (want == Step.Done || want == Step.Left) continue;
            Visit v = want == Step.Cashier || want == Step.Receipt ? new Visit(new Random(1), clock, 3, 700, 2, false) : Reach(want);
            if (want == Step.Receipt) { v.Tick(clock.AddSeconds(1.5)); v.Click(Mid(v.HitRect("pay"))); }
            if (want == Step.Approved || want == Step.Photo || want == Step.License) { v = Reach(Step.Rejected); for (int i = 0; i < 3 && v.Step != Step.Approved; i++) { if (v.Step == Step.Rejected) v.Click(Mid(v.HitRect("fix"))); v.Click(Mid(v.HitRect("init"))); v.Pointer(0, Mid(Visit.SigBox)); for (int j = 0; j < 10; j++) v.Pointer(1, new Point(Visit.SigBox.X + 10 + j * 7, Visit.SigBox.Y + 20)); v.Pointer(2, Point.Empty); v.Click(Mid(v.HitRect("submit"))); } }
            DateTime t = clock.AddSeconds(3);
            while ((want == Step.Photo || want == Step.License) && v.Step != want && v.Step == Step.Approved || (want == Step.License && v.Step == Step.Photo)) { t = t.AddSeconds(0.5); v.Tick(t); }
            if (want == Step.Photo) { for (int i = 0; i < 7 && v.Step == Step.Photo; i++) { t = t.AddSeconds(0.5); v.Tick(t); if (v.Step == Step.Photo) using (Bitmap p = Pictures.Visit(v, sc)) { } } }
            if (v.Step != want && want != Step.Photo) { bad++; Console.WriteLine("  could not reach " + want + " (at " + v.Step + ")"); continue; }
            try { using (Bitmap b = Pictures.Visit(v, sc)) Ok(b.Width == (int)Math.Round(640 * sc) && b.Height == (int)Math.Round(480 * sc), "renders " + want + " at " + sc); }
            catch (Exception e) { Ok(false, "renders " + want + " at " + sc + ": " + e.Message); }
        }
        Ok(bad == 0, "every step reachable for drawing");
        using (Bitmap b = Pictures.Boot(3, 160, 1.25f, -1)) Ok(b.Width == 140 && b.GetPixel(b.Width - 1, b.Height - 1).A == 0, "boot has a see-through background");
        using (Bitmap b = Pictures.Notice("Title", "A rather long body of text that wraps several times so that the notice grows in height accordingly, as notices do.", 1.25f)) Ok(b.Height > 80, "notice grows with text");
        using (Bitmap b = Pictures.License(12, 1120, null, 1f)) Ok(b.Width == 404, "license card");
        Icon i1 = Pictures.TrayIcon(false), i2 = Pictures.TrayIcon(true); Ok(i1.Width == System.Math.Max(16, System.Windows.Forms.SystemInformation.SmallIconSize.Width) && i2.Width == i1.Width && !SamePixels(i1, i2), "tray icons: tray size, booted looks different");
    }

    static void QuestionTests() {
        Ok(Questions.Pool.Length >= 40, "at least 40 questions");
        bool good = true; foreach (Question q in Questions.Pool) if (q.Answers.Length != 3 || q.Right < 0 || q.Right > 2) good = false;
        Ok(good, "every question has three answers and a right one");
        List<Question> d = Questions.Draw(new Random(1), 5); Ok(d.Count == 5 && d[0] != d[1] && d[1] != d[2], "five different questions");
        Ok(Questions.Rejections.Length >= 10, "Doris has reasons");
    }

    // House style: no em dashes or double hyphens anywhere a person might read.
    static void StyleTests() {
        if (srcDir == null || !Directory.Exists(srcDir)) { Ok(false, "source folder given to tests"); return; }
        int hits = 0;
        foreach (string f in Directory.GetFiles(srcDir, "*.cs")) foreach (string line in File.ReadAllLines(f)) {
            if (line.Contains("—") || line.Contains("–")) { hits++; Console.WriteLine("  dash in " + Path.GetFileName(f) + ": " + line.Trim()); }
            bool inStr = false; for (int i = 0; i < line.Length; i++) { if (line[i] == '"' && (i == 0 || line[i - 1] != '\\')) inStr = !inStr; else if (inStr && line[i] == '-' && i + 1 < line.Length && line[i + 1] == '-') { hits++; Console.WriteLine("  double hyphen in " + Path.GetFileName(f) + ": " + line.Trim()); break; } }
            foreach (char ch in line) if (ch > 126) { hits++; Console.WriteLine("  non-ASCII in " + Path.GetFileName(f)); break; }
        }
        Ok(hits == 0, "no em dashes, double hyphens or non-ASCII in the source");
        foreach (string s in Questions.Rejections) Ok(!s.Contains("--"), "rejection text style");
    }

    static void QuitTests() {
        Rig r = new Rig().Go();
        Ok(r.A.Holder && r.S.QuitHeld == 1 && r.S.Held == 1, "holds Ctrl+Alt+Q and the Office mutex");
        r.Key(95); Ok(r.S.Broadcasts == 1, "Ctrl+Alt+Q tells every Office program to leave"); r.Gone("Ctrl+Alt+Q");
        Rig x = new Rig(); x.S.QuitFree = false; x.A = new App(x.S, delegate { return clock; }, new Random(1));
        Ok(!x.A.Start() && x.A.Ended, "refuses to start without a way out");
        Rig l = new Rig(); l.S.QuitFree = false; l.S.OfficeHeld = true; l.Go();
        Ok(!l.A.Holder, "another Office program holds the key: listens");
        l.Run(4, 1); Ok(!l.A.Holder, "no retry before 5 s");
        l.S.QuitFree = true; l.Run(2, 1); Ok(l.A.Holder && l.S.QuitHeld == 1, "takes the key when it is free");
        Rig m = new Rig(); m.S.QuitFree = false; m.S.OfficeHeld = true; m.Go();
        SendMessage(m.A.HostHandle, m.S.LeaveMessage, IntPtr.Zero, IntPtr.Zero);
        Ok(m.S.Broadcasts == 0, "a listener does not broadcast"); m.Gone("leave broadcast");
        Rig q = new Rig().Go(); q.A.Quit(); q.A.Quit(); Ok(q.S.Broadcasts == 1, "quit twice broadcasts once"); q.Gone("tray quit");
    }

    // The Department of Quiet Hours (Office No. 7).
    static void QuietTests() {
        Rig r = new Rig().Go(); r.A.Set.Severity = Severity.Hostile; r.PastStartup();
        r.S.Quiet = true; int checks = r.S.QuietChecks;
        r.A.Odo.Miles = 499.99; r.Wiggle(300);
        Ok(r.A.Reg.State == State.Due && r.A.Dmv == null, "quiet: due, miles count, but no visit");
        Ok(r.S.QuietChecks - checks <= 310, "asks about once a second (" + (r.S.QuietChecks - checks) + ")");
        r.S.Quiet = false; r.Wiggle(App.QuietGrace - 5);
        Ok(r.A.Dmv == null, "no visit in the first 2 minutes after quiet");
        r.Wiggle(10); Ok(r.A.Dmv != null, "then the visit");
        r.Run(1.1, 0.1); r.Click("leave");

        // In grace during quiet: the grace miles do not run down, so it cannot lapse, and nothing is said.
        r.S.Quiet = true; r.Run(1.5, 0.5);   // quiet is noticed within a second
        double left = r.A.Reg.GraceEnds - r.A.Miles; string last = r.A.LastNotice;
        r.A.Odo.Miles = r.A.Miles + 60; r.Wiggle(1); r.Run(20 * 60, 1);
        Ok(r.A.Reg.State == State.Grace && r.A.LastNotice == last, "quiet: 60 miles in grace, still in grace, nothing said (" + r.A.Reg.State + ")");
        Ok(Math.Abs(r.A.Reg.GraceEnds - r.A.Miles - left) < 0.01, "quiet: grace miles left unchanged (" + (r.A.Reg.GraceEnds - r.A.Miles) + " vs " + left + ")");
        Ok(!r.A.Reg.Booted && r.A.Boot == null, "quiet: parked 20 minutes, no boot");
        r.S.Quiet = false; r.Run(App.QuietGrace + 5, 1);
        r.A.Odo.Miles = r.A.Reg.GraceEnds + 1; r.Wiggle(1);
        Ok(r.A.Reg.State == State.Lapsed && r.A.LastNotice.Contains("expired"), "after quiet the grace runs out as normal, with its notice");
        r.Run(119, 1); Ok(!r.A.Reg.Booted, "parked 119 s: no boot");
        r.Run(2, 1); Ok(r.A.Reg.Booted && r.A.Boot != null && r.A.Reg.Tickets == 1, "then booted, one ticket");

        // Booted, then quiet: the boot is put away, no citations, and back after.
        r.S.Quiet = true; r.Run(2, 1);
        Ok(r.A.Boot == null && r.A.Reg.Booted, "quiet: the boot is put away (still owed)");
        r.Run(30 * 60, 1); Ok(r.A.Reg.Tickets == 1, "quiet: no citations while parked");
        r.A.RunBootDemo(); r.Run(1, 0.5); Ok(r.A.Boot != null, "quiet: a boot demonstration you ask for still shows");
        r.Run(25, 1); Ok(r.A.Boot == null, "demonstration over, put away again");
        r.S.Quiet = false; r.Run(App.QuietGrace - 5, 1); Ok(r.A.Boot == null, "still away for 2 minutes");
        r.Run(10, 1); Ok(r.A.Boot != null && r.A.Reg.Tickets == 1, "boot back, no citation at once");
        r.Run(Scale.ParkSeconds + 5, 1); Ok(r.A.Reg.Tickets == 2, "citations resume after a full 2 minutes");
        r.A.Quit(); r.Gone("quiet");
    }

    static void FlowTests() {
        Rig r = new Rig().Go(); r.A.Set.Severity = Severity.Hostile;
        Ok(r.S.Menu != null && r.S.Menu.Items.Count >= 8, "tray menu");
        r.A.Odo.Miles = 499.99; r.Wiggle(2);
        Ok(r.A.Reg.State == State.Due && r.A.Dmv == null, "due, but not in the first five minutes");
        r.PastStartup(); Ok(r.A.Dmv == null, "nobody moving: no visit");
        r.S.Buttons = true; r.Wiggle(2); Ok(r.A.Dmv == null, "mouse button held: no visit (never mid-drag)");
        r.S.Buttons = false; r.S.Full = true; r.Wiggle(3); Ok(r.A.Dmv == null, "full-screen program: no visit");
        r.S.Full = false; r.Wiggle(2.5);
        Ok(r.A.Dmv != null && r.V.Step == Step.Notice && r.A.Reg.LastVisit != DateTime.MinValue, "the DMV interrupts");
        Rectangle w = r.A.Dmv.Bounds; Ok(w.Width == 800 && w.Height == 600 && w.X == (1920 - 800) / 2 - 30000, "opens centered on the pointer's 125% monitor");
        r.Run(1.1, 0.1); r.Click("leave");
        Ok(r.A.Dmv == null && r.A.Reg.State == State.Grace && r.A.LastNotice.Contains("expires"), "left the line: grace");
        double m0 = r.A.Miles; r.A.Odo.Miles = m0 + 26; r.Wiggle(2);
        Ok(r.A.Dmv == null, "grace reminder waits for the short gap");
        Ok(r.A.LastNotice.Contains("Reminder"), "grace reminder notice even when the visit must wait");
        r.Run(2 * 60, 60); r.Wiggle(2);
        Ok(r.A.Dmv != null && r.A.Reg.GraceOffered, "grace reminder visit");
        r.Run(1.1, 0.1); r.Click("leave"); Ok(r.A.Reg.State == State.Grace, "still in grace");
        r.A.Odo.Miles = m0 + 51; r.Wiggle(1);
        Ok(r.A.Reg.State == State.Lapsed && r.A.LastNotice.Contains("expired"), "lapsed");
        r.Run(119, 1); Ok(r.A.Boot == null, "parked 119 s: no boot");
        r.Run(2, 1); Ok(r.A.Reg.Booted && r.A.Boot != null && r.A.Reg.Tickets == 1, "parked 2 minutes: booted");
        Rectangle b = r.A.BootArea; Point tip = r.S.Cur;
        Rectangle real = r.A.Boot.Real; real.Offset(30000, 30000);
        Ok(r.A.Boot.Placed && real == b, "Windows really placed the boot where we think (" + real + " vs " + b + ")");
        Ok(!b.Contains(tip) && b.X > tip.X && b.Y > tip.Y, "boot sits below and right of the tip");
        r.S.Cur = new Point(1400, 900); r.Run(0.033, 0.033);
        Ok(!r.A.BootArea.Contains(r.S.Cur) && r.A.BootArea.X > r.S.Cur.X, "fast move down-right: boot pushed ahead, never over the tip");
        r.Run(3, 0.033); r.S.Cur = new Point(200, 150); r.Run(0.033, 0.033);
        Ok(r.A.BootArea.X > 200 + 100, "fast move up-left: the heavy boot lags behind");
        r.S.Cur = new Point(1400, 900);
        r.Run(3, 0.033);
        Ok(Math.Abs(r.A.BootArea.X - (1400 + 12.5)) < 3 && Math.Abs(r.A.BootArea.Y - (900 + 25)) < 3, "boot catches up and settles");
        r.S.Cur = new Point(-700, 300); r.Run(3, 0.033);
        Ok(r.A.BootArea.Width == Pictures.BootW, "on the 100% monitor the boot is drawn at 100%");
        r.S.Full = true; r.Run(1.5, 0.5); Ok(r.A.Boot == null, "boot hidden behind a full-screen program");
        r.S.Full = false; r.Run(1, 0.5); Ok(r.A.Boot != null, "boot back after it");
        Ok(r.A.Tip().Contains("BOOTED"), "tray tooltip says booted");
        r.Run(1.5, 0.5); Rectangle moved = r.A.Boot.Real; moved.Offset(30000, 30000); Ok(moved == r.A.BootArea, "after moves Windows still agrees");
        Ok(r.A.Notices.TrueForAll(delegate(NoticeWin n) { return n.Win.Placed; }), "notices really shown");
        r.A.VisitNow(); Ok(r.A.Dmv != null && r.V.Cashier && r.V.Fine == r.A.Reg.Fine, "pay my tickets: cashier");
        int lic = r.A.Reg.License; r.Complete();
        Ok(r.A.Reg.State == State.Valid && r.A.Boot == null && r.A.Reg.License == lic + 1 && Math.Abs(r.A.Reg.NextDue - r.A.Miles - 500) < 1, "paid and renewed: boot off, next due +500");
        Ok(r.A.LastNotice.Contains("boot has been removed"), "notice says the boot is off");
        Ok(r.A.LastNotice.Contains(r.A.Reg.NextDue.ToString("0")), "notice and license agree on the next inspection");
        r.A.VisitNow(); Ok(r.A.Dmv == null && r.A.LastNotice.Contains("current"), "current registration: please do not come in");
        r.A.ShowLicense(); Ok(r.A.Notices.Count > 0, "license shown");
        Settings saved = Settings.Load(r.S.Dir); Ok(saved.Reg.State == State.Valid && saved.Reg.License == lic + 1, "saved after renewal");
        r.S.CursorOk = false; double before = r.A.Miles; r.Run(2, 0.5); r.S.CursorOk = true; r.S.Cur = new Point(1700, 100); r.Run(0.5, 0.5);
        Ok(r.A.Miles == before, "lock screen: no phantom miles");
        r.Key(95); r.Gone("quit after the full story");
    }

    static void DemoTests() {
        Rig r = new Rig().Go(); r.A.Reg.State = State.Grace; r.A.Reg.GraceEnds = 60; r.A.Reg.GraceVisitAt = 35; r.A.Set.Save();
        string before = File.ReadAllText(Path.Combine(r.S.Dir, "settings.txt"));
        r.A.RunDemo(); Ok(r.V != null && r.V.Demo, "demo visit");
        r.Complete();
        Ok(r.A.Reg.State == State.Grace && r.A.Boot != null, "demo leaves the real registration alone, then boots");
        r.Run(21, 0.5); Ok(r.A.Boot == null, "demo boot comes off in 20 s");
        Ok(File.ReadAllText(Path.Combine(r.S.Dir, "settings.txt")) == before, "demo saved nothing");
        r.A.RunBootDemo(); r.Run(1, 0.5); Ok(r.A.Boot != null, "/boot"); r.Key(95); r.Gone("quit during the boot demo");
    }

    // Ctrl+Alt+Q at every step of a visit leaves nothing behind.
    static void PanicTests() {
        foreach (Step want in new[] { Step.Notice, Step.Waiting, Step.Eye, Step.Test, Step.Form, Step.Rejected, Step.Approved, Step.Photo, Step.License }) {
            Rig r = new Rig().Go(); r.A.Reg.State = State.Due; r.A.VisitNow(); r.Run(1.1, 0.1);
            for (int guard = 0; guard < 300 && r.V != null && r.V.Step != want; guard++) {
                Visit v = r.V;
                switch (v.Step) {
                    case Step.Notice: r.Click("take"); break;
                    case Step.Waiting: case Step.Approved: r.Run(0.5, 0.25); break;
                    case Step.Photo: r.Run(0.25, 0.25); break;
                    case Step.Eye: r.Click("eye:" + v.EyeLine + ":" + v.EyeTyped); break;
                    case Step.Test: r.Click("ans:" + v.Qs[v.Qi].Right); break;
                    case Step.Result: r.Click("next"); break;
                    case Step.Form: r.Click("init"); r.Click("use:0"); r.Click("col:0"); r.Sign(); r.Click("submit"); break;
                    case Step.Rejected: r.Click("fix"); break;
                }
            }
            Ok(r.V != null && r.V.Step == want, "panic rig reached " + want);
            r.Key(95); r.Gone("Ctrl+Alt+Q at " + want);
        }
    }

    [STAThread]
    static int Main(string[] args) {
        srcDir = args.Length > 0 ? Path.Combine(args[0], "src") : null;
        root = Path.Combine(Path.GetTempPath(), "cursorreg_tests_" + System.Diagnostics.Process.GetCurrentProcess().Id);
        try {
            FineTests(); OdometerTests(); RegistrationTests(); SettingsTests(); QuestionTests(); StyleTests();
            VisitTests(); PictureTests(); QuitTests(); FlowTests(); DemoTests(); PanicTests(); QuietTests();
        } catch (Exception e) { fails++; Console.WriteLine("CRASH " + e); }
        try { Directory.Delete(root, true); } catch (Exception) { }
        Console.WriteLine(passes + " passed, " + fails + " failed");
        return fails == 0 ? 0 : 1;
    }
}
