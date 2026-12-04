using System;
using System.Collections.Generic;
using System.Drawing;

public enum Step { Notice, Cashier, Receipt, Waiting, Eye, Test, Result, Form, Rejected, Approved, Photo, License, Done, Left }

public class Hit {
    public string Id, Label; public Rectangle R;
    public Hit(string id, Rectangle r, string label) { Id = id; R = r; Label = label; }
}

// One trip to the DMV, as data. Everything is in a 640x480 layout; the window scales it.
// Only the mouse is used: the DMV never needs the keyboard.
public class Visit {
    public const int W = 640, H = 480;
    public static readonly Rectangle Close = new Rectangle(612, 5, 22, 18), Title = new Rectangle(0, 0, 640, 28),
        SigBox = new Rectangle(150, 334, 330, 58);

    public Step Step; public readonly bool Cashier, Demo; public readonly int Fine, Tickets, License; public readonly double Odometer;
    public int Version; public string Message = "";
    public readonly List<string> Sounds = new List<string>();
    readonly Random rnd; DateTime opened, stepAt; DateTime now;
    readonly double waitSeconds;

    // Waiting room
    public int YourNumber, Serving; public List<int> Calls = new List<int>(); int callIx;
    // Eye exam
    public string[] Chart; public int EyeLine, EyeTyped;
    // Written test
    public List<Question> Qs; public int Qi, Score, Attempts;
    // Form 500-P
    public bool Initialed; public int Use = -1, Collisions = -1; public List<List<Point>> Strokes = new List<List<Point>>(); bool drawing;
    public int Rejects, RejectsPlanned; public string Reason = "";
    // Photo
    public double Flash; bool flashed; int lastHalf = -1;
    // The next inspection the license will print: the app keeps it current until the card is issued.
    public double ExpiresAt;

    public Visit(Random r, DateTime at, int tickets, double odometer, int license, bool demo) {
        bool cashier = tickets > 0;
        ExpiresAt = odometer + Scale.Interval;
        rnd = r; opened = stepAt = now = at; Cashier = cashier; Tickets = tickets; Fine = Registration.FineFor(tickets); Odometer = odometer; License = license; Demo = demo;
        waitSeconds = demo ? 6 : cashier ? 10 + r.Next(6) : 20 + r.Next(21);
        RejectsPlanned = demo ? 1 : 1 + r.Next(2);
        YourNumber = 20 + r.Next(80);
        Step = cashier ? Step.Cashier : Step.Notice;
        BuildCalls(); BuildChart(); Qs = Questions.Draw(r, 5);
    }
    void BuildCalls() {
        int n = Math.Max(2, (int)(waitSeconds / 2.5));
        int s = YourNumber - n - 3;
        for (int i = 0; i < n - 1; i++) {
            int roll = rnd.Next(6);
            Calls.Add(roll == 0 ? Math.Max(1, YourNumber - 20 - rnd.Next(30)) : roll == 1 ? YourNumber + 40 + rnd.Next(50) : ++s);
        }
        Calls.Add(YourNumber); Serving = Calls[0];
    }
    void BuildChart() {
        const string L = "CDEFHLNOPTZ";
        Chart = new string[5];
        for (int i = 0; i < 5; i++) { char[] c = new char[i + 1]; for (int j = 0; j <= i; j++) c[j] = L[rnd.Next(L.Length)]; Chart[i] = new string(c); }
        EyeLine = 2 + rnd.Next(3);
    }

    public bool Finished { get { return Step == Step.Done || Step == Step.Left; } }
    public bool Approved { get { return Step == Step.Done; } }
    public double StepSeconds { get { return (now - stepAt).TotalSeconds; } }
    public double WaitSeconds { get { return waitSeconds; } }
    void Go(Step s) { Step = s; stepAt = now; Message = ""; Version++; }
    void Sound(string s) { Sounds.Add(s); }

