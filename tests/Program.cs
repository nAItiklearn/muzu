using Muzu;
using System.Drawing.Imaging;
using System.IO.Compression;
using PdfSharp.Pdf.IO;

class Checks
{
    static int count;
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine($"ok {++count} {name}");
    }
    [STAThread]
    static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2); Application.EnableVisualStyles();
        var temp = Directory.CreateTempSubdirectory("muzu-");
        string PathFor(string name) => Path.Combine(temp.FullName, name);
        try
        {
            Check(Launcher.Quantity(999) == "999 B" && Launcher.Quantity(100000) == "100 KB", "result sizes");
            Check(!Launcher.CanSaveMasks(true, 1) && !Launcher.CanSaveMasks(false, 0) && Launcher.CanSaveMasks(false, 2), "no save during a drag");
            using (var test = new Bitmap(8, 8))
            {
                Launcher.ApplyMasks(test, [new Rectangle(0, 0, 2, 2), new Rectangle(6, 6, 2, 2)]);
                test.Save(PathFor("mask.png"), ImageFormat.Png);
                using var saved = new Bitmap(PathFor("mask.png"));
                Check(saved.GetPixel(0, 0).ToArgb() == Color.Black.ToArgb() && saved.GetPixel(7, 7).ToArgb() == Color.Black.ToArgb() && saved.GetPixel(4, 4).A == 0, "saved redaction pixels");
            }
            var bounds = new Rectangle(0, 0, 1920, 1080);
            Check(Launcher.DragArea(bounds, new Point(1800, 900), new Point(-50, 80)) ==
                new Rectangle(0, 80, 1800, 820), "reverse drag clips at monitor");
            Check(Launcher.DragArea(bounds, new Point(1, 1), new Point(1920, 1080)).Size ==
                new Size(1919, 1079), "drag release at far corner");
            using (var image = new Bitmap(1920, 1080, PixelFormat.Format32bppPArgb))
            using (var dim = new Bitmap(1920, 1080, PixelFormat.Format32bppPArgb))
            using (var output = new Bitmap(1920, 1080))
            using (var g = Graphics.FromImage(output))
            {
                using (var layer = Graphics.FromImage(image)) layer.Clear(Color.Coral);
                using (var layer = Graphics.FromImage(dim)) layer.Clear(Color.Navy);
                Launcher.PaintSelection(g, bounds, image, dim, Rectangle.Empty);
                var timer = System.Diagnostics.Stopwatch.StartNew();
                for (int x = 100; x <= 1600; x += 5)
                    Launcher.PaintSelection(g, new Rectangle(x-6, 0, 9, 1080), image, dim, new Rectangle(99, 30, x-99, 900));
                Console.WriteLine($"301 synthetic edge repaints in {timer.ElapsedMilliseconds} ms");
                Check(output.GetPixel(1599, 500).ToArgb() == Color.Coral.ToArgb() &&
                    output.GetPixel(1600, 500).ToArgb() == Color.White.ToArgb() &&
                    output.GetPixel(1601, 500).ToArgb() == Color.Navy.ToArgb(), "moving edge has no trails");
                Launcher.PaintSelection(g, bounds, image, dim, new Rectangle(200, 100, 50, 80));
                Check(output.GetPixel(1600, 500).ToArgb() == Color.Navy.ToArgb(), "shrinking selection restores shade");
            }
            if (args.Contains("--ocr"))
            {
                using var sample = new Bitmap(800, 160);
                using (var brush = Graphics.FromImage(sample))
                {
                    brush.Clear(Color.White);
                    using var font = new Font("Arial", 52);
                    brush.DrawString("HELLO WORLD", font, Brushes.Black, 20, 15);
                }
                string text = Launcher.ReadText(sample).GetAwaiter().GetResult();
                Check(text.Contains("HELLO", StringComparison.OrdinalIgnoreCase), "local OCR");
            }
            Check(Launcher.DescribeOutput(PathFor("missing"), 300) == "Result unavailable", "missing result");
            Check(Launcher.DescribeOutput(temp.FullName, null) == "Folder extracted", "extracted folder");
            Check(Launcher.ShouldRest(10,10,false,1) && !Launcher.ShouldRest(9,10,false,1), "awake deadline");
            Check(Launcher.ShouldRest(1,0,true,.19f) && !Launcher.ShouldRest(1,0,false,.19f), "battery guard");
            var matrix = new ZXing.QrCode.QRCodeWriter().encode("muzu-test", ZXing.BarcodeFormat.QR_CODE, 180, 180);
            using (var qr = new Bitmap(180,180)) {
                for(int y=0;y<180;y++) for(int x=0;x<180;x++) qr.SetPixel(x,y,matrix[x,y]?Color.Black:Color.White);
                qr.Save(PathFor("qr.png"), ImageFormat.Png);
            }
            Check(Launcher.DecodeQr(PathFor("qr.png"))=="muzu-test","QR round trip");
            var areaForTest = Directory.CreateDirectory(PathFor("organize")).FullName;
            string note = Path.Combine(areaForTest, "todo.txt");
            File.WriteAllText(note, "original");
            Check(Launcher.CombineFiles([note], [note, PathFor("missing")]).Single() == note, "shelf drops missing and repeated files");
            var plan = MovePlan.List(areaForTest).Single();
            plan.Apply(false);
            File.Move(plan.Destination, note + ".saved");
            File.WriteAllText(plan.Destination, "replaced");
            File.SetLastWriteTimeUtc(plan.Destination, plan.Modified);
            try { plan.Apply(true); throw new Exception("replacement moved"); } catch (IOException) { }
            Check(File.Exists(plan.Destination), "reject replacement with same length and timestamp");
            File.Move(note + ".saved", plan.Destination, true);
            File.WriteAllText(note, "new");
            try { plan.Apply(true); throw new Exception("overwrite"); } catch (IOException) { }
            Check(File.ReadAllText(note) == "new" && !MovePlan.List(areaForTest).Any(), "collision preserved");
            File.Move(note, note + ".extra");
            plan.Apply(true);
            Check(File.ReadAllText(note) == "original", "undo organization");
            var file = PathFor("gradient.png");
            using (var image = new Bitmap(1024, 768))
            {
                using var g = Graphics.FromImage(image);
                g.Clear(Color.Azure);
                for (int x = 0; x < 1000; x += 4) g.DrawLine(Pens.SteelBlue, x, 0, 1024 - x, 768);
                image.Save(file, ImageFormat.Png);
            }
            string hash = Launcher.Hash(file);
            string Make() => Processing.Output(file, "smaller", ".jpg", p => Processing.Photo(file, p, 0, 50000));
            var small = Make();
            Check(new FileInfo(small).Length <= 50000, "JPEG cap");
            Check(Make() != small && Launcher.Hash(file) == hash, "no overwrite");
            Processing.Photo(file, PathFor("square.png"), 300, 0, "square");
            using (var square = Image.FromFile(PathFor("square.png"))) Check(square.Width == 300 && square.Height == 300, "crop and resize");
            foreach (var edit in new[] { "rotate", "mirror", "" })
            {
                var output = PathFor("test" + edit + ".png");
                Processing.Photo(file, output, 0, 0, edit);
                using var picture = Image.FromFile(output);
                Check(picture.Width == (edit == "rotate" ? 768 : 1024) && picture.PropertyIdList.All(id => id != 274), "image transform " + edit);
            }
            var table = PathFor("table.csv");
            File.WriteAllText(table, "name,value\nA,\"one,two\"");
            var json = PathFor("table.json");
            Processing.Json(table, json, "Table to JSON");
            using (var parsed = System.Text.Json.JsonDocument.Parse(File.ReadAllText(json)))
                Check(parsed.RootElement[0].GetProperty("value").GetString() == "one,two", "quoted CSV");
            Check(Launcher.Supports(file, "JPEG copy") && !Launcher.Supports(table, "JPEG copy"), "action filtering");
            var collage = PathFor("collage.png");
            Processing.Collage([file, small], collage);
            using (var grid = Image.FromFile(collage)) Check(grid.Width == 1280, "image grid");
            using (var drawing = new PdfSharp.Pdf.PdfDocument())
            {
                var sheet = drawing.AddPage();
                Check(Launcher.CanInk(sheet), "standard ink geometry");
                sheet.CropBox = new PdfSharp.Pdf.PdfRectangle(new PdfSharp.Drawing.XPoint(50, 70), new PdfSharp.Drawing.XPoint(350, 470));
                Check(!Launcher.CanInk(sheet), "offset ink crop rejected");
            }
            var pdf = PathFor("pages.pdf");
            Processing.Pdf([file, small], pdf, "Merge PDF or images");
            using (var pages = PdfReader.Open(pdf, PdfDocumentOpenMode.Import)) Check(pages.PageCount == 2, "PDF merge");
            Check(Processing.PageOrder("4-3, 1", 4).SequenceEqual([3, 2, 0]), "reverse range and omit");
            foreach (string invalid in new[] { "", "1-2,2", "0", "3", "1-", "1,,2" })
            {
                try { Processing.PageOrder(invalid, 2).ToArray(); throw new Exception("Invalid order accepted"); }
                catch (ArgumentException) { }
            }
            Check(true, "reject malformed, repeated and out-of-bounds pages");
            var numbered = PathFor("numbered.pdf");
            Processing.Pdf([pdf], numbered, "Number PDF pages");
            using (var original = PdfReader.Open(pdf, PdfDocumentOpenMode.Import))
            using (var stamped = PdfReader.Open(numbered, PdfDocumentOpenMode.Import))
                Check(stamped.PageCount == 2 && Enumerable.Range(0, 2).All(i =>
                    stamped.Pages[i].Contents.Elements.Count > original.Pages[i].Contents.Elements.Count), "number every PDF sheet");
            var arranged = PathFor("arranged.pdf");
            Processing.Pdf([pdf], arranged, "Arrange PDF pages", order: "2,1");
            using (var original = PdfReader.Open(pdf, PdfDocumentOpenMode.Import))
            using (var changed = PdfReader.Open(arranged, PdfDocumentOpenMode.Import))
                Check(changed.PageCount == 2 && changed.Pages[0].Width.Point == original.Pages[1].Width.Point &&
                    changed.Pages[1].Width.Point == original.Pages[0].Width.Point, "reordered saved PDF");
            var page = PathFor("one.pdf");
            Processing.Pdf([pdf], page, "Extract page", page: 2);
            using (var pages = PdfReader.Open(page, PdfDocumentOpenMode.Import)) Check(pages.PageCount == 1, "extract page");
            foreach (var action in new[] { "Rotate PDF", "Reverse PDF" })
            {
                var dest = PathFor(action + ".pdf");
                Processing.Pdf([pdf], dest, action);
                using var verify = PdfReader.Open(dest, PdfDocumentOpenMode.Import);
                Check(action == "Rotate PDF" ? verify.Pages[0].Rotate == 90 : verify.PageCount == 2, action);
            }
            var secure = PathFor("secure.pdf");
            Processing.Pdf([page], secure, "Protect PDF", "example-test");
            using (var pages = PdfReader.Open(secure, "example-test", PdfDocumentOpenMode.Import)) Check(pages.PageCount == 1, "password PDF");
            Check(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(secure)).Contains("AESV"), "AES protected file");
            var rendered = Launcher.ExportPages(pdf, 1).GetAwaiter().GetResult();
            Check(File.Exists(rendered), "render PDF page");
            var flattened = Launcher.ExportPages(pdf, null).GetAwaiter().GetResult();
            using (var pages = PdfReader.Open(flattened, PdfDocumentOpenMode.Import)) Check(pages.PageCount == 2, "flatten PDF");
            var zip = PathFor("bundle.zip");
            Processing.Zip([file, small], zip, default);
            Check(Launcher.Hash(Path.Combine(Processing.Unzip(zip), "gradient.png")) == hash, "ZIP roundtrip");
            var bad = PathFor("bad.zip");
            using (var archive = ZipFile.Open(bad, ZipArchiveMode.Create)) archive.CreateEntry("../escaped.txt");
            try { Processing.Unzip(bad); throw new Exception("unsafe extraction"); } catch (IOException) { }
            Check(!File.Exists(PathFor("escaped.txt")), "reject parent path");
            var broken = PathFor("partial.zip");
            using (var archive = ZipFile.Open(broken, ZipArchiveMode.Create))
            {
                archive.CreateEntry("first.txt");
                archive.CreateEntry("first.txt");
            }
            try { Processing.Unzip(broken); throw new Exception("duplicate accepted"); } catch (IOException) { }
            Check(!Directory.Exists(PathFor("partial - unpacked")) && !Directory.EnumerateDirectories(temp.FullName, ".muzu-*").Any(), "failed extraction leaves no partial files");
            File.Copy(zip, broken, true);
            Check(Directory.Exists(Processing.Unzip(broken)), "retry extraction");
            foreach (int x in new[] { 0, -1920 })
            {
                var area = new Rectangle(x, 20, 1919, 1060);
                var left = Launcher.LayoutFor("Left half", area, default);
                var right = Launcher.LayoutFor("Right half", area, default);
                Check(left.Right == right.Left && Rectangle.Union(left, right) == area, "odd width halves " + x);
            }
            if (args.Contains("--media"))
            {
                var movie = PathFor("sample.mp4");
                var engine = new System.Diagnostics.ProcessStartInfo(Processing.Engine()) { UseShellExecute = false, CreateNoWindow = true };
                foreach (var arg in new[] { "-nostdin", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc2=size=160x120:duration=1", "-f", "lavfi", "-i", "sine=duration=1", "-c:v", "libx264", "-c:a", "aac", movie }) engine.ArgumentList.Add(arg);
                using var generator = System.Diagnostics.Process.Start(engine)!;
                generator.WaitForExit();
                Check(generator.ExitCode == 0, "media fixture");
                foreach (var (name, recipe) in Launcher.media)
                {
                    string source = name == "WebP image" ? file : name.StartsWith("HEIC") ? PathFor("WebP image.webp") : movie;
                    var destination = PathFor(name + recipe.ext);
                    string[] options = name.StartsWith("Trim") ? ["-ss", "0", "-t", "0.4"] : recipe.args;
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                    Processing.Media(source, destination, options, timeout.Token);
                    Check(new FileInfo(destination).Length > 50, name);
                }
            }
            string scanPath = Directory.CreateDirectory(PathFor("review")).FullName;
            File.WriteAllText(Path.Combine(scanPath, "alpha"), "aaa");
            File.WriteAllText(Path.Combine(scanPath, "beta"), "aaa");
            File.WriteAllText(Path.Combine(scanPath, "gamma"), "bbb");
            File.WriteAllText(Path.Combine(scanPath, "longer"), "cccc");
            Check(Launcher.FindFiles(scanPath, true, default).Count == 2, "duplicate content and equal size decoy");
            Check(Launcher.FindFiles(scanPath, false, default).First().length == 4, "largest first");
            try { Launcher.FindFiles(scanPath, true, new CancellationToken(true)); throw new Exception("cancel ignored"); }
            catch (OperationCanceledException) { Check(true, "cancel scan"); }
            using (var window = new Form { Text = "Muzu disposable window", ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None })
            {
                window.Show();
                var area = Screen.FromHandle(window.Handle).WorkingArea;
                foreach (var mode in new[] { "Left half", "Right half", "Top half", "Bottom half", "Left third", "Middle third", "Right third", "Center" })
                {
                    var expected = Launcher.LayoutFor(mode, area, window.Size);
                    Launcher.PositionWindow(window.Handle, mode);
                    Application.DoEvents();
                    Check(window.Bounds == expected, mode + " window");
                }
                Launcher.PositionWindow(window.Handle, "Maximize");
                Application.DoEvents();
                Check(window.WindowState == FormWindowState.Maximized, "maximize");
                window.Close();
            }
            using var app = new Launcher([], enableShortcut: false);
            app.Show(); Application.DoEvents();
            Check(Math.Abs(app.Width * 96.0 / app.DeviceDpi - 361) < 2, "compact launcher dimensions");
            Check(app.Opacity >= .94, "readable opacity");
            using var screenshot = new Bitmap(app.Width, app.Height);
            app.SelectGroup(""); // Keep hover state out of the website screenshot.
            app.DrawToBitmap(screenshot, app.ClientRectangle);
            if (args.Contains("--snapshot")) screenshot.Save("out/launcher.png", ImageFormat.Png);
            var search = app.Controls.OfType<TextBox>().Single();
            var list = app.Controls.OfType<ListBox>().Single();
            var catalog = new Dictionary<string, string[]>();
            int actions = 0;
            for (int i = 0; i < app.groups.Length; i++)
            {
                app.SelectGroup("");
                double angle = (i * 45 - 90) * Math.PI / 180;
                float factor = app.ClientSize.Width / 440f;
                var pt = new Point((int)((220 + 126 * Math.Cos(angle)) * factor), (int)((232 + 126 * Math.Sin(angle)) * factor));
                Check(app.Hit(pt) == i, "hit " + app.groups[i]);
                app.SelectGroup(app.groups[i]);
                Check(list.Items.Count > 0 && list.Items.Cast<object>().All(x => !string.IsNullOrWhiteSpace(x.ToString())), "labels " + app.groups[i]);
                catalog[app.groups[i]] = list.Items.Cast<object>().Select(item => item.ToString()!).ToArray();
                actions += list.Items.Count;
            }
            if (args.Contains("--catalog"))
                File.WriteAllText("site/actions.json", System.Text.Json.JsonSerializer.Serialize(catalog,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"Actions: {actions}");
            app.SelectGroup("");
            search.Text = "jpeg";
            Check(list.Items.Count > 1, "search");
            search.Text = "no-such-action";
            Check(list.Items.Count == 0, "no match");
            app.busy = true;
            app.RequestQuit();
            Check(!app.IsDisposed, "busy tray quit blocked");
            app.busy = false;
            app.RequestQuit();
            Check(app.IsDisposed, "idle tray quit succeeds");
        }
        finally { temp.Delete(true); }
    }
}

