namespace Muzu;

sealed partial class Launcher
{
    internal static string Quantity(long bytes) => bytes switch
    {
        < 1000 => $"{bytes} B",
        < 1000000 => $"{bytes / 1000d:0.#} KB",
        < 1000000000 => $"{bytes / 1000000d:0.##} MB",
        _ => $"{bytes / 1000000000d:0.##} GB"
    };

    internal static long? TryLength(string path)
    {
        try { return new FileInfo(path).Length; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    internal static string DescribeOutput(string file, long? before)
    {
        if (Directory.Exists(file)) return "Folder extracted";
        if (TryLength(file) is not long after) return "Result unavailable";
        if (before is not long size || size <= 0) return Quantity(after);
        return $"{Quantity(size)}   →   {Quantity(after)}" +
            (after < size ? $"     ·     {100d * (size - after) / size:0.#}% smaller" : "");
    }

    void ShowResults(long?[] sources, List<string> outputs)
    {
        if (outputs.Count == 0) return;
        using var receipt = new Form
        {
            Text = "Muzu • Saved", Icon = mark, BackColor = BackColor, ForeColor = ink,
            AutoScaleMode = AutoScaleMode.None, StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false
        };
        int U(int pixels) => (int)Math.Round(pixels * DeviceDpi / 96d);
        receipt.ClientSize = new Size(U(458), U(267));
        var heading = new Label
        {
            Text = outputs.Count == 1 ? "Saved a copy." : $"Saved {outputs.Count} results.",
            Font = title, AutoSize = true, Location = new Point(U(22), U(17))
        };
        var output = new ComboBox
        {
            AccessibleName = "Saved result", DropDownStyle = ComboBoxStyle.DropDownList,
            Font = bold, Left = U(26), Top = U(80), Width = U(406), DropDownWidth = U(600)
        };
        var sizes = new Label
        {
            Left = U(25), Top = U(128), Width = U(410), Height = U(60),
            AutoEllipsis = true, Font = bold, ForeColor = blue, UseMnemonic = false
        };
        Button ActionButton(string text, int x, int width, bool primary = false)
        {
            var button = new Button
            {
                Text = text, Font = bold, FlatStyle = FlatStyle.Flat,
                BackColor = primary ? blue : Color.White, ForeColor = primary ? Color.White : ink,
                Left = U(x), Top = U(197), Width = U(width), Height = U(44), Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            receipt.Controls.Add(button);
            return button;
        }
        var reveal = ActionButton("Show in Explorer", 26, 166, true);
        var copy = ActionButton("Copy path", 202, 120);
        var done = ActionButton("Done", 332, 100);
        done.DialogResult = DialogResult.OK;
        receipt.AcceptButton = done;
        receipt.CancelButton = done;
        receipt.Controls.AddRange([heading, output, sizes]);
        output.Items.AddRange(outputs.Select(p => Path.GetFileName(p)).ToArray());
        long? combined = sources.All(size => size.HasValue) ? sources.Sum() : null;
        int revision = 0;
        output.SelectedIndexChanged += async (_, _) =>
        {
            int i = output.SelectedIndex;
            if (i < 0) return;
            int version = ++revision;
            string file = outputs[i];
            copy.Text = "Copy path";
            sizes.Text = "Checking result…";
            reveal.Enabled = copy.Enabled = false;
            long? before = sources.Length == outputs.Count ? sources[i] : combined;
            var summary = await Task.Run(() => DescribeOutput(file, before));
            if (receipt.IsDisposed || version != revision) return;
            reveal.Enabled = copy.Enabled = summary != "Result unavailable";
            sizes.Text = summary + Environment.NewLine + Path.GetDirectoryName(file);
        };
        output.SelectedIndex = 0;
        copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(outputs[output.SelectedIndex]); copy.Text = "Copied"; }
            catch (System.Runtime.InteropServices.ExternalException) { copy.Text = "Try again"; }
        };
        reveal.Click += (_, _) =>
        {
            try { Reveal(outputs[output.SelectedIndex]); receipt.Close(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Muzu"); }
        };
        receipt.ShowDialog();
    }
}
