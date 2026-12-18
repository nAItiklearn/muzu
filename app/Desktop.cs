using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.FileIO;

namespace Muzu;

sealed partial class Launcher
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out BoundsRect rect);
    [StructLayout(LayoutKind.Sequential)] struct BoundsRect { public int Left, Top, Right, Bottom; }
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
    Form? dock;
    bool awake;
    void ToggleDock()
    {
        if (dock != null) { dock.Dispose(); dock = null; return; }
        var a = Screen.FromPoint(Cursor.Position).WorkingArea;
        dock = new Form
        {
            Text = "Muzu drop target",
            TopMost = true,
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(a.Right - 70, a.Bottom - 76, 54, 54),
            BackColor = blue,
            ShowInTaskbar = false,
            ContextMenuStrip = menu
        };
        using var shape = new GraphicsPath(); shape.AddEllipse(0, 0, 54, 54);
        dock.Region = new Region(shape);
        dock.Paint += (_, e) => e.Graphics.DrawIcon(mark, 0, 0);
        WireDrop(dock);
        dock.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Open(); };
        dock.Show();
    }
    readonly System.Windows.Forms.Timer wakeTimer = new() { Interval = 15000 };
    long wakeEnd;
    internal static bool ShouldRest(long now, long deadline, bool battery, float level) =>
        (deadline > 0 && now >= deadline) || (battery && level >= 0 && level <= .2f);
    void CheckWake()
    {
        var power = SystemInformation.PowerStatus;
        if (ShouldRest(Environment.TickCount64, wakeEnd, power.PowerLineStatus == PowerLineStatus.Offline, power.BatteryLifePercent))
            Awake(false);
    }

    void Awake(bool enabled, int hours = 0)
    {
        if (SetThreadExecutionState(enabled ? 0x80000003u : 0x80000000u) == 0) return;
        awake = enabled;
        wakeEnd = enabled && hours > 0 ? Environment.TickCount64 + hours * 3600000L : 0;
        wakeTimer.Enabled = enabled;
        tray.Text = enabled ? "Muzu  •  Keeping display awake" : "Muzu   •   Ctrl + Alt + Space";
    }
    static void Launch(string path, params string[] args)
    {
        if (path == "explorer.exe") path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), path);
        else if (path is "calc.exe" or "control.exe") path = Path.Combine(Environment.SystemDirectory, path);
        else if (path == "mspaint.exe")
        {
            string classic = Path.Combine(Environment.SystemDirectory, path);
            path = File.Exists(classic) ? classic : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "WindowsApps", path);
        }
        var info = new ProcessStartInfo(path) { UseShellExecute = true };
        foreach (string arg in args) info.ArgumentList.Add(arg);
        Process.Start(info)?.Dispose();
    }
    void Snap(string mode)
    {
        if (target == Handle || target == dock?.Handle) throw new InvalidOperationException("Open Muzu from the window shortcut.");
        PositionWindow(target, mode);
    }

    internal static void PositionWindow(IntPtr target, string mode)
    {
        if (!IsWindow(target) || target == GetShellWindow())
            throw new InvalidOperationException("Press Ctrl + Alt + Space over the window you want to move.");
        var r = Screen.FromHandle(target).WorkingArea;
        SetForegroundWindow(target);
        if (mode == "Maximize") { ShowWindow(target, 3); return; }
        ShowWindow(target, 9);
        if (!GetWindowRect(target, out var old)) throw new InvalidOperationException("Can't read this window.");
        var bounds = LayoutFor(mode, r, new Size(old.Right - old.Left, old.Bottom - old.Top));
        if (!SetWindowPos(target, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, 4))
            throw new InvalidOperationException("Windows did not allow this move.");
    }
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    internal static Rectangle LayoutFor(string mode, Rectangle r, Size size)
    {
        int w = r.Width, h = r.Height;
        return mode switch
        {
            "Left half" => new(r.X, r.Y, w / 2, h),
            "Right half" => new(r.X + w / 2, r.Y, w - w / 2, h),
            "Top half" => new(r.X, r.Y, w, h / 2),
            "Bottom half" => new(r.X, r.Y + h / 2, w, h - h / 2),
            "Left third" => new(r.X, r.Y, w / 3, h),
            "Right third" => new(r.Right - w / 3, r.Y, w / 3, h),
            "Middle third" => new(r.X + w / 3, r.Y, w - 2 * (w / 3), h),
            _ => new(r.X + Math.Max(0, w - size.Width) / 2, r.Y + Math.Max(0, h - size.Height) / 2, Math.Min(w, size.Width), Math.Min(h, size.Height))
        };
    }

    void Add(string groupName, string label, Action run) => tools.Add(new(groupName, label, () => { run(); return Task.CompletedTask; }));
    static string Ask(string prompt, string initial = "")
    {
        var answer = Interaction.InputBox(prompt, "Muzu", initial).Trim();
        if (answer == "") throw new OperationCanceledException();
        return answer;
    }
    static bool Confirm(string message) => MessageBox.Show(message, "Muzu", MessageBoxButtons.YesNo,
        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    static string Folder()
    {
        using var d = new FolderBrowserDialog { Description = "Choose a folder", UseDescriptionForTitle = true };
        return d.ShowDialog() == DialogResult.OK ? d.SelectedPath : throw new OperationCanceledException();
    }

    void BuildTools()
    {
        FileTools();
        Add("Explorer", "Float files • shelf", Shelf);
        wakeTimer.Tick += (_, _) => CheckWake();
        foreach (int hours in new[] { 1, 3, 8 })
            Add("Quick", $"Keep awake for {hours} h", () =>
            {
                Awake(true, hours);
                CheckWake();
                MessageBox.Show(awake ? $"Awake for up to {hours} h. Lid settings still apply." : "Awake mode unavailable or battery low.", "Muzu");
            });
        Add("Explorer", "Organize folder • preview", () => Organize(false));
        Add("Explorer", "Undo organized files", () => Organize(true));
        foreach (string mode in new[] { "Left half", "Right half", "Maximize", "Center", "Top half", "Bottom half", "Left third", "Middle third", "Right third" })
            Add("Windows", mode, () => Snap(mode));
        Add("Windows", "Focus • minimize other windows", () =>
        {
            if (!IsWindow(target) || !Confirm("Minimize other visible windows? Restore them from the taskbar.")) return;
            foreach (var proc in Process.GetProcesses())
            {
                using (proc) { var h = proc.MainWindowHandle; if (h != IntPtr.Zero && h != target && h != GetShellWindow() && h != Handle) ShowWindow(h, 6); }
            }
            SetForegroundWindow(target);
        });
        Add("Explorer", "Copy paths", () => Clipboard.SetText(string.Join(Environment.NewLine, Selection())));
        Add("Explorer", "Open terminal in folder", () => Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")) { WorkingDirectory = Folder(), UseShellExecute = false, Arguments = "-NoProfile" })?.Dispose());
        Add("Explorer", "Create text file", () =>
        {
            using var d = new SaveFileDialog { FileName = "Note.txt", Filter = "Text|*.txt" };
            if (d.ShowDialog() == DialogResult.OK) File.Open(d.FileName, FileMode.CreateNew).Dispose();
        });
        Add("Explorer", "Show file in Explorer", () => Reveal(Selection()[0]));
        Add("Explorer", "Hidden files • Folder Options", () => Launch("control.exe", "folders"));
        Add("Explorer", "Desktop folder", () => Launch(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)));
        Add("Explorer", "Copy SHA-256 checksum", () => Clipboard.SetText(Hash(Selection()[0])));
        foreach (string mode in new[] { "Save region", "Copy screenshot", "Read text • OCR", "Redact rectangles", "Pick color • HEX", "Annotate in Paint" })
            tools.Add(new("Capture", mode, () => CaptureRegion(mode)));
        Add("Clipboard", "History • Windows + V", () =>
        {
            if (IsWindow(target)) SetForegroundWindow(target);
            Input.History();
        });
        Add("Clipboard", "Clear current clipboard", Clipboard.Clear);
        Add("Clipboard", "History settings and clear all", () => Launch("ms-settings:clipboard"));
        Add("Clipboard", "Paste-ready plain text", () => Clipboard.SetText(Clipboard.GetText() is { Length: > 0 } s ? s : throw new InvalidOperationException("Copy some text first.")));
        Add("Clipboard", "Save clipboard image", () =>
        {
            using var image = Clipboard.GetImage() ?? throw new InvalidOperationException("Copy an image first.");
            using var d = new SaveFileDialog { FileName = "Clipboard.png", Filter = "PNG image|*.png" };
            if (d.ShowDialog() == DialogResult.OK) { using var stream = File.Open(d.FileName, FileMode.CreateNew); image.Save(stream, System.Drawing.Imaging.ImageFormat.Png); }
        });
        Add("Quick", "Keep awake • toggle", () => { Awake(!awake); MessageBox.Show(awake ? "Keeping the display awake until disabled or Muzu exits." : "Normal sleep restored.", "Muzu"); });
        Add("Quick", "Dark / light • Windows colors", () => Launch("ms-settings:colors"));
        Add("Quick", "Screen wipe • Esc to exit", () =>
        {
            using var cover = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = SystemInformation.VirtualScreen, BackColor = Color.Black, TopMost = true };
            cover.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) cover.Close(); };
            cover.ShowDialog();
        });
        Add("Quick", "Calculator", () => Launch("calc.exe"));
        Add("Quick", "Timers", () => Launch("ms-clock:timer"));
        Add("Quick", "Sound mixer", () => Launch("ms-settings:apps-volume"));
        tools.Add(new("Care", "Largest files in a folder", () => Scan(false)));
        tools.Add(new("Care", "Review duplicate files", () => Scan(true)));
        Add("Care", "Storage and temporary files", () => Launch("ms-settings:storagesense"));
        Add("Care", "Uninstall apps", () => Launch("ms-settings:appsfeatures"));
        Add("Care", "Microsoft Store updates", () => Launch("ms-windows-store://downloadsandupdates"));
        Add("Care", "Recycle Bin • restore files", () => Launch("explorer.exe", "shell:RecycleBinFolder"));
        Add("Settings", "Toggle floating drop target", ToggleDock);
        Add("Settings", "Clear file selection", () => files = []);
        Add("Settings", "Media engine location", () => MessageBox.Show(Processing.Engine(), "Muzu"));
        Add("Settings", "Help • keyboard shortcuts", () => MessageBox.Show("Ctrl + Alt + Space opens Muzu at your pointer.\nType to filter. Use arrows and Enter to run a tool.\nEscape goes back. Drop files onto the wheel.\nOpen from the keyboard to position a window.", "Muzu"));
        Add("Settings", "Quit Muzu", Close);
    }

    internal static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    internal static List<(string path, long length, DateTime stamp, string hash)> FindFiles(string folder, bool duplicates, CancellationToken token)
    {
        var opt = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.System | FileAttributes.ReparsePoint | FileAttributes.Hidden };
        var all = new List<FileInfo>();
        foreach (var f in new DirectoryInfo(folder).EnumerateFiles("*", opt)) { token.ThrowIfCancellationRequested(); if (f.Length > 0) all.Add(f); }
        if (!duplicates) return all.OrderByDescending(f => f.Length).Take(100).Select(f => (f.FullName, f.Length, f.LastWriteTimeUtc, "")).ToList();
        var items = new List<(string, long, DateTime, string)>();
        foreach (var g in all.GroupBy(f => f.Length).Where(g => g.Count() > 1))
        {
            foreach (var f in g)
            {
                token.ThrowIfCancellationRequested();
                try { items.Add((f.FullName, f.Length, f.LastWriteTimeUtc, Hash(f.FullName))); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
        return items.GroupBy(x => x.Item4).Where(g => g.Count() > 1).SelectMany(g => g).ToList();
    }

    async Task Scan(bool duplicates)
    {
        string folder = Folder();
        using var cancel = new CancellationTokenSource();
        using var dialog = new Form { Text = "Muzu  /  " + folder, Size = new Size(780, 500), StartPosition = FormStartPosition.CenterScreen, Font = bold };
        var list = new CheckedListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true, CheckOnClick = true };
        var status = new Label { Text = "Scanning… Close to cancel.", Dock = DockStyle.Top, Height = 38 };
        var remove = new Button { Text = "Move checked files to Recycle Bin", Dock = DockStyle.Bottom, Height = 46, Enabled = false };
        dialog.Controls.AddRange([list, status, remove]);
        var rows = new List<(string path, long length, DateTime stamp, string hash)>();
        dialog.Shown += async (_, _) =>
        {
            try
            {
                var token = cancel.Token;
                var found = await Task.Run(() => FindFiles(folder, duplicates, token), token);
                if (cancel.IsCancellationRequested) return;
                rows.AddRange(found);
                foreach (var row in rows) list.Items.Add($"{row.length:N0} B    {row.hash.Truncate(8)}    {row.path}");
                status.Text = $"{rows.Count} files shown. Double-click to reveal. Hidden and linked items skipped.";
                remove.Enabled = true;
            }
            catch (Exception ex) { if (!cancel.IsCancellationRequested) status.Text = ex.Message; }
        };
        list.DoubleClick += (_, _) => { if (list.SelectedIndex >= 0) Reveal(rows[list.SelectedIndex].path); };
        remove.Click += (_, _) =>
        {
            var selected = list.CheckedIndices.Cast<int>().Select(i => rows[i]).ToList();
            if (selected.Count == 0) return;
            if (duplicates && selected.Any(x => !rows.Except(selected).Any(y => y.hash == x.hash && File.Exists(y.path))))
            {
                MessageBox.Show("Keep at least one original in each duplicate group."); return;
            }
            if (!Confirm($"Move {selected.Count} checked files to the Recycle Bin?")) return;
            try
            {
                foreach (var item in selected)
                {
                    var file = new FileInfo(item.path);
                    if (file.LastWriteTimeUtc != item.stamp || file.Length != item.length || file.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("File changed. Scan again.");
                    if (duplicates && (Hash(item.path) != item.hash || !rows.Except(selected).Any(y => y.hash == item.hash && File.Exists(y.path) && Hash(y.path) == item.hash))) throw new IOException("A copy changed. Scan again.");
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(item.path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
            dialog.Close();
        };
        dialog.ShowDialog(); cancel.Cancel();
        await Task.CompletedTask;
    }
}

static class Input
{
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flag, UIntPtr extra);
    public static void History()
    {
        keybd_event(91, 0, 0, 0); keybd_event(86, 0, 0, 0);
        keybd_event(86, 0, 2, 0); keybd_event(91, 0, 2, 0);
    }
}

