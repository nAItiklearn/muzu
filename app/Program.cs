using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace Muzu;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        using var single = new Mutex(true, @"Local\Muzu.Desktop", out bool first);
        if (!first) { MessageBox.Show("Muzu is running. Press Ctrl + Alt + Space or click its tray icon."); return; }
        using var main = new Launcher(args.Where(File.Exists).ToArray());
        Application.Run(main);
    }
}

sealed partial class Launcher : Form
{
    readonly NotifyIcon tray = new();
    readonly TextBox search = new();
    readonly ListBox results = new();
    readonly List<Tool> tools = [];
    readonly ContextMenuStrip menu = new();
    readonly Font small = new("Segoe UI", 9.7f);
    readonly Font bold = new("Segoe UI", 10, FontStyle.Bold);
    readonly Font title = new("Segoe UI", 20, FontStyle.Bold);
    readonly Font symbols = new("Segoe Fluent Icons", 17);
    readonly Color ink = Color.FromArgb(25, 34, 48), blue = Color.FromArgb(52, 97, 214);
    readonly Icon mark;
    internal readonly string[] groups = ["Files", "Windows", "Explorer", "Capture", "Clipboard", "Quick", "Care", "Settings"];
    readonly string[] glyphs = ["\uE8B7", "\uE737", "\uE838", "\uE722", "\uE77F", "\uE945", "\uE9D9", "\uE713"];
    string group = "";
    string[] files;
    int hover = -1;
    internal bool busy;
    bool registered, dragging;
    IntPtr target;
    float ScaleFactor => ClientSize.Width / 440f;
    record Tool(string Group, string Label, Func<Task> Run) { public override string ToString() => Label; }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mod, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    public Launcher(string[] initial, bool enableShortcut = true)
    {
        files = initial;
        Text = "Muzu"; AccessibleName = "Muzu launcher";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false; TopMost = true; KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.Manual;
        Opacity = SystemInformation.HighContrast ? 1 : .95;
        BackColor = Color.FromArgb(242, 245, 251); DoubleBuffered = true;
        using var bitmap = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(blue);
            g.FillEllipse(brush, 0, 0, 64, 64);
            using var pen = new Pen(Color.White, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(pen, new Point[] { new(14, 41), new(22, 21), new(32, 38), new(42, 21), new(50, 41) });
        }
        var handle = bitmap.GetHicon();
        mark = (Icon)Icon.FromHandle(handle).Clone(); DestroyIcon(handle);
        Icon = tray.Icon = mark;
        tray.Text = "Muzu   •   Ctrl + Alt + Space";
        menu.Items.Add("Open Muzu", null, (_, _) => Open());
        menu.Items.Add("Drop target", null, (_, _) => ToggleDock());
        menu.Items.Add("Quit Muzu", null, (_, _) => RequestQuit());
        menu.Opening += (_, _) => menu.Items[2].Enabled = !busy;
        tray.ContextMenuStrip = menu; tray.Visible = true;
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Open(); };
        search.AccessibleName = "Search all tools"; search.PlaceholderText = "Search tools";
        search.BorderStyle = BorderStyle.None; search.Font = bold;
        search.BackColor = BackColor; search.TextChanged += (_, _) => RefreshList();
        results.AccessibleName = "Actions"; results.BorderStyle = BorderStyle.None;
        results.BackColor = BackColor; results.ForeColor = ink; results.Font = bold;
        results.IntegralHeight = false; results.DrawMode = DrawMode.OwnerDrawFixed;
        results.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            var t = (Tool)results.Items[e.Index];
            bool active = e.State.HasFlag(DrawItemState.Selected);
            using var brush = new SolidBrush(active ? blue : BackColor);
            e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, "   " + t.Label, bold, e.Bounds, active ? Color.White : ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            if (search.TextLength > 0) TextRenderer.DrawText(e.Graphics, t.Group + "   ", small, e.Bounds, active ? Color.White : Color.SlateGray, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        };
        results.MouseClick += (_, e) => { if (results.IndexFromPoint(e.Location) >= 0) Execute(); };
        Controls.AddRange([search, results]);
        WireDrop(this); WireDrop(results); WireDrop(search);
        BuildTools(); LayoutPanel();
        registered = enableShortcut && RegisterHotKey(Handle, 1, 0x4003, 32);
        Shown += (_, _) => { Open(); if (enableShortcut && !registered) MessageBox.Show("Shortcut in use. Open Muzu from the tray."); };
        Deactivate += (_, _) => { if (!busy && !dragging) Hide(); };
        MouseMove += (_, e) => { var next = Hit(e.Location); if (next != hover) { hover = next; Invalidate(); } };
        MouseClick += (_, e) =>
        {
            int index = Hit(e.Location);
            if (index >= 0) SelectGroup(groups[index]);
            else if (e.Y < 60 * ScaleFactor && e.X > 385 * ScaleFactor) Hide();
            else if (e.Y < 60 * ScaleFactor && group != "") SelectGroup("");
            else if (e.Y > 405 * ScaleFactor && files.Length > 0) { files = []; SelectGroup(""); }
            else if (group == "" && search.TextLength == 0 && Math.Abs(e.X / ScaleFactor - 220) < 75 && Math.Abs(e.Y / ScaleFactor - 232) < 75) Pick();
        };
    }

    void LayoutPanel()
    {
        int U(int n) => (int)Math.Round(n * .82 * DeviceDpi / 96f);
        ClientSize = new Size(U(440), U(454));
        using GraphicsPath path = new();
        path.AddRoundedRectangle(new Rectangle(0, 0, Width, Height), new Size(U(35), U(35)));
        var old = Region; Region = new Region(path); old?.Dispose();
        search.SetBounds(U(138), U(18), U(234), U(31));
        results.SetBounds(U(20), U(65), U(400), U(336)); results.ItemHeight = U(42);
    }

    void WireDrop(Control c)
    {
        c.AllowDrop = true;
        c.DragEnter += (_, e) => { if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) { dragging = true; e.Effect = DragDropEffects.Copy; } };
        c.DragLeave += (_, _) => dragging = false;
        c.DragDrop += (_, e) =>
        {
            dragging = false;
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0 && !busy)
            { files = paths; Open(); SelectGroup("Files"); }
        };
    }

    void Open()
    {
        if (busy) return;
        if (GetForegroundWindow() != Handle) target = GetForegroundWindow();
        var pt = Cursor.Position; var a = Screen.FromPoint(pt).WorkingArea;
        Location = pt; LayoutPanel();
        Location = new(Math.Clamp(pt.X - Width / 2, a.Left, Math.Max(a.Left, a.Right - Width)),
            Math.Clamp(pt.Y - Height / 2, a.Top, Math.Max(a.Top, a.Bottom - Height)));
        SelectGroup(files.Length > 0 ? "Files" : ""); Show(); Activate(); search.Focus();
    }

    internal void SelectGroup(string value)
    {
        group = value; search.Clear(); hover = -1; RefreshList(); search.Focus();
    }

    void RefreshList()
    {
        bool list = group != "" || search.TextLength > 0;
        results.Items.Clear();
        if (list)
        {
            foreach (var t in tools.Where(t => search.TextLength > 0 ?
                (t.Group + " " + t.Label).Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase) : t.Group == group)
                .Where(t => files.Length == 0 || t.Group != "Files" || files.All(file => Supports(file, t.Label)))
                .OrderByDescending(t => Priority(t.Label))) results.Items.Add(t);
            if (results.Items.Count > 0) results.SelectedIndex = 0;
        }
        results.Visible = list && results.Items.Count > 0;
        Invalidate();
    }

    internal int Hit(Point pt)
    {
        if (group != "" || search.TextLength > 0) return -1;
        double x = pt.X / ScaleFactor - 220, y = pt.Y / ScaleFactor - 232, r = Math.Sqrt(x * x + y * y);
        return r < 78 || r > 177 ? -1 : ((int)Math.Floor(Math.Atan2(y, x) * 4 / Math.PI + 10.5)) % 8;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(ScaleFactor, ScaleFactor);
        using var paper = new SolidBrush(Color.White);
        void Label(string s, Font font, Color color, float x, float y)
        {
            using var b = new SolidBrush(color);
            using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var scaled = new Font(font.FontFamily, font.SizeInPoints * 96 / 72, font.Style, GraphicsUnit.Pixel);
            g.DrawString(s, scaled, b, x, y, fmt);
        }
        g.PageUnit = GraphicsUnit.Pixel;
        using var line = new Pen(Color.FromArgb(216, 223, 237), 1);
        g.DrawLine(line, 20, 54, 420, 54);
        if (search.TextLength == 0 && !search.Focused) Label("Search tools", small, Color.SlateGray, 217, 30);
        Label(group == "" ? "muzu" : "‹  " + group, bold, blue, 67, 30);
        Label("×", bold, ink, 404, 30);
        if (group == "" && search.TextLength == 0)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45 - 90;
                using var p = new GraphicsPath();
                p.AddArc(44, 56, 352, 352, angle - 21.8f, 43.6f);
                p.AddArc(141, 153, 158, 158, angle + 21, -42); p.CloseFigure();
                using var b = new SolidBrush(hover == i ? blue : Color.White);
                g.FillPath(b, p);
                double rad = angle * Math.PI / 180;
                float x = 220 + (float)Math.Cos(rad) * 126, y = 232 + (float)Math.Sin(rad) * 126;
                Label(glyphs[i], symbols, hover == i ? Color.White : blue, x, y - 9);
                Label(groups[i], small, hover == i ? Color.White : ink, x, y + 14);
            }
            Label("muzu", title, ink, 220, 218);
            Label("Drop or open", small, blue, 220, 251);
        }
        else if (results.Items.Count == 0) Label("No matching tools", bold, ink, 220, 220);
        Label(files.Length == 0 ? "Ctrl + Alt + Space   ·   Open / hide" : $"{files.Length} selected    ·    {Path.GetFileName(files[0]).Truncate(24)}    × Clear", small, ink, 220, 430);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (key == Keys.Delete && search.TextLength == 0 && files.Length > 0) { files = []; SelectGroup(""); return true; }
        if (key == Keys.Escape) { if (search.TextLength > 0 || group != "") SelectGroup(""); else Hide(); return true; }
        if (key == Keys.Enter) { if (results.Visible) Execute(); else if (search.TextLength == 0 && group == "") Pick(); return true; }
        if (key is Keys.Up or Keys.Down && results.Visible) { results.SelectedIndex = Math.Clamp(results.SelectedIndex + (key == Keys.Up ? -1 : 1), 0, results.Items.Count - 1); return true; }
        if (key == Keys.Back && search.TextLength == 0 && group != "") { SelectGroup(""); return true; }
        return base.ProcessCmdKey(ref msg, key);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam == 1) { if (Visible) Hide(); else Open(); return; }
        base.WndProc(ref m);
    }

    async void Execute()
    {
        if (busy || results.SelectedItem is not Tool t) return;
        busy = true;
        try { Hide(); await t.Run(); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Muzu", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        finally { busy = false; }
    }


    internal void RequestQuit()
    {
        if (!busy) Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (registered) UnregisterHotKey(Handle, 1);
        Awake(false); wakeTimer.Dispose(); shelf?.Dispose(); dock?.Dispose(); tray.Dispose(); menu.Dispose(); mark.Dispose();
        small.Dispose(); bold.Dispose(); title.Dispose(); symbols.Dispose(); base.OnFormClosed(e);
    }
}
static class Names
{
    public static string Truncate(this string text, int max) => text.Length > max ? text[..max] + "…" : text;
}