    public void Tick(DateTime at) {
        now = at; double t = StepSeconds;
        switch (Step) {
            case Step.Receipt: if (t >= 2.5) Go(Step.Waiting); break;
            case Step.Waiting: {
                int ix = Math.Min(Calls.Count - 1, (int)(t / (waitSeconds / Calls.Count)));
                if ((int)(t * 2) != lastHalf) { lastHalf = (int)(t * 2); Version++; }   // the wall clock
                if (ix != callIx) { callIx = ix; Serving = Calls[ix]; Version++; Sound(Serving == YourNumber ? "chime" : "ding"); }
                if (t >= waitSeconds) { Go(Step.Eye); Message = "Now serving " + YourNumber.ToString("000") + ". Window 3. Doris."; }
                break;
            }
            case Step.Approved: if (t >= 2.0) Go(Step.Photo); break;
            case Step.Photo: {
                if (t >= 3 && !flashed) { flashed = true; Sound("flash"); }
                Flash = t < 3 ? 0 : Math.Max(0, 1 - (t - 3) / 0.6); Version++;
                if (t >= 4.6) Go(Step.License);
                break;
            }
        }
    }

    // What can be clicked right now.
    public List<Hit> Hits() {
        List<Hit> h = new List<Hit>();
        Rectangle b1 = new Rectangle(330, 432, 150, 32), b2 = new Rectangle(490, 432, 136, 32);
        bool canLeave = Step != Step.Receipt && Step != Step.Approved && Step != Step.Photo && Step != Step.License && !Finished;
        if (canLeave) { h.Add(new Hit("leave", Close, "x")); h.Add(new Hit("leave", b2, "Leave the line")); }
        else if (!Finished) h.Add(new Hit(Step == Step.Receipt ? "leave" : "done", Close, "x"));   // the X always closes: after approval it keeps the approval
        switch (Step) {
            case Step.Notice: h.Add(new Hit("take", b1, "Take a number")); break;
            case Step.Cashier: h.Add(new Hit("pay", b1, "Pay " + Fine + " px")); break;
            case Step.Eye:
                for (int i = 0; i < 5; i++) foreach (KeyValuePair<int, Rectangle> c in EyeCells(i)) h.Add(new Hit("eye:" + i + ":" + c.Key, c.Value, Chart[i][c.Key].ToString()));
                break;
            case Step.Test:
                for (int i = 0; i < 3; i++) h.Add(new Hit("ans:" + i, new Rectangle(60, 220 + i * 62, 520, 50), Qs[Qi].Answers[i]));
                break;
            case Step.Result: h.Add(new Hit(Score >= 4 ? "next" : "retake", b1, Score >= 4 ? "Continue" : "Retake the test")); break;
            case Step.Form:
                h.Add(new Hit("init", new Rectangle(420, 110, 90, 30), "Initial"));
                string[] uses = { "Pointing", "Clicking", "Dragging", "Hovering idly" };
                for (int i = 0; i < 4; i++) h.Add(new Hit("use:" + i, new Rectangle(60 + i * 135, 184, 130, 26), uses[i]));
                string[] col = { "Yes", "No", "I'd rather not say" };
                for (int i = 0; i < 3; i++) h.Add(new Hit("col:" + i, new Rectangle(60 + i * 135, 258, i == 2 ? 180 : 130, 26), col[i]));
                h.Add(new Hit("sig", SigBox, ""));
                h.Add(new Hit("submit", b1, "Submit to Doris"));
                break;
            case Step.Rejected: h.Add(new Hit("fix", b1, "Correct it")); break;
            case Step.License: h.Add(new Hit("done", b2, "Thank you, Doris")); break;
        }
        return h;
    }
    public Rectangle HitRect(string id) { foreach (Hit x in Hits()) if (x.Id == id) return x.R; return Rectangle.Empty; }

    // Letters of the eye chart, each row smaller than the last.
    public List<KeyValuePair<int, Rectangle>> EyeCells(int row) {
        List<KeyValuePair<int, Rectangle>> l = new List<KeyValuePair<int, Rectangle>>();
        int size = 54 - row * 9, gap = size / 3, n = Chart[row].Length, w = n * size + (n - 1) * gap, x = 200 - w / 2, y = 84;
        for (int i = 0; i < row; i++) y += (54 - i * 9) + 10;
        for (int i = 0; i < n; i++) l.Add(new KeyValuePair<int, Rectangle>(i, new Rectangle(x + i * (size + gap), y, size, size)));
        return l;
    }

