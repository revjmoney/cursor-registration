using System;
using System.Drawing;

public enum Severity { Mild, Standard, Hostile }

// How big a DMV mile is. Tuned from a guess of about 50 m of real pointer travel per active hour;
// settings.txt keeps the real metres and active time so this can be retuned from real data.
public static class Scale {
    public const double Interval = 500, Grace = 50, GraceVisit = 25, ParkSeconds = 120, StartupMinutes = 5;
    public const int MaxTickets = 10;
    // Real metres per DMV mile.
    public static double MetresPerMile(Severity s) { return s == Severity.Mild ? 2.0 : s == Severity.Hostile ? 0.1 : 0.35; }
    public static double MilesPerMetre(Severity s) { return 1 / MetresPerMile(s); }
    // Gap before the one reminder visit in grace: short enough that +25 miles can still be reached before +50.
    public static TimeSpan GraceGap(Severity s) { return s == Severity.Mild ? TimeSpan.FromMinutes(20) : s == Severity.Hostile ? TimeSpan.FromMinutes(2) : TimeSpan.FromMinutes(4); }
    public static TimeSpan MinGap(Severity s) { return s == Severity.Mild ? TimeSpan.FromHours(12) : s == Severity.Hostile ? TimeSpan.FromMinutes(40) : TimeSpan.FromHours(2); }
}

// Adds up how far the pointer went. Only reads positions it is given.
public class Odometer {
    public double Miles, Metres;
    Point last; bool has;
    public bool Towed;   // the last sample was a jump too long to have been driven
    // Returns the step in pixels that was counted (0 if none).
    public double Feed(Point p, Monitor m, double milesPerMetre) {
        Towed = false;
        if (!has) { last = p; has = true; return 0; }
        double dx = p.X - last.X, dy = p.Y - last.Y, d = Math.Sqrt(dx * dx + dy * dy); last = p;
        if (d == 0) return 0;
        double diag = m == null ? 3000 : Math.Sqrt((double)m.Bounds.Width * m.Bounds.Width + (double)m.Bounds.Height * m.Bounds.Height);
        if (m == null || d > diag) { Towed = true; return 0; }
        double metres = d * m.MetresPerPixel;
        Metres += metres; Miles += metres * milesPerMetre;
        return d;
    }
    // A sample could not be read (lock screen, secure desktop): start again from the next good one.
    public void Lost() { has = false; }
}

public enum State { Valid, Due, Grace, Lapsed, Booted }
[Flags] public enum Change { None = 0, Due = 1, Lapsed = 2, Booted = 4, Ticket = 8, GraceVisit = 16 }

// The pointer's paperwork. No clock of its own: everything is passed in.
public class Registration {
    public State State = State.Valid;
    public double NextDue = Scale.Interval, GraceEnds, GraceVisitAt;
    public bool GraceOffered;
    public int Tickets, License = 1;
    public DateTime LastVisit = DateTime.MinValue, LastTicket = DateTime.MinValue;

    public static int FineFor(int tickets) { int t = Math.Max(0, Math.Min(Scale.MaxTickets, tickets)); return t == 0 ? 0 : 40 * t + 20 * (t - 1); }
    public int Fine { get { return FineFor(Tickets); } }

    // parkedFor: seconds since the pointer last moved. quiet: a full-screen program is in front (no tickets then).
    public Change Update(double miles, DateTime now, double parkedFor, bool quiet) {
        Change c = Change.None;
        if (LastVisit > now) LastVisit = now;      // the clock went back, or the file was edited
        if (LastTicket > now) LastTicket = now;
        if (State == State.Valid && miles >= NextDue) { State = State.Due; c |= Change.Due; }
        if (State == State.Grace) {
            if (miles >= GraceEnds) { State = State.Lapsed; c |= Change.Lapsed; }
            else if (!GraceOffered && miles >= GraceVisitAt) c |= Change.GraceVisit;
        }
        if (quiet || parkedFor < Scale.ParkSeconds) return c;
        if (State == State.Lapsed) { State = State.Booted; Tickets = 1; LastTicket = now; c |= Change.Booted | Change.Ticket; }
        else if (State == State.Booted && Tickets < Scale.MaxTickets && (now - LastTicket).TotalSeconds >= Scale.ParkSeconds && parkedFor >= Scale.ParkSeconds) {
            Tickets++; LastTicket = now; c |= Change.Ticket;
        }
        return c;
    }
    // A visit was shown and the user left the line.
    public void Skipped(double miles) {
        if (State != State.Due) return;
        State = State.Grace; GraceEnds = miles + Scale.Grace; GraceVisitAt = miles + Scale.GraceVisit; GraceOffered = false;
    }
    public void Renewed(double miles) {
        State = State.Valid; NextDue = miles + Scale.Interval; Tickets = 0; GraceOffered = false; License++;
    }
    // May the DMV interrupt now? Gap since the last visit, by severity (shorter for the one grace reminder visit).
    public bool GapOk(DateTime now, Severity s) {
        TimeSpan gap = State == State.Grace ? Scale.GraceGap(s) : Scale.MinGap(s);
        return LastVisit == DateTime.MinValue || now - LastVisit >= gap;
    }
    public bool Booted { get { return State == State.Booted; } }
}
