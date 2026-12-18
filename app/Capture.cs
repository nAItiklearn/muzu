using System.Drawing.Imaging;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Muzu;

sealed partial class Launcher
{
    internal sealed class CaptureOverlay : Form
    {
        internal CaptureOverlay()
        {
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.Opaque, true);
        }

        internal void RefreshEdges(Rectangle before, Rectangle after)
        {
            if (before == after) return;
            // Include both outlines, even when the pointer crosses the drag origin.
            Rectangle outer = Rectangle.Inflate(Rectangle.Union(before, after), 2, 2);
            Rectangle inner = Rectangle.Inflate(Rectangle.Intersect(before, after), -2, -2);
            if (inner.Width <= 0 || inner.Height <= 0) { Invalidate(outer); return; }
            using var changed = new Region(outer);
            changed.Exclude(inner);
            Invalidate(changed);
        }
    }

    internal static Rectangle DragArea(Rectangle bounds, Point anchor, Point end) =>
        Rectangle.Intersect(bounds, Rectangle.FromLTRB(Math.Min(anchor.X, end.X), Math.Min(anchor.Y, end.Y),
            Math.Max(anchor.X, end.X), Math.Max(anchor.Y, end.Y)));

    internal static void PaintSelection(Graphics g, Rectangle clip, Bitmap bitmap, Bitmap? dim, Rectangle area)
    {
        var frame = dim ?? bitmap;
        g.DrawImage(frame, clip, clip, GraphicsUnit.Pixel);
        if (dim == null || area.Width <= 0 || area.Height <= 0) return;
        var visible = Rectangle.Intersect(clip, area);
        if (visible.Width > 0 && visible.Height > 0) g.DrawImage(bitmap, visible, visible, GraphicsUnit.Pixel);
        g.DrawRectangle(Pens.White, area);
    }

    async Task CaptureRegion(string mode)
    {
        await Task.Delay(80);
        Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
        using var bitmap = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bitmap)) g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
        using var box = new CaptureOverlay { StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None, Bounds = screen, TopMost = true, Cursor = Cursors.Cross, ShowInTaskbar = false, KeyPreview = true };
        bool redacting = mode.StartsWith("Redact"), picking = mode.StartsWith("Pick");
        using var dim = redacting ? null : (Bitmap)bitmap.Clone();
        if (dim != null)
        {
            using var graphics = Graphics.FromImage(dim);
            using var shade = new SolidBrush(Color.FromArgb(110, 12, 23, 41));
            graphics.FillRectangle(shade, 0, 0, dim.Width, dim.Height);
        }
        Rectangle selection = Rectangle.Empty;
        Point anchor = Point.Empty;
        bool selecting = false;
        var masks = new List<Rectangle>();
        box.Paint += (_, e) =>
        {
            var g = e.Graphics;
            PaintSelection(g, e.ClipRectangle, bitmap, dim, selection);
            if (redacting)
            {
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
        box.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            anchor = e.Location;
            selecting = true;
            box.Capture = true;
        };
        box.MouseMove += (_, e) =>
        {
            if (!selecting || picking) return;
            var next = DragArea(box.ClientRectangle, anchor, e.Location);
            box.RefreshEdges(selection, next);
            selection = next;
        };
        box.MouseUp += (_, e) =>
        {
            if (!selecting || e.Button != MouseButtons.Left) return;
            selecting = false;
            box.Capture = false;
            // The release can arrive ahead of the last coalesced mouse move.
            var final = picking ? new Rectangle(anchor, new Size(1, 1)) : DragArea(box.ClientRectangle, anchor, e.Location);
            box.RefreshEdges(selection, final);
            selection = final;
            if (selection.Width < 1 || selection.Height < 1) return;
            if (redacting) { masks.Add(selection); selection = Rectangle.Empty; }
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
        if (Confirm(text.Truncate(300) + "\n\nCopy recognized text?")) Clipboard.SetText(text);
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
