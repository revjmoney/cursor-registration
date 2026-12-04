using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

// All art is drawn here, in code, in a 1995 government style.
public static class Pictures {
    static readonly Color Gray = Color.FromArgb(192, 192, 192), Navy = Color.FromArgb(0, 0, 128), Wall = Color.FromArgb(200, 214, 192),
        Paper = Color.FromArgb(252, 250, 238), Red = Color.FromArgb(190, 20, 20), Green = Color.FromArgb(20, 120, 40), Yellow = Color.FromArgb(250, 204, 20);
    const string Sans = "Arial", Mono = "Courier New";

    static Graphics Prep(Bitmap b, float scale) {
        Graphics g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(scale, scale);
        return g;
    }
    static Font F(float size, FontStyle st) { return new Font(Sans, size, st, GraphicsUnit.Pixel); }
    static void Text(Graphics g, string s, float size, FontStyle st, Color c, RectangleF r, StringAlignment al) {
        using (Font f = F(size, st)) using (SolidBrush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat()) {
            sf.Alignment = al; g.DrawString(s, f, b, r, sf);
        }
    }
    static void Text(Graphics g, string s, float size, FontStyle st, Color c, RectangleF r) { Text(g, s, size, st, c, r, StringAlignment.Near); }
    static void Bevel(Graphics g, Rectangle r, bool raised) {
        using (Pen hi = new Pen(raised ? Color.White : Color.Gray), lo = new Pen(raised ? Color.Black : Color.White)) {
            g.DrawLine(hi, r.Left, r.Top, r.Right - 1, r.Top); g.DrawLine(hi, r.Left, r.Top, r.Left, r.Bottom - 1);
            g.DrawLine(lo, r.Left, r.Bottom - 1, r.Right - 1, r.Bottom - 1); g.DrawLine(lo, r.Right - 1, r.Top, r.Right - 1, r.Bottom - 1);
        }
    }
    static void Button(Graphics g, Hit h) {
        using (SolidBrush b = new SolidBrush(Gray)) g.FillRectangle(b, h.R);
        Bevel(g, h.R, true);
        Text(g, h.Label, 14, FontStyle.Regular, Color.Black, new RectangleF(h.R.X, h.R.Y + (h.R.Height - 17) / 2f, h.R.Width, 20), StringAlignment.Center);
    }
    static void Stamp(Graphics g, string word, Color c, float cx, float cy, float size, float angle) {
        GraphicsState st = g.Save(); g.TranslateTransform(cx, cy); g.RotateTransform(angle);
        using (Font f = new Font(Mono, size, FontStyle.Bold, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(Color.FromArgb(200, c))) using (Pen p = new Pen(Color.FromArgb(200, c), size / 9)) {
            SizeF sz = g.MeasureString(word, f);
            g.DrawRectangle(p, -sz.Width / 2 - 6, -sz.Height / 2 - 2, sz.Width + 12, sz.Height + 4);
            g.DrawString(word, f, b, -sz.Width / 2, -sz.Height / 2);
        }
        g.Restore(st);
    }

    // The standard arrow, tip at (0,0), 1 unit = 1 logical pixel times size.
    public static PointF[] Arrow(float x, float y, float size) {
        float[] p = { 0, 0, 0, 16, 4, 12, 7, 19, 9, 18, 6, 11, 11, 11 };
        PointF[] a = new PointF[7]; for (int i = 0; i < 7; i++) a[i] = new PointF(x + p[i * 2] * size, y + p[i * 2 + 1] * size);
        return a;
    }
    static void DrawArrow(Graphics g, float x, float y, float size, bool squint) {
        PointF[] a = Arrow(x, y, size);
        g.FillPolygon(Brushes.White, a); using (Pen p = new Pen(Color.Black, Math.Max(1, size * 0.8f))) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, a); }
        using (Pen e = new Pen(Color.Black, Math.Max(1, size * 0.6f))) {
            float ey = y + 8 * size;
            if (squint) { g.DrawLine(e, x + 1.4f * size, ey, x + 3.2f * size, ey + 0.6f * size); g.DrawLine(e, x + 3.8f * size, ey + 0.6f * size, x + 5.6f * size, ey); }
            else { g.FillEllipse(Brushes.Black, x + 1.6f * size, ey - 0.6f * size, 1.4f * size, 1.4f * size); g.FillEllipse(Brushes.Black, x + 4f * size, ey - 0.6f * size, 1.4f * size, 1.4f * size); }
        }
    }
    static void Doris(Graphics g, float x, float y, bool frown) {
        using (SolidBrush hair = new SolidBrush(Color.FromArgb(120, 90, 160)), skin = new SolidBrush(Color.FromArgb(238, 200, 170)), cardigan = new SolidBrush(Color.FromArgb(150, 30, 60))) {
            g.FillEllipse(hair, x + 18, y - 26, 64, 64);          // the beehive
            g.FillRectangle(cardigan, x + 6, y + 74, 88, 70);
            g.FillEllipse(cardigan, x + 4, y + 66, 92, 30);
            g.FillEllipse(skin, x + 24, y + 8, 52, 64);
            g.FillEllipse(hair, x + 20, y + 2, 60, 22);
        }
        using (Pen p = new Pen(Color.Black, 1.6f)) {
            g.DrawEllipse(p, x + 30, y + 32, 16, 12); g.DrawEllipse(p, x + 54, y + 32, 16, 12); g.DrawLine(p, x + 46, y + 37, x + 54, y + 37);
            g.DrawLine(p, x + 30, y + 37, x + 24, y + 34); g.DrawLine(p, x + 70, y + 37, x + 76, y + 34);
            if (frown) g.DrawArc(p, x + 40, y + 56, 20, 10, 200, 140); else g.DrawLine(p, x + 41, y + 58, x + 59, y + 58);
            g.DrawLine(Pens.Gray, x + 50, y + 44, x + 50, y + 62);   // glasses chain, roughly
        }
        using (SolidBrush desk = new SolidBrush(Color.FromArgb(150, 110, 70))) g.FillRectangle(desk, x - 20, y + 130, 140, 18);
        Text(g, "DORIS", 11, FontStyle.Bold, Color.White, new RectangleF(x + 10, y + 132, 80, 14), StringAlignment.Center);
    }

    public static Bitmap Visit(Visit v, float scale) {
        Bitmap b = new Bitmap(Math.Max(1, (int)Math.Round(global::Visit.W * scale)), Math.Max(1, (int)Math.Round(global::Visit.H * scale)), PixelFormat.Format32bppArgb);
        using (Graphics g = Prep(b, scale)) {
            g.Clear(Gray);
            Rectangle tb = global::Visit.Title;
            using (LinearGradientBrush lg = new LinearGradientBrush(tb, Navy, Color.FromArgb(16, 132, 208), 0f)) g.FillRectangle(lg, tb);
            DrawArrow(g, 8, 6, 0.85f, false);
            Text(g, "Department of Motor Pointers", 14, FontStyle.Bold, Color.White, new RectangleF(24, 6, 400, 20));
            Rectangle x = global::Visit.Close; using (SolidBrush gb = new SolidBrush(Gray)) g.FillRectangle(gb, x); Bevel(g, x, true);
            using (Pen p = new Pen(Color.Black, 2)) { g.DrawLine(p, x.X + 6, x.Y + 4, x.Right - 6, x.Bottom - 4); g.DrawLine(p, x.Right - 6, x.Y + 4, x.X + 6, x.Bottom - 4); }
            Rectangle body = new Rectangle(10, 36, 620, 388);
            using (SolidBrush w = new SolidBrush(v.Step == Step.Form || v.Step == Step.Rejected || v.Step == Step.Approved ? Paper : Wall)) g.FillRectangle(w, body);
            Bevel(g, body, false);
            Body(g, v);
            if (v.Message != "") Text(g, v.Message, 14, FontStyle.Italic, Red, new RectangleF(20, 400, 600, 20));
            foreach (Hit h in v.Hits()) if (h.Id == "take" || h.Id == "pay" || h.Id == "next" || h.Id == "retake" || h.Id == "submit" || h.Id == "fix" || h.Id == "done" || h.Id == "leave") if (h.Label != "x") Button(g, h);
            Text(g, "Form DMP-" + (int)v.Step + "  Window 3", 11, FontStyle.Regular, Color.DimGray, new RectangleF(14, 442, 300, 16));
        }
        return b;
    }

    static void Body(Graphics g, Visit v) {
        switch (v.Step) {
            case Step.Notice:
                Text(g, "INSPECTION DUE", 30, FontStyle.Bold, Navy, new RectangleF(30, 56, 420, 40));
                Text(g, "Your pointer is due for inspection.\n\nOdometer: " + v.Odometer.ToString("0.0") + " mi\n\nPlease take a number and have a seat. Doris will be with you.", 18, FontStyle.Regular, Color.Black, new RectangleF(30, 110, 400, 220));
                Doris(g, 480, 140, false);
                break;
            case Step.Cashier:
                Text(g, "CASHIER", 30, FontStyle.Bold, Navy, new RectangleF(30, 56, 420, 40));
                Text(g, "Outstanding citations: " + v.Tickets + "\nAmount due: " + v.Fine + " px\n\nPayable in pixels only. No checks. No cards. No feelings.\n\nAfter payment you will renew your registration. The boot comes off when Doris says so.", 18, FontStyle.Regular, Color.Black, new RectangleF(30, 110, 420, 260));
                Doris(g, 480, 140, true);
                break;
            case Step.Receipt:
                using (SolidBrush p = new SolidBrush(Paper)) g.FillRectangle(p, 200, 80, 240, 300);
                g.DrawRectangle(Pens.Gray, 200, 80, 240, 300);
                Text(g, "RECEIPT\n\nFine paid: " + v.Fine + " px\nMethod: pixels\nChange due: 0 px\n\nRetain for your records.\nYour records will not be retained.", 14, FontStyle.Regular, Color.Black, new RectangleF(214, 96, 214, 260));
                Stamp(g, "PAID", Red, 320, 300, 44, -14);
                break;
            case Step.Waiting: Waiting(g, v); break;
            case Step.Eye:
                using (SolidBrush w = new SolidBrush(Color.White)) g.FillRectangle(w, 80, 70, 240, 320);
                g.DrawRectangle(Pens.Black, 80, 70, 240, 320);
                for (int i = 0; i < 5; i++) foreach (KeyValuePair<int, Rectangle> c in v.EyeCells(i)) {
                    Text(g, v.Chart[i][c.Key].ToString(), c.Value.Height * 0.9f, FontStyle.Bold, i == v.EyeLine && c.Key < v.EyeTyped ? Color.Gray : Color.Black, new RectangleF(c.Value.X - 6, c.Value.Y - 2, c.Value.Width + 12, c.Value.Height + 4), StringAlignment.Center);
                    if (i == 0) continue;
                }
                for (int i = 0; i < 5; i++) Text(g, (i + 1).ToString(), 11, FontStyle.Regular, Color.Gray, new RectangleF(86, v.EyeCells(i)[0].Value.Y + 4, 20, 14));
                Text(g, "EYE EXAMINATION", 24, FontStyle.Bold, Navy, new RectangleF(340, 60, 280, 30));
                Text(g, "Please have your pointer read line " + (v.EyeLine + 1) + ".\n\nClick the letters of line " + (v.EyeLine + 1) + ", left to right.\n\nRead so far: " + (v.EyeTyped == 0 ? "nothing" : v.Chart[v.EyeLine].Substring(0, v.EyeTyped)), 16, FontStyle.Regular, Color.Black, new RectangleF(340, 100, 270, 260));
                break;
            case Step.Test: {
                Question q = v.Qs[Math.Min(v.Qi, v.Qs.Count - 1)];
                Text(g, "WRITTEN TEST  Question " + (v.Qi + 1) + " of " + v.Qs.Count, 20, FontStyle.Bold, Navy, new RectangleF(30, 56, 580, 30));
                Text(g, q.Text, 20, FontStyle.Regular, Color.Black, new RectangleF(60, 110, 520, 100));
                char letter = 'a';
                foreach (Hit h in v.Hits()) if (h.Id.StartsWith("ans:")) {
                    using (SolidBrush w = new SolidBrush(Color.White)) g.FillRectangle(w, h.R);
                    Bevel(g, h.R, true);
                    Text(g, "(" + letter++ + ")  " + h.Label, 16, FontStyle.Regular, Color.Black, new RectangleF(h.R.X + 12, h.R.Y + 14, h.R.Width - 20, 30));
                }
                break;
            }
            case Step.Result:
                Text(g, "WRITTEN TEST RESULTS", 24, FontStyle.Bold, Navy, new RectangleF(30, 56, 580, 30));
                Text(g, "You answered " + v.Score + " of " + v.Qs.Count + " correctly. Passing is 4.\n\n" + (v.Score >= 4 ? "Proceed to the renewal form." : "You may retake the test immediately. The questions will be different. The outcome may not."), 18, FontStyle.Regular, Color.Black, new RectangleF(30, 110, 400, 200));
                Stamp(g, v.Score >= 4 ? "PASSED" : "FAILED", v.Score >= 4 ? Green : Red, 500, 250, 40, -12);
                break;
            case Step.Form: Form(g, v); break;
            case Step.Rejected:
                Form(g, v);
                using (SolidBrush fade = new SolidBrush(Color.FromArgb(150, Paper))) g.FillRectangle(fade, 12, 38, 616, 384);
                Stamp(g, "REJECTED", Red, 320, 170, 56, -10);
                using (SolidBrush w = new SolidBrush(Color.White)) g.FillRectangle(w, 40, 260, 560, 90);
                g.DrawRectangle(Pens.Black, 40, 260, 560, 90);
                Text(g, "Doris: " + v.Reason, 17, FontStyle.Regular, Color.Black, new RectangleF(52, 272, 536, 70));
                break;
            case Step.Approved:
                Form(g, v);
                Stamp(g, "APPROVED", Green, 340, 200, 56, -8);
                break;
            case Step.Photo: Photo(g, v); break;
            case Step.License: Card(g, v.License, v.ExpiresAt, v.Strokes, 120, 70); break;
        }
    }

    static void Waiting(Graphics g, Visit v) {
        using (SolidBrush led = new SolidBrush(Color.FromArgb(20, 20, 20))) g.FillRectangle(led, 170, 56, 300, 104);
        Text(g, "NOW SERVING", 16, FontStyle.Bold, Color.FromArgb(255, 80, 60), new RectangleF(170, 62, 300, 20), StringAlignment.Center);
        using (Font f = new Font(Mono, 60, FontStyle.Bold, GraphicsUnit.Pixel)) using (SolidBrush r = new SolidBrush(Color.FromArgb(255, 50, 30))) {
            using (StringFormat sf = new StringFormat()) { sf.Alignment = StringAlignment.Center; g.DrawString(v.Serving.ToString("000"), f, r, new RectangleF(170, 80, 300, 76), sf); }
        }
        // your ticket
        GraphicsState st = g.Save(); g.TranslateTransform(500, 190); g.RotateTransform(8);
        using (SolidBrush p = new SolidBrush(Color.FromArgb(255, 236, 200))) g.FillRectangle(p, 0, 0, 100, 70);
        g.DrawRectangle(Pens.Gray, 0, 0, 100, 70);
        Text(g, "YOUR NUMBER", 10, FontStyle.Bold, Color.Black, new RectangleF(0, 6, 100, 14), StringAlignment.Center);
        Text(g, v.YourNumber.ToString("000"), 32, FontStyle.Bold, Color.Black, new RectangleF(0, 22, 100, 40), StringAlignment.Center);
        g.Restore(st);
        // clock and plant
        g.FillEllipse(Brushes.White, 60, 64, 70, 70); g.DrawEllipse(Pens.Black, 60, 64, 70, 70);
        double a = v.StepSeconds * 0.4; using (Pen p = new Pen(Color.Black, 3)) { g.DrawLine(p, 95, 99, 95 + (float)(24 * Math.Sin(a)), 99 - (float)(24 * Math.Cos(a))); g.DrawLine(p, 95, 99, 110, 99); }
        using (SolidBrush pot = new SolidBrush(Color.FromArgb(160, 80, 40)), leaf = new SolidBrush(Color.FromArgb(60, 130, 60))) {
            g.FillEllipse(leaf, 560, 270, 40, 60); g.FillEllipse(leaf, 540, 290, 40, 50); g.FillRectangle(pot, 552, 330, 40, 40);
        }
        // the chairs
        using (SolidBrush ch = new SolidBrush(Color.FromArgb(230, 140, 40)), leg = new SolidBrush(Color.FromArgb(90, 90, 90))) for (int i = 0; i < 6; i++) {
            float x = 50 + i * 78;
            g.FillRectangle(ch, x, 290, 60, 40); g.FillRectangle(ch, x, 330, 64, 12); g.FillRectangle(leg, x + 4, 342, 4, 30); g.FillRectangle(leg, x + 56, 342, 4, 30);
        }
        DrawArrow(g, 50 + 2 * 78 + 22, 296, 1.6f, false);   // the pointer, seated
        Text(g, "Please remain seated. Numbers are called in the order Doris prefers.", 14, FontStyle.Italic, Color.FromArgb(60, 60, 60), new RectangleF(30, 180, 440, 40));
    }

    static void Form(Graphics g, Visit v) {
        Text(g, "FORM 500-P   Pointer Registration Renewal", 18, FontStyle.Bold, Color.Black, new RectangleF(30, 46, 580, 24));
        using (Pen p = new Pen(Color.FromArgb(200, 210, 230))) for (int y = 80; y < 400; y += 26) g.DrawLine(p, 20, y, 620, y);
        Text(g, "1. Odometer reading:", 15, FontStyle.Regular, Color.Black, new RectangleF(30, 90, 200, 20));
        Box(g, new Rectangle(200, 110, 180, 30), v.Odometer.ToString("0.0") + " mi", false);
        Rectangle ini = v.HitRect("init"); if (ini.IsEmpty) ini = new Rectangle(420, 110, 90, 30);
        Box(g, ini, v.Initialed ? "PTR" : "initial", !v.Initialed);
        Text(g, "2. Primary use of pointer:", 15, FontStyle.Regular, Color.Black, new RectangleF(30, 160, 300, 20));
        string[] uses = { "Pointing", "Clicking", "Dragging", "Hovering idly" };
        for (int i = 0; i < 4; i++) Check(g, new Rectangle(60 + i * 135, 184, 130, 26), uses[i], v.Use == i);
        Text(g, "3. Collisions with a window edge since last inspection:", 15, FontStyle.Regular, Color.Black, new RectangleF(30, 234, 560, 20));
        string[] col = { "Yes", "No", "I'd rather not say" };
        for (int i = 0; i < 3; i++) Check(g, new Rectangle(60 + i * 135, 258, i == 2 ? 180 : 130, 26), col[i], v.Collisions == i);
        Text(g, "4. Signature of operator (with the pointer):", 15, FontStyle.Regular, Color.Black, new RectangleF(30, 310, 560, 20));
        Rectangle s = global::Visit.SigBox;
        using (SolidBrush w = new SolidBrush(Color.White)) g.FillRectangle(w, s);
        g.DrawRectangle(Pens.Black, s);
        Text(g, "X", 16, FontStyle.Bold, Color.Gray, new RectangleF(s.X + 6, s.Bottom - 22, 20, 20));
        Signature(g, v.Strokes, 0, 0, 1);
    }
    static void Signature(Graphics g, List<List<Point>> strokes, float dx, float dy, float k) {
        using (Pen p = new Pen(Color.FromArgb(20, 30, 120), 2f)) {
            p.LineJoin = LineJoin.Round; p.StartCap = p.EndCap = LineCap.Round;
            foreach (List<Point> s in strokes) {
                if (s.Count < 2) continue;
                PointF[] a = new PointF[s.Count]; for (int i = 0; i < s.Count; i++) a[i] = new PointF(dx + s[i].X * k, dy + s[i].Y * k);
                g.DrawLines(p, a);
            }
        }
    }
    static void Box(Graphics g, Rectangle r, string s, bool hint) {
        using (SolidBrush w = new SolidBrush(Color.White)) g.FillRectangle(w, r);
        g.DrawRectangle(Pens.Black, r);
        Text(g, s, hint ? 13 : 16, hint ? FontStyle.Italic : FontStyle.Bold, hint ? Color.Gray : Color.FromArgb(20, 30, 120), new RectangleF(r.X, r.Y + 6, r.Width, 20), StringAlignment.Center);
    }
    static void Check(Graphics g, Rectangle r, string s, bool on) {
        Rectangle b = new Rectangle(r.X, r.Y + 5, 16, 16);
        using (SolidBrush w = new SolidBrush(Color.White)) g.FillRectangle(w, b);
        g.DrawRectangle(Pens.Black, b);
        if (on) using (Pen p = new Pen(Color.FromArgb(20, 30, 120), 2.5f)) { g.DrawLine(p, b.X + 3, b.Y + 8, b.X + 7, b.Y + 13); g.DrawLine(p, b.X + 7, b.Y + 13, b.X + 15, b.Y + 1); }
        Text(g, s, 15, FontStyle.Regular, Color.Black, new RectangleF(r.X + 22, r.Y + 4, r.Width - 22, 20));
    }

    static void Photo(Graphics g, Visit v) {
        double t = v.StepSeconds;
        Text(g, "Look at the camera.", 24, FontStyle.Bold, Navy, new RectangleF(30, 56, 580, 30), StringAlignment.Center);
        using (SolidBrush dark = new SolidBrush(Color.FromArgb(50, 50, 50))) { g.FillRectangle(dark, 250, 110, 140, 90); g.FillRectangle(dark, 300, 200, 40, 130); }
        g.FillEllipse(Brushes.Black, 288, 126, 64, 64); g.FillEllipse(Brushes.SteelBlue, 302, 140, 36, 36);
        g.FillRectangle(Brushes.LightGray, 260, 100, 40, 14);
        if (t < 3) Text(g, (3 - (int)t).ToString(), 48, FontStyle.Bold, Red, new RectangleF(420, 120, 80, 60));
        DrawArrow(g, 130, 230, 4.2f, t >= 3);
        if (v.Flash > 0) using (SolidBrush w = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, v.Flash)), Color.White))) g.FillRectangle(w, 12, 38, 616, 384);
    }

    // The laminated license card.
    public static void Card(Graphics g, int no, double expires, List<List<Point>> sig, float x, float y) {
        RectangleF c = new RectangleF(x, y, 400, 250);
        using (GraphicsPath p = Round(c, 14)) {
            using (LinearGradientBrush lg = new LinearGradientBrush(c, Color.FromArgb(230, 240, 250), Color.FromArgb(200, 220, 240), 60f)) g.FillPath(lg, p);
            using (Pen e = new Pen(Color.FromArgb(90, 110, 150), 2)) g.DrawPath(e, p);
        }
        using (SolidBrush band = new SolidBrush(Navy)) g.FillRectangle(band, x + 2, y + 14, 396, 34);
        Text(g, "DEPARTMENT OF MOTOR POINTERS", 16, FontStyle.Bold, Color.White, new RectangleF(x, y + 16, 400, 20), StringAlignment.Center);
        Text(g, "POINTER LICENSE", 11, FontStyle.Bold, Color.FromArgb(255, 220, 120), new RectangleF(x, y + 33, 400, 14), StringAlignment.Center);
        RectangleF ph = new RectangleF(x + 18, y + 62, 110, 140);
        using (SolidBrush bg = new SolidBrush(Color.FromArgb(170, 190, 210))) g.FillRectangle(bg, ph);
        using (Pen hl = new Pen(Color.FromArgb(120, 255, 255, 255))) for (float yy = ph.Y + 10; yy < ph.Bottom; yy += 14) g.DrawLine(hl, ph.X, yy, ph.Right, yy);
        g.DrawRectangle(Pens.Black, ph.X, ph.Y, ph.Width, ph.Height);
        DrawArrow(g, ph.X + 30, ph.Y + 18, 4.6f, true);
        string info = "No.   P-" + no.ToString("000000") + "\nClass   P (pointer)\nExpires at   " + expires.ToString("0.0") + " mi\nRestrictions   Must wear glasses\nOrgan donor   Left button";
        Text(g, info, 13, FontStyle.Regular, Color.Black, new RectangleF(x + 140, y + 62, 250, 120));
        using (Pen l = new Pen(Color.Gray)) g.DrawLine(l, x + 140, y + 226, x + 380, y + 226);
        if (sig != null && sig.Count > 0) {
            Rectangle s = global::Visit.SigBox; float k = 0.6f;
            Signature(g, sig, x + 150 - s.X * k, y + 192 - s.Y * k, k);
        }
        Text(g, "signature", 9, FontStyle.Italic, Color.Gray, new RectangleF(x + 140, y + 228, 100, 12));
    }
    static GraphicsPath Round(RectangleF r, float rad) {
        GraphicsPath p = new GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
        return p;
    }
    public static Bitmap License(int no, double expires, List<List<Point>> sig, float scale) {
        Bitmap b = new Bitmap((int)(404 * scale), (int)(254 * scale), PixelFormat.Format32bppArgb);
        using (Graphics g = Prep(b, scale)) Card(g, no, expires, sig, 2, 2);
        return b;
    }

    // The boot and its ticket. Transparent background; the pointer tip sits up and left of it.
    public const int BootW = 112, BootH = 100;
    public static Bitmap Boot(int tickets, int fine, float scale, double swing) {
        Bitmap b = new Bitmap((int)(BootW * scale), (int)(BootH * scale), PixelFormat.Format32bppArgb);
        using (Graphics g = Prep(b, scale)) {
            // the wheel clamp: a black tire, a yellow plate over the hub, a yellow claw over the top, a padlock
            using (SolidBrush y = new SolidBrush(Yellow), dark = new SolidBrush(Color.FromArgb(30, 30, 30)), rim = new SolidBrush(Color.FromArgb(150, 150, 150)))
            using (Pen o = new Pen(Color.Black, 1.5f)) {
                g.FillEllipse(dark, 2, 12, 50, 50);
                g.FillEllipse(rim, 13, 23, 28, 28);
                PointF[] claw = { new PointF(22, 30), new PointF(22, 4), new PointF(60, 4), new PointF(60, 40), new PointF(50, 40), new PointF(50, 14), new PointF(32, 14), new PointF(32, 30) };
                g.FillPolygon(y, claw); g.DrawPolygon(o, claw);
                g.FillEllipse(y, 10, 20, 34, 34); g.DrawEllipse(o, 10, 20, 34, 34);
                g.FillEllipse(dark, 22, 32, 10, 10);
                for (int i = 0; i < 4; i++) { double ang = i * Math.PI / 2 + 0.6; g.FillEllipse(dark, (float)(27 + 11 * Math.Cos(ang) - 2), (float)(37 + 11 * Math.Sin(ang) - 2), 4, 4); }
                using (Pen sh = new Pen(Color.FromArgb(90, 90, 90), 3)) g.DrawArc(sh, 49, 36, 12, 14, 180, 180);
                using (SolidBrush lk = new SolidBrush(Color.FromArgb(200, 160, 40))) g.FillRectangle(lk, 47, 43, 16, 13);
                g.DrawRectangle(Pens.Black, 47, 43, 16, 13);
            }
            // ticket, swinging a little
            GraphicsState st = g.Save(); g.TranslateTransform(54, 32); g.RotateTransform((float)(8 + swing * 10));
            using (SolidBrush p = new SolidBrush(Color.FromArgb(255, 252, 248, 210))) g.FillRectangle(p, 0, 0, 56, 64);
            g.DrawRectangle(Pens.Gray, 0, 0, 56, 64);
            using (SolidBrush r = new SolidBrush(Red)) g.FillRectangle(r, 0, 0, 56, 12);
            Text(g, "CITATION", 8, FontStyle.Bold, Color.White, new RectangleF(0, 1, 56, 10), StringAlignment.Center);
            Text(g, "Expired\nregistration\nNo parking", 7, FontStyle.Regular, Color.Black, new RectangleF(3, 14, 52, 30));
            Text(g, "Fine: " + fine + " px", 8, FontStyle.Bold, Color.Black, new RectangleF(2, 44, 54, 10));
            if (tickets > 1) Text(g, "x" + tickets, 8, FontStyle.Bold, Red, new RectangleF(2, 53, 54, 10));
            using (Pen wiper = new Pen(Color.FromArgb(40, 40, 40), 3)) g.DrawLine(wiper, -6, 14, 62, 8);   // under the wiper
            g.Restore(st);
        }
        return b;
    }

    // A small notice in the corner, like a memo slipped under the door.
    public static Bitmap Notice(string title, string body, float scale) {
        const int w = 340;
        int h;
        using (Bitmap probe = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(probe)) using (Font f = F(13, FontStyle.Regular))
            h = (int)Math.Ceiling(g.MeasureString(body, f, w - 24).Height) + 44;
        Bitmap b = new Bitmap((int)(w * scale), (int)(h * scale), PixelFormat.Format32bppArgb);
        using (Graphics g = Prep(b, scale)) {
            using (SolidBrush p = new SolidBrush(Color.FromArgb(255, 255, 251, 214))) g.FillRectangle(p, 0, 0, w, h);
            g.DrawRectangle(Pens.Black, 0, 0, w - 1, h - 1);
            using (SolidBrush t = new SolidBrush(Navy)) g.FillRectangle(t, 1, 1, w - 2, 22);
            Text(g, title, 13, FontStyle.Bold, Color.White, new RectangleF(8, 4, w - 16, 18));
            Text(g, body, 13, FontStyle.Regular, Color.Black, new RectangleF(12, 30, w - 24, h - 34));
        }
        return b;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    public static Icon TrayIcon(bool booted) {
        using (Bitmap b = new Bitmap(32, 32, PixelFormat.Format32bppArgb)) {
            using (Graphics g = Graphics.FromImage(b)) {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush plate = new SolidBrush(booted ? Yellow : Color.White)) g.FillRectangle(plate, 1, 6, 30, 20);
                using (Pen e = new Pen(Navy, 2)) g.DrawRectangle(e, 1, 6, 29, 19);
                DrawArrow(g, 10, 7, 1.0f, false);
                if (booted) using (SolidBrush r = new SolidBrush(Red)) g.FillEllipse(r, 20, 16, 10, 10);
            }
            IntPtr h = b.GetHicon();
            try { using (Icon tmp = Icon.FromHandle(h)) return (Icon)tmp.Clone(); }
            finally { DestroyIcon(h); }
        }
    }
}
