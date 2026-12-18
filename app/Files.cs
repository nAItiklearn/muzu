namespace Muzu;

sealed partial class Launcher
{
    static void Reveal(string path) => Launch("explorer.exe", "/select,", path);
    void Pick()
    {
        busy = true;
        try
        {
            using var d = new OpenFileDialog { Multiselect = true, Title = "Choose files to work on" };
            if (d.ShowDialog() == DialogResult.OK) { files = d.FileNames; SelectGroup("Files"); Show(); Activate(); }
        }
        finally { busy = false; }
    }
    string[] Selection()
    {
        if (files.Length > 0) return files;
        using var d = new OpenFileDialog { Multiselect = true };
        if (d.ShowDialog() != DialogResult.OK) throw new OperationCanceledException();
        return d.FileNames;
    }
    static int Number(string label, int def, int max = 100000)
    {
        if (int.TryParse(Ask(label, def.ToString()), out int n) && n >= 1 && n <= max) return n;
        throw new ArgumentException($"Enter a number between 1 and {max}.");
    }

    static readonly string[] photo = ["JPEG copy", "PNG copy", "Fit JPEG to KB", "Resize width", "Square crop", "Rotate right", "Mirror", "Strip metadata"];
    static readonly string[] pdf = ["Merge PDF or images", "Extract page", "Rotate PDF", "Reverse PDF", "Protect PDF", "Arrange PDF pages", "Number PDF pages"];
    internal static readonly Dictionary<string, (string ext, string[] args)> media = new()
    {
        ["WebP image"] = (".webp", ["-frames:v", "1", "-c:v", "libwebp"]),
        ["HEIC, AVIF, WebP to JPEG"] = (".jpg", ["-frames:v", "1", "-q:v", "2"]),
        ["MP4 video"] = (".mp4", ["-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac"]),
        ["Compress video"] = (".mp4", ["-c:v", "libx264", "-crf", "29", "-c:a", "aac", "-b:a", "96k"]),
        ["Mute video"] = (".mp4", ["-an", "-c:v", "libx264"]),
        ["Video to GIF"] = (".gif", ["-vf", "fps=12,scale=480:-1"]),
        ["Video thumbnail"] = (".png", ["-frames:v", "1"]),
        ["MP3 audio"] = (".mp3", ["-vn", "-q:a", "2"]),
        ["WAV audio"] = (".wav", ["-vn"]),
        ["FLAC audio"] = (".flac", ["-vn"]),
        ["Normalize audio"] = (".wav", ["-vn", "-af", "loudnorm"]),
        ["Video to 720p"] = (".mp4", ["-vf", "scale=-2:720", "-c:v", "libx264"]),
        ["Rotate video clockwise"] = (".mp4", ["-vf", "transpose=1"]),
        ["Video to WebM"] = (".webm", ["-c:v", "libvpx-vp9", "-c:a", "libopus"]),
        ["M4A audio"] = (".m4a", ["-vn", "-c:a", "aac"]),
        ["Mono audio"] = (".wav", ["-vn", "-ac", "1"]),
        ["Remove silence from audio"] = (".wav", ["-vn", "-af", "silenceremove=start_periods=1:start_threshold=-45dB:stop_periods=-1:stop_duration=0.5:stop_threshold=-45dB"]),
        ["Audio waveform"] = (".png", ["-filter_complex", "showwavespic=s=1200x280:colors=0x3461d6", "-frames:v", "1"]),
        ["Audio half speed"] = (".wav", ["-vn", "-af", "atempo=0.5"]),
        ["Audio double speed"] = (".wav", ["-vn", "-af", "atempo=2"]),
        ["Video half speed"] = (".mp4", ["-vf", "setpts=2*PTS", "-af", "atempo=0.5", "-c:v", "libx264"]),
        ["Video double speed"] = (".mp4", ["-vf", "setpts=0.5*PTS", "-af", "atempo=2", "-c:v", "libx264"]),
        ["Square video crop"] = (".mp4", ["-vf", "crop=min(iw\\,ih):min(iw\\,ih)", "-c:v", "libx264"]),
        ["MOV video"] = (".mov", ["-c:v", "libx264", "-c:a", "aac"]),
        ["Trim video"] = (".mp4", []),
        ["Trim audio"] = (".mp3", [])
    };

