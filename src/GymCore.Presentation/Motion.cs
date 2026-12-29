using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace GymCore.Presentation;

sealed class AnalysisProgress : Control
{
    readonly System.Windows.Forms.Timer timer = new() { Interval = 40 };
    readonly Stopwatch elapsed = new();
    public int Frame { get; private set; }
    public AnalysisProgress()
    {
        Dock = DockStyle.Fill; Visible = false;
        AccessibleName = "Gemini analizi hazırlanıyor";
        AccessibleRole = AccessibleRole.StatusBar;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        timer.Tick += (_, _) => { Frame++; Invalidate(); };
        VisibleChanged += (_, _) =>
        {
            if (Visible) { elapsed.Restart(); Frame = 0; timer.Start(); AccessibilityNotifyClients(AccessibleEvents.NameChange, -1); }
            else { timer.Stop(); elapsed.Stop(); }
        };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics; g.Clear(AppTheme.Surface); g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;
        int size = (int)(52 * scale), cx = Width / 2, cy = Math.Max(size + 8, Height / 2 - (int)(46 * scale));
        var ring = new Rectangle(cx - size / 2, cy - size / 2, size, size);
        using var track = new Pen(AppTheme.Lilac, 5 * scale);
        using var arc = new Pen(AppTheme.Accent, 5 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawEllipse(track, ring);
        g.DrawArc(arc, ring, AppTheme.MotionAllowed ? Frame * 12 % 360 : -90, 100);
        using var heading = new Font("Segoe UI", 14, FontStyle.Bold);
        using var detail = new Font("Segoe UI", 10);
        void TextLine(string text, int y, Font font, Color color) => TextRenderer.DrawText(g, text, font,
            new Rectangle(12, y, Math.Max(1, Width - 24), (int)(30 * scale)), color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TextLine("Gemini analiz ediyor", cy + size / 2 + (int)(20 * scale), heading, AppTheme.Ink);
        TextLine($"Salon ölçümleri değerlendiriliyor • {elapsed.Elapsed.TotalSeconds:0} sn", cy + size / 2 + (int)(56 * scale), detail, AppTheme.Muted);
        TextLine(elapsed.Elapsed.TotalSeconds >= 20 ? "Yanıt bekleniyor. Hizmet yoğunluğu süreyi uzatabilir." : "Yalnız toplu ölçümler paylaşılır. Kişisel bilgiler gönderilmez.",
            cy + size / 2 + (int)(90 * scale), detail, AppTheme.Muted);
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}

// A short snapshot fade, never changes layout or adds latency to API work.
sealed class PageReveal : Control
{
    readonly Bitmap snapshot;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    readonly Stopwatch elapsed = Stopwatch.StartNew();
    PageReveal(Bitmap snapshot)
    {
        this.snapshot = snapshot; Dock = DockStyle.Fill; TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        timer.Tick += (_, _) => { if (elapsed.ElapsedMilliseconds >= 180) Dispose(); else Invalidate(); };
        timer.Start();
    }
    public static void ShowOn(Control host)
    {
        if (!AppTheme.MotionAllowed || !host.IsHandleCreated || host.Width <= 0 || host.Height <= 0) return;
        var bitmap = new Bitmap(host.Width, host.Height);
        try { host.DrawToBitmap(bitmap, host.ClientRectangle); }
        catch { bitmap.Dispose(); throw; }
        var reveal = new PageReveal(bitmap); host.Controls.Add(reveal); reveal.BringToFront();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(AppTheme.Canvas);
        float t = Math.Clamp(elapsed.ElapsedMilliseconds / 180f, 0, 1);
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = 1 - (1 - t) * (1 - t) });
        e.Graphics.DrawImage(snapshot, ClientRectangle, 0, 0, snapshot.Width, snapshot.Height, GraphicsUnit.Pixel, attributes);
    }
    protected override void Dispose(bool disposing) { if (disposing) { timer.Dispose(); snapshot.Dispose(); } base.Dispose(disposing); }
}