    // Clicks in the first second are ignored: the visit just appeared under a pointer that may have been on its way somewhere else.
    public bool Ready { get { return (now - opened).TotalSeconds >= 1.0; } }

    public void Click(Point p) {
        if (Finished || !Ready) return;
        Hit hit = null; foreach (Hit x in Hits()) if (x.R.Contains(p)) { hit = x; if (x.Id != "sig") break; }
        if (hit == null) return;
        string id = hit.Id;
        if (id == "leave") { Go(Step.Left); return; }
        if (id == "done" && (Step == Step.Approved || Step == Step.Photo || Step == Step.License)) { Go(Step.Done); return; }
        switch (Step) {
            case Step.Notice: if (id == "take") { Go(Step.Waiting); Sound("ding"); } break;
            case Step.Cashier: if (id == "pay") { Go(Step.Receipt); Sound("stamp"); } break;
            case Step.Eye: if (id.StartsWith("eye:")) EyeClick(id); break;
            case Step.Test: if (id.StartsWith("ans:")) Answer(id[4] - '0'); break;
            case Step.Result:
                if (id == "next") Go(Step.Form);
                else if (id == "retake") { Qs = Questions.Draw(rnd, 5); Qi = 0; Score = 0; Go(Step.Test); }
                break;
            case Step.Form: FormClick(id); break;
            case Step.Rejected: if (id == "fix") { Initialed = false; Strokes.Clear(); Go(Step.Form); } break;
        }
    }
    void EyeClick(string id) {
        string[] p = id.Split(':'); int row = int.Parse(p[1]), col = int.Parse(p[2]);
        if (row == EyeLine && col == EyeTyped) {
            EyeTyped++; Version++;
            if (EyeTyped >= Chart[EyeLine].Length) { Attempts = 0; Go(Step.Test); Message = "Your pointer can see. That makes one of us."; }
            else Message = "Go on.";
        } else { EyeTyped = 0; Version++; Message = "Doris sighs. Line " + (EyeLine + 1) + ", please. From the start."; }
    }
    void Answer(int a) {
        if (a == Qs[Qi].Right) Score++;
        Qi++; Version++;
        if (Qi >= Qs.Count) { Attempts++; Go(Step.Result); Sound(Score >= 4 ? "stamp" : "buzz"); }
    }
    void FormClick(string id) {
        if (id == "init") { Initialed = !Initialed; Version++; }
        else if (id.StartsWith("use:")) { Use = id[4] - '0'; Version++; }
        else if (id.StartsWith("col:")) { Collisions = id[4] - '0'; Version++; }
        else if (id == "submit") {
            string missing = !Initialed ? "Doris: You did not initial the odometer reading." : Use < 0 ? "Doris: Section 2 is blank." :
                Collisions < 0 ? "Doris: Section 3 is blank. Silence is not an answer." : !Signed ? "Doris: Unsigned. Sign in the box. With the pointer." : "";
            if (missing != "") { Message = missing; Version++; Sound("buzz"); return; }
            if (Rejects < RejectsPlanned) { Reason = Questions.Rejections[rnd.Next(Questions.Rejections.Length)]; Rejects++; Go(Step.Rejected); Sound("stamp"); }
            else { Go(Step.Approved); Sound("stamp"); }
        }
    }
    public bool Signed { get { int n = 0; foreach (List<Point> s in Strokes) n += s.Count; return n >= 8; } }

    // Signature: 0 down, 1 move, 2 up.
    public void Pointer(int kind, Point p) {
        if (Step != Step.Form || !Ready) { drawing = false; return; }
        if (kind == 0 && SigBox.Contains(p)) { drawing = true; Strokes.Add(new List<Point> { p }); Version++; }
        else if (kind == 1 && drawing) {
            List<Point> s = Strokes[Strokes.Count - 1];
            Point q = new Point(Math.Max(SigBox.Left, Math.Min(SigBox.Right, p.X)), Math.Max(SigBox.Top, Math.Min(SigBox.Bottom, p.Y)));
            if (s.Count < 2000 && (s[s.Count - 1] != q)) { s.Add(q); Version++; }
        } else if (kind == 2) drawing = false;
    }
}