    internal static bool Supports(string file, string label)
    {
        if (label is "Create ZIP" or "Choose other files") return true;
        var ext = Path.GetExtension(file).ToLowerInvariant();
        if (Directory.Exists(file)) return false;
        return ext switch
        {
            ".zip" => label == "Extract ZIP",
            ".pdf" => pdf.Contains(label) || label.Contains("PDF"),
            ".heic" or ".avif" or ".webp" or ".heif" => label.StartsWith("HEIC"),
            ".png" or ".jpg" or ".bmp" or ".jpeg" or ".gif" or ".tiff" or ".tif" =>
                photo.Contains(label) || label is "Read QR code" or "Read image text" or "WebP image" or "Merge PDF or images" or "Image collage",
            ".mp4" or ".mov" or ".avi" or ".mkv" or ".webm" or ".m4v" or ".wmv" =>
                media.ContainsKey(label) && !label.StartsWith("HEIC") && label != "WebP image",
            ".wav" or ".flac" or ".mp3" or ".m4a" or ".ogg" or ".aac" or ".opus" or ".wma" =>
                label.Contains("audio", StringComparison.OrdinalIgnoreCase),
            ".json" => label is "Format JSON" or "Minify JSON",
            ".csv" or ".tsv" => label == "Table to JSON",
            _ => false
        };
    }

    int Priority(string label) => files.Length == 0 ? 0 : label switch
    {
        "Choose other files" => -1,
        "Create ZIP" => 0,
        _ => 1
    };

