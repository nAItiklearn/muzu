namespace Muzu;

internal record MovePlan(string Source, string Destination, long Bytes, DateTime Modified, (uint, ulong) Identity)
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,
        [System.Runtime.InteropServices.Out] uint[] fields);

    static (uint, ulong) Identify(string path)
    {
        using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        uint[] fields = new uint[13];
        if (!GetFileInformationByHandle(handle, fields)) throw new IOException("Cannot verify file identity.");
        return (fields[7], ((ulong)fields[11] << 32) | fields[12]);
    }

    static void Guard(string folder)
    {
        for (DirectoryInfo? dir = new(folder); dir != null; dir = dir.Parent)
        {
            dir.Refresh();
            if (dir.LinkTarget != null || (dir.Exists && dir.Attributes.HasFlag(FileAttributes.ReparsePoint)))
                throw new IOException("Linked folders are excluded.");
        }
    }

    internal static IEnumerable<MovePlan> List(string folder)
    {
        Guard(folder);
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles())
        {
            if ((file.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue;
            var kind = file.Extension.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".heic" or ".webp" => "Images",
                ".pdf" => "PDFs",
                ".txt" or ".docx" or ".xlsx" or ".pptx" or ".csv" => "Documents",
                ".mp4" or ".mov" or ".avi" or ".mkv" => "Videos",
                ".mp3" or ".wav" or ".flac" or ".m4a" => "Audio",
                ".zip" or ".7z" or ".rar" => "Archives",
                _ => null
            };
            if (kind == null) continue;
            var dest = Path.Combine(folder, kind, file.Name);
            if (!Path.Exists(dest)) yield return new(file.FullName, dest, file.Length, file.LastWriteTimeUtc, Identify(file.FullName));
        }
    }

    internal void Apply(bool undo)
    {
        string from = undo ? Destination : Source, to = undo ? Source : Destination;
        Guard(Path.GetDirectoryName(from)!);
        Guard(Path.GetDirectoryName(to)!);
        var file = new FileInfo(from);
        if (!file.Exists || file.Length != Bytes || file.LastWriteTimeUtc != Modified ||
            (file.Attributes & FileAttributes.ReparsePoint) != 0 || Identify(from) != Identity)
            throw new IOException("File changed since preview.");
        var dir = Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        foreach (var parent in new[] { dir, file.Directory })
            if (parent == null || parent.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Linked folders are excluded.");
        File.Move(from, to, false);
    }
}

sealed partial class Launcher
{
    readonly List<MovePlan> moved = [];
    void Organize(bool undo)
    {
        if (undo && moved.Count == 0) { MessageBox.Show("No moves to undo in this session."); return; }
        var plans = undo ? moved.ToArray() : MovePlan.List(Folder()).ToArray();
        if (plans.Length == 0) { MessageBox.Show("No supported files to move. Existing names are skipped."); return; }
        using var dialog = new Form { Text = undo ? "Undo moves" : "Organize folder", StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(660,420), Font = bold };
        var list = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, HorizontalScrollbar = true };
        var run = new Button { Text = undo ? "Restore selected files" : "Move selected files", Dock = DockStyle.Bottom, Height = 48, DialogResult = DialogResult.OK };
        var description = new Label { Text = "Review paths before moving. Undo is available until Muzu exits.", Dock = DockStyle.Top, Height = 42 };
        foreach (var plan in plans)
            list.Items.Add(undo ? $"{plan.Destination} → {plan.Source}" : $"{Path.GetFileName(plan.Source)} → {plan.Destination}");
        dialog.Controls.AddRange([list,run,description]);
        if (dialog.ShowDialog() != DialogResult.OK || list.CheckedIndices.Count == 0) return;
        int success = 0;
        List<string> errors = [];
        foreach (int index in list.CheckedIndices)
        {
            var plan = plans[index];
            try
            {
                plan.Apply(undo);
                if (undo) moved.Remove(plan); else moved.Add(plan);
                success++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { errors.Add(Path.GetFileName(plan.Source) + " — " + ex.Message); }
        }
        files = [];
        MessageBox.Show($"Moved {success}. Skipped {errors.Count}.\\n" + string.Join("\\n", errors.Take(4)), "Muzu");
    }
}
