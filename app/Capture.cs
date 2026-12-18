using System.Drawing.Imaging;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Muzu;

sealed partial class Launcher
{
    async Task CaptureRegion(string mode)
    {
        await Task.Delay(220);
        Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
        using var bitmap = new Bitmap(screen.Width, screen.Height);
        using (var g = Graphics.FromImage(bitmap)) g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
        using var box = new Form { StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None, Bounds = screen, TopMost = true, Cursor = Cursors.Cross, ShowInTaskbar = false, KeyPreview = true };
        box.BackgroundImage = bitmap;
        Rectangle selection = Rectangle.Empty;
        Point anchor = Point.Empty;
        bool selecting = false, redacting = false;
        var masks = new List<Rectangle>();
        box.Paint += (_, e) =>
        {
            var g = e.Graphics;
            using var shade = new SolidBrush(Color.FromArgb(110, 12, 23, 41));
            if (!redacting)
            {
                g.FillRectangle(shade, box.ClientRectangle);
                if (!selection.IsEmpty) g.DrawImage(bitmap, selection, selection, GraphicsUnit.Pixel);
                g.DrawRectangle(Pens.White, selection);
            }
            else
            {
                g.DrawImageUnscaled(bitmap, Point.Empty);
                foreach (var mask in masks) g.FillRectangle(Brushes.Black, mask);
                if (selecting) g.FillRectangle(Brushes.Black, selection);
            }
            var help = redacting ? "Drag black boxes   /   Backspace undoes   /   Enter saves full screen   /   Esc cancels" :
                mode.StartsWith("Pick") ? "Click to copy HEX   /   Esc cancels" : "Drag to capture a region   /   Esc cancels";
            TextRenderer.DrawText(g, help, bold, new Point(24, 22), Color.White, Color.Black);
        };
        box.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) box.Close();
            if (redacting && e.KeyCode == Keys.Back && masks.Count > 0) { masks.RemoveAt(masks.Count - 1); box.Invalidate(); }
            if (redacting && e.KeyCode == Keys.Enter && CanSaveMasks(selecting, masks.Count))
            {
                selection = new Rectangle(Point.Empty, bitmap.Size); box.DialogResult = DialogResult.OK;
            }
        };
        redacting = mode.StartsWith("Redact");
        box.MouseDown += (_, e) => { anchor = e.Location; selecting = true; };
        box.MouseMove += (_, e) =>
        {
            if (!selecting) return;
            selection = Rectangle.Intersect(box.ClientRectangle, Rectangle.FromLTRB(Math.Min(anchor.X, e.X), Math.Min(anchor.Y, e.Y), Math.Max(anchor.X, e.X), Math.Max(anchor.Y, e.Y)));
            box.Invalidate();
        };
        box.MouseUp += (_, e) =>
        {
            selecting = false;
            if (mode.StartsWith("Pick")) selection = new Rectangle(anchor, new Size(1, 1));
            if (selection.Width < 1 || selection.Height < 1) return;
            if (redacting) { masks.Add(selection); selection = Rectangle.Empty; box.Invalidate(); }
            else box.DialogResult = DialogResult.OK;
        };
        if (box.ShowDialog() != DialogResult.OK) return;
        if (mode.StartsWith("Pick"))
        {
            var c = bitmap.GetPixel(selection.X, selection.Y);
            Clipboard.SetText($"#{c.R:X2}{c.G:X2}{c.B:X2}"); return;
        }
        using var image = bitmap.Clone(selection, PixelFormat.Format32bppArgb);
        if (redacting) ApplyMasks(image, masks);
        if (mode.StartsWith("Copy")) { Clipboard.SetImage(image); return; }
        if (mode.StartsWith("Read"))
        {
            await Recognize(image); return;
        }
        using var save = new SaveFileDialog { FileName = $"Muzu {DateTime.Now:yyyyMMdd-HHmmss}.png", Filter = "PNG image|*.png" };
        if (save.ShowDialog() != DialogResult.OK) return;
        using (var output = File.Open(save.FileName, FileMode.CreateNew)) image.Save(output, ImageFormat.Png);
        if (mode.StartsWith("Annotate")) Launch("mspaint.exe", save.FileName);
    }
    internal static bool CanSaveMasks(bool dragging, int count) => !dragging && count > 0;
    internal static void ApplyMasks(Bitmap image, IEnumerable<Rectangle> masks)
    {
        using var g = Graphics.FromImage(image);
        foreach (var mask in masks) g.FillRectangle(Brushes.Black, mask);
    }
    static async Task Recognize(Bitmap image)
    {
        string text = await ReadText(image);
        Clipboard.SetText(text);
        MessageBox.Show("Copied text\n\n" + text.Truncate(300), "Muzu");
    }

    internal static async Task<string> ReadText(Bitmap image)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages() ?? throw new InvalidOperationException("Install an OCR language in Windows Settings.");
        using var data = new MemoryStream(); image.Save(data, ImageFormat.Png); data.Position = 0;
        using var stream = data.AsRandomAccessStream();
        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var pixels = await decoder.GetSoftwareBitmapAsync();
        var result = await engine.RecognizeAsync(pixels);
        if (string.IsNullOrWhiteSpace(result.Text)) throw new InvalidOperationException("No text detected.");
        return result.Text;
    }
}
