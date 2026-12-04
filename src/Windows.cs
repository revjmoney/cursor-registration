using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A see-through picture on top of everything: the boot, and the notices.
// Clicks and keys pass straight through it to whatever is underneath, and it never takes focus.
public class Sprite : Form {
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int W, H; public SIZE(int w, int h) { W = w; H = h; } }
    [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SIZE size, IntPtr src, ref PT srcPos, int key, ref BLEND b, int flags);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, IntPtr size, IntPtr src, IntPtr srcPos, int key, IntPtr b, int flags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);

    Size picSize; Point at0;
    public Size PicSize { get { return picSize; } }
    public Point At { get { return at0; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x8 | 0x80 | 0x80000 | 0x20 | 0x08000000; return c; }   // topmost, tool, layered, transparent, no-activate
    }
    public Sprite() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(-32000, -32000, 1, 1); }

    // Shows the picture at a screen position. Does not keep the bitmap.
    public void Picture(Bitmap b, Point at) {
        if (IsDisposed) return;
        if (!IsHandleCreated) CreateHandle();
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = IntPtr.Zero, old = IntPtr.Zero;
        try {
            hb = b.GetHbitmap(Color.FromArgb(0)); old = SelectObject(mem, hb);
            SIZE sz = new SIZE(b.Width, b.Height); PT pos = new PT(at.X, at.Y), src = new PT(0, 0);
            BLEND bl = new BLEND(); bl.Op = 0; bl.Alpha = 255; bl.Format = 1;
            Placed = UpdateLayeredWindow(Handle, screen, ref pos, ref sz, mem, ref src, 0, ref bl, 2);
            picSize = b.Size; at0 = at;
        } finally {
            if (old != IntPtr.Zero) SelectObject(mem, old);
            if (hb != IntPtr.Zero) DeleteObject(hb);
            DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
        }
        if (!Visible) { Show(); Raise(); }
    }
    public void MoveTo(Point at) {
        if (IsDisposed || !IsHandleCreated || at == At) return;
        PT pos = new PT(at.X, at.Y);
        UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero, 0);
        at0 = at;
    }
    public bool Placed;
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    // Where Windows itself has the window (for tests).
    public Rectangle Real { get { RECT r; return IsHandleCreated && GetWindowRect(Handle, out r) ? Rectangle.FromLTRB(r.L, r.T, r.R, r.B) : Rectangle.Empty; } }
    public Rectangle Area { get { return new Rectangle(At, PicSize); } }
    public void Raise() { if (IsHandleCreated && !IsDisposed) SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
}

// The DMV counter. A normal window drawn entirely by us. It never takes the keyboard:
// everything at the DMV is done with the pointer, so whatever you were typing stays where it was.
public class DmvWindow : Form {
    public readonly Visit Visit; public readonly float Zoom;
    Bitmap pic; int drawn = -1; bool dragging; Point dragFrom, winFrom;
    public Action Changed;   // after any click, so the app can react at once
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x8 | 0x80 | 0x08000000; return c; }   // topmost, tool, no-activate
    }
    public DmvWindow(Visit v, Rectangle at, float scale) {
        Visit = v; Zoom = scale;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true; BackColor = Color.Silver; Text = "Department of Motor Pointers";
        Bounds = at;
    }
    Point Logical(Point p) { return new Point((int)(p.X / Zoom), (int)(p.Y / Zoom)); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    // Back on top without taking the keyboard (BringToFront would activate it).
    public void Raise() { if (IsHandleCreated && !IsDisposed) SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
    public void Refresh2() { if (Visit.Version != drawn && !IsDisposed) { Invalidate(); } }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) {
        if (Visit.Version != drawn || pic == null) { if (pic != null) pic.Dispose(); pic = Pictures.Visit(Visit, Zoom); drawn = Visit.Version; }
        e.Graphics.DrawImageUnscaled(pic, 0, 0);
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        Point l = Logical(e.Location);
        if (e.Button != MouseButtons.Left) return;
        if (global::Visit.Title.Contains(l) && !global::Visit.Close.Contains(l)) { dragging = true; dragFrom = Cursor.Position; winFrom = Location; Capture = true; return; }
        Visit.Click(l); Visit.Pointer(0, l); Fire();
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        if (dragging && (Control.MouseButtons & MouseButtons.Left) == 0) dragging = false;
        if (dragging) { Point c = Cursor.Position; Location = new Point(winFrom.X + c.X - dragFrom.X, winFrom.Y + c.Y - dragFrom.Y); return; }
        if (e.Button == MouseButtons.Left) { Visit.Pointer(1, Logical(e.Location)); Fire(); }
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        if (dragging) { dragging = false; Capture = false; return; }
        Visit.Pointer(2, Logical(e.Location)); Fire();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { dragging = false; base.OnMouseCaptureChanged(e); }
    void Fire() { if (Changed != null) Changed(); Refresh2(); }
    // Moving between monitors must not make Windows resize us: the layout is fixed at the scale it opened with.
    protected override void WndProc(ref Message m) { if (m.Msg == 0x02E0) return; base.WndProc(ref m); }
    protected override void Dispose(bool d) { if (d && pic != null) { pic.Dispose(); pic = null; } base.Dispose(d); }
}