    internal static string DecodeQr(string path)
    {
        using var source = Image.FromFile(path);
        int w = source.Width, h = source.Height;
        if ((long)w*h > 24000000) throw new IOException("Use a smaller image for QR reading.");
        using var image = new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(image)) { g.Clear(Color.White); g.DrawImageUnscaled(source,0,0); }
        var data = image.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,image.PixelFormat);
        byte[] buffer = new byte[w*h*4];
        try { System.Runtime.InteropServices.Marshal.Copy(data.Scan0,buffer,0,buffer.Length); }
        finally { image.UnlockBits(data); }
        var reader = new ZXing.BarcodeReaderGeneric();
        reader.Options.PossibleFormats = [ZXing.BarcodeFormat.QR_CODE];
        return reader.Decode(buffer,w,h,ZXing.RGBLuminanceSource.BitmapFormat.BGRA32)?.Text
            ?? throw new IOException("No readable QR code found.");
    }

    void FileTools()
    {
        Add("Files", "Choose other files", Pick);
        foreach (var label in photo.Concat(pdf).Concat(media.Keys).Concat(["Read QR code", "Image collage", "Format JSON", "Minify JSON", "Table to JSON", "Create ZIP", "Extract ZIP", "Sign PDF with ink", "Read image text", "PDF page to PNG", "Compress PDF scans"]))
            tools.Add(new("Files", label, () => ConvertFiles(label)));
    }

    static string Password()
    {
        using var dialog = new Form { Text = "Password for new PDF", ClientSize = new Size(340, 92), StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog };
        var input = new TextBox { UseSystemPasswordChar = true, Top = 12, Left = 12, Width = 316 };
        var ok = new Button { Text = "Protect", DialogResult = DialogResult.OK, Left = 225, Top = 48, Width = 103 };
        dialog.Controls.AddRange([input, ok]); dialog.AcceptButton = ok;
        return dialog.ShowDialog() == DialogResult.OK && input.Text.Length > 0 ? input.Text : throw new OperationCanceledException();
    }

    async Task ConvertFiles(string label)
    {
        string[] paths = Selection();
        if (paths.Length > 1 && label is "Read QR code" or "Sign PDF with ink" or "Read image text" or "PDF page to PNG" or "Compress PDF scans")
            throw new ArgumentException("Choose one file for this action.");
        if (label == "Read QR code")
        {
            string text = await Task.Run(() => DecodeQr(paths[0]));
            if (Confirm(text.Truncate(500) + "\n\nCopy decoded text?")) Clipboard.SetText(text);
            return;
        }
        if (label == "Sign PDF with ink") { await Sign(paths[0]); return; }
        if (label == "Read image text") { using var source = Image.FromFile(paths[0]); using var pixels = new Bitmap(source); await Recognize(pixels); return; }
        if (label == "PDF page to PNG" || label == "Compress PDF scans") { await RenderPdf(paths[0], label == "PDF page to PNG"); return; }
        int width = label == "Resize width" ? Number("Width in pixels", 1080, 30000) : 0;
        long limit = label == "Fit JPEG to KB" ? 1000L * Number("Maximum KB. Dimensions may shrink.", 100) : 0;
        int page = label == "Extract page" ? Number("Page number", 1) : 1;
        if (label == "Number PDF pages" && !Confirm("Stamp page numbers at the bottom center of a copy? Check the footer for overlapping text.")) return;
        string order = label == "Arrange PDF pages"
            ? Ask("Pages to keep, in order. Example: 3, 1-2. Omitted pages stay out of the copy.", "1") : "";
        string secret = label == "Protect PDF" ? Password() : "";
        string[] trim = [];
        if (label.StartsWith("Trim"))
        {
            if (!int.TryParse(Ask("Start in seconds", "0"), out int start) || start < 0) throw new ArgumentException("Enter a nonnegative start time.");
            trim = ["-ss", start.ToString(), "-t", Number("Duration in seconds", 10).ToString()];
        }
        if (label == "Merge PDF or images" && !Confirm("Combine in this order?\n" + string.Join("\n", paths.Select(Path.GetFileName)))) return;
        using var cts = new CancellationTokenSource();
        using var progress = new Form { Text = "Muzu", TopMost = true, StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(360, 96), ControlBox = false };
        var button = new Button { Text = "Cancel remaining work", Dock = DockStyle.Bottom, Height = 36 };
        button.Click += (_, _) => { button.Enabled = false; cts.Cancel(); };
        var message = new Label { Text = label + "…", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        progress.Controls.AddRange([message, button]); progress.Show();
        var outputs = new List<string>();
        long?[] sourceSizes = [];
        try
        {
            await Task.Run(() =>
            {
                var token = cts.Token;
                sourceSizes = paths.Select(TryLength).ToArray();
                if (label == "Image collage") outputs.Add(Processing.Output(paths[0], "collage", ".png", o => Processing.Collage(paths, o)));
                else if (label == "Create ZIP") outputs.Add(Processing.Output(paths[0], "bundle", ".zip", o => Processing.Zip(paths, o, token)));
                else if (label == "Merge PDF or images") outputs.Add(Processing.Output(paths[0], "combined", ".pdf", o => Processing.Pdf(paths, o, label)));
                else foreach (var path in paths)
                {
                    token.ThrowIfCancellationRequested();
                    if (Directory.Exists(path)) throw new IOException("Choose Create ZIP for folders.");
                    if (label == "Extract ZIP") outputs.Add(Processing.Unzip(path));
                    else if (label.Contains("JSON")) outputs.Add(Processing.Output(path, "muzu", ".json", o => Processing.Json(path, o, label)));
                    else if (photo.Contains(label))
                    {
                        var edit = label switch { "Square crop" => "square", "Rotate right" => "rotate", "Mirror" => "mirror", _ => "" };
                        outputs.Add(Processing.Output(path, "muzu", label is "JPEG copy" or "Fit JPEG to KB" ? ".jpg" : ".png", o => Processing.Photo(path, o, width, limit, edit)));
                    }
                    else if (pdf.Contains(label))
                    {
                        if (!path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) throw new IOException("Select a PDF.");
                        outputs.Add(Processing.Output(path, "muzu", ".pdf", o => Processing.Pdf([path], o, label, secret, page, order)));
                    }
                    else
                    {
                        var recipe = media[label];
                        outputs.Add(Processing.Output(path, "muzu", recipe.ext, o => Processing.Media(path, o, [.. recipe.args, .. trim], token)));
                    }
                }
            });
        }
        finally { progress.Close(); }
        files = [];
        ShowResults(sourceSizes, outputs);
    }
}

