using System.Diagnostics;
using System.IO.Compression;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Drawing;

namespace Muzu;

internal static class Processing
{
    static Processing() => PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    internal static string Engine()
    {
        string local = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (File.Exists(local)) return local;
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
        {
            if (Path.IsPathFullyQualified(dir) && File.Exists(Path.Combine(dir, "ffmpeg.exe"))) return Path.Combine(dir, "ffmpeg.exe");
        }
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Packages");
        if (Directory.Exists(root))
            foreach (var dir in Directory.GetDirectories(root, "Gyan.FFmpeg*"))
                foreach (var file in Directory.EnumerateFiles(dir, "ffmpeg.exe", SearchOption.AllDirectories)) return file;
        throw new FileNotFoundException("Media tools need FFmpeg. Install Gyan.FFmpeg with Windows Package Manager or place ffmpeg.exe alongside Muzu.");
    }

    internal static string Output(string source, string tag, string extension, Action<string> write)
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(source))!;
        string stem = Path.Combine(folder, Path.GetFileNameWithoutExtension(source) + " - " + tag);
        string temp = Path.Combine(folder, ".muzu-" + Guid.NewGuid().ToString("N") + extension);
        try
        {
            write(temp);
            if (!File.Exists(temp) || new FileInfo(temp).Length == 0) throw new IOException("No output was produced.");
            for (int i = 1; ; i++)
            {
                string file = stem + (i == 1 ? "" : $" ({i})") + extension;
                try { File.Move(temp, file); return file; } catch (IOException) when (File.Exists(file)) { }
            }
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    internal static void Json(string path, string output, string label)
    {
        using var stream = File.Create(output);
        using var writer = new System.Text.Json.Utf8JsonWriter(stream, new() { Indented = label != "Minify JSON" });
        if (label == "Table to JSON")
        {
            using var csv = new Microsoft.VisualBasic.FileIO.TextFieldParser(path);
            csv.SetDelimiters(Path.GetExtension(path).ToLowerInvariant() == ".tsv" ? "\t" : ",");
            csv.TrimWhiteSpace = false;
            string[] keys = csv.ReadFields() ?? throw new IOException("Missing column names.");
            if (keys.Any(string.IsNullOrWhiteSpace) || keys.Distinct().Count() != keys.Length)
                throw new IOException("Use unique, nonempty column names.");
            writer.WriteStartArray();
            while (!csv.EndOfData)
            {
                var row = csv.ReadFields();
                if (row?.Length != keys.Length) throw new IOException("Inconsistent column count.");
                writer.WriteStartObject();
                for (int i = 0; i < keys.Length; i++) writer.WriteString(keys[i], row[i]);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        else
        {
            using var source = File.OpenRead(path);
            using var document = System.Text.Json.JsonDocument.Parse(source);
            document.WriteTo(writer);
        }
    }

    internal static void Collage(string[] files, string output)
    {
        if (files.Length is < 2 or > 36) throw new ArgumentException("Choose 2 to 36 photos.");
        int columns = (int)Math.Ceiling(Math.Sqrt(files.Length));
        int rows = (files.Length + columns - 1) / columns;
        using var canvas = new Bitmap(columns * 640, rows * 640);
        using var g = Graphics.FromImage(canvas);
        g.Clear(Color.White);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        for (int i = 0; i < files.Length; i++)
        {
            using var image = Image.FromFile(files[i]);
            int side = Math.Min(image.Width, image.Height);
            g.DrawImage(image, new Rectangle(i % columns * 640 + 6, i / columns * 640 + 6, 628, 628),
                new Rectangle((image.Width - side) / 2, (image.Height - side) / 2, side, side), GraphicsUnit.Pixel);
        }
        canvas.Save(output, ImageFormat.Png);
    }

    internal static void Photo(string input, string output, int width = 0, long limit = 0, string edit = "")
    {
        using var img = Image.FromFile(input);
        if (img.PropertyIdList.Contains(274) && img.GetPropertyItem(274)?.Value is { Length: > 0 } bytes)
            img.RotateFlip(bytes[0] switch { 2 => RotateFlipType.RotateNoneFlipX, 3 => RotateFlipType.Rotate180FlipNone, 4 => RotateFlipType.Rotate180FlipX, 5 => RotateFlipType.Rotate90FlipX, 6 => RotateFlipType.Rotate90FlipNone, 7 => RotateFlipType.Rotate270FlipX, 8 => RotateFlipType.Rotate270FlipNone, _ => RotateFlipType.RotateNoneFlipNone });
        if (edit == "rotate") img.RotateFlip(RotateFlipType.Rotate90FlipNone);
        if (edit == "mirror") img.RotateFlip(RotateFlipType.RotateNoneFlipX);
        int side = Math.Min(img.Width, img.Height);
        var src = edit == "square" ? new Rectangle((img.Width - side) / 2, (img.Height - side) / 2, side, side) : new Rectangle(0, 0, img.Width, img.Height);
        int w = width == 0 ? src.Width : width;
        var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        for (; ; )
        {
            var h = Math.Max(1, (int)Math.Round(w * (double)src.Height / src.Width));
            if ((long)w * h > 80000000 || w > 30000 || h > 30000) throw new ArgumentException("Choose a smaller image size.");
            using var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (output.EndsWith(".jpg")) g.Clear(Color.White);
                g.DrawImage(img, new Rectangle(0, 0, w, h), src, GraphicsUnit.Pixel);
            }
            if (output.EndsWith(".png")) { bmp.Save(output, ImageFormat.Png); return; }
            using var memory = new MemoryStream();
            for (long q = 92; q >= 32; q -= 10)
            {
                using var settings = new EncoderParameters(1);
                settings.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q);
                memory.SetLength(0); memory.Position = 0; bmp.Save(memory, jpeg, settings);
                if (limit == 0 || memory.Length <= limit) { File.WriteAllBytes(output, memory.ToArray()); return; }
            }
            if (w <= 1) throw new IOException("Target too small.");
            w = Math.Max(1, w * 3 / 4);
        }
    }

    internal static void Media(string input, string output, string[] options, CancellationToken cancel)
    {
        var info = new ProcessStartInfo(Engine()) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var arg in new[] { "-nostdin", "-hide_banner", "-loglevel", "error", "-n", "-protocol_whitelist", "file,pipe", "-i", input }.Concat(options).Append(output))
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info)!;
        using var token = cancel.Register(() => { try { process.Kill(true); } catch (InvalidOperationException) { } });
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit(); cancel.ThrowIfCancellationRequested();
        if (process.ExitCode != 0) throw new InvalidOperationException(error.Truncate(420));
    }

    internal static IEnumerable<int> PageOrder(string order, int count)
    {
        var used = new HashSet<int>();
        foreach (string part in order.Split(','))
        {
            var ends = part.Split('-');
            if (ends.Length > 2 || !int.TryParse(ends[0], out int start) || !int.TryParse(ends[^1], out int end)
                || start < 1 || end < 1 || start > count || end > count)
                throw new ArgumentException($"Choose pages from 1 to {count}, separated by commas or hyphens.");
            for (int n = start; ; n += Math.Sign(end - start))
            {
                if (!used.Add(n)) throw new ArgumentException($"Page {n} is listed twice.");
                yield return n - 1;
                if (n == end) break;
            }
        }
    }

    internal static void Pdf(string[] paths, string output, string mode, string secret = "", int page = 1, string order = "")
    {
        using var doc = new PdfDocument();
        foreach (string path in paths)
        {
            if (path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                using var original = PdfReader.Open(path, PdfDocumentOpenMode.Import);
                if (mode == "Arrange PDF pages")
                {
                    foreach (int index in PageOrder(order, original.PageCount)) doc.AddPage(original.Pages[index]);
                }
                else if (mode == "Extract page")
                {
                    if (page > original.PageCount) throw new ArgumentException("Page outside this document.");
                    doc.AddPage(original.Pages[page - 1]);
                }
                else foreach (var p in mode == "Reverse PDF" ? original.Pages.Cast<PdfPage>().Reverse() : original.Pages.Cast<PdfPage>())
                {
                    var added = doc.AddPage(p);
                    if (mode == "Rotate PDF") added.Rotate = (added.Rotate + 90) % 360;
                }
            }
            else
            {
                using var image = XImage.FromFile(path);
                var sheet = doc.AddPage();
                sheet.Width = XUnit.FromPoint(image.PointWidth); sheet.Height = XUnit.FromPoint(image.PointHeight);
                using var gfx = XGraphics.FromPdfPage(sheet);
                gfx.DrawImage(image, 0, 0, image.PointWidth, image.PointHeight);
            }
        }
        if (mode == "Number PDF pages")
        {
            var font = new XFont("Arial", 10);
            for (int i = 0; i < doc.PageCount; i++)
            {
                var sheet = doc.Pages[i];
                if (!Launcher.CanInk(sheet) || sheet.Width.Point < 100 || sheet.Height.Point < 60)
                    throw new IOException("Numbering requires uncropped, upright pages at least 100 by 60 points.");
                using var gfx = XGraphics.FromPdfPage(sheet);
                string text = $"{i + 1} / {doc.PageCount}";
                var rect = new XRect((sheet.Width.Point - 80) / 2, sheet.Height.Point - 25, 80, 16);
                gfx.DrawRectangle(XBrushes.White, rect);
                gfx.DrawString(text, font, XBrushes.Black, rect, XStringFormats.Center);
            }
        }
        if (secret != "")
        {
            doc.SecuritySettings.UserPassword = secret;
            doc.SecuritySettings.OwnerPassword = Guid.NewGuid().ToString("N");
        }
        doc.Save(output);
    }

    internal static void Zip(string[] paths, string output, CancellationToken token)
    {
        using var zip = ZipFile.Open(output, ZipArchiveMode.Create);
        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        void Include(string path, string name)
        {
            token.ThrowIfCancellationRequested();
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked paths cannot be archived.");
            if (!names.Add(name)) throw new IOException("Choose entries with unique names.");
            if (Directory.Exists(path))
            {
                zip.CreateEntry(name + "/");
                foreach (var child in Directory.EnumerateFileSystemEntries(path)) Include(child, name + "/" + Path.GetFileName(child));
            }
            else zip.CreateEntryFromFile(path, name);
        }
        foreach (string p in paths) Include(p, Path.GetFileName(p));
    }

    internal static string Unzip(string input)
    {
        string dest = Path.Combine(Path.GetDirectoryName(input)!, Path.GetFileNameWithoutExtension(input) + " - unpacked");
        if (Directory.Exists(dest) || File.Exists(dest)) throw new IOException("An unpacked folder already exists.");
        using var zip = ZipFile.OpenRead(input);
        if (zip.Entries.Count > 20000 || zip.Entries.Sum(x => x.Length) > 4L * 1024 * 1024 * 1024)
            throw new IOException("Archive exceeds the 4 GB or 20,000 entry extraction limit.");
        if (zip.Entries.Any(e => e.FullName.Contains(':') || e.FullName.Replace('\\', '/').Split('/').Contains("..") || Path.IsPathRooted(e.FullName)))
            throw new IOException("Unexpected archive path.");
        var staging = Path.Combine(Path.GetDirectoryName(dest)!, ".muzu-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            zip.ExtractToDirectory(staging);
            Directory.Move(staging, dest);
            return dest;
        }
        catch
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            throw;
        }
    }
}
