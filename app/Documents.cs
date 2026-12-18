using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;
using PdfSharp.Drawing;
using PdfSharp.Pdf.IO;
using System.Drawing.Imaging;
using Document = PdfSharp.Pdf.PdfDocument;

namespace Muzu;

sealed partial class Launcher
{
    static async Task<Bitmap> PageImage(PdfDocument doc, uint index, uint max)
    {
        if (index >= doc.PageCount) throw new ArgumentException("Page outside this document.");
        using var page = doc.GetPage(index);
        double scale = max / Math.Max(page.Size.Width, page.Size.Height);
        var options = new PdfPageRenderOptions
        {
            DestinationWidth = (uint)Math.Max(1, Math.Round(page.Size.Width * scale)),
            DestinationHeight = (uint)Math.Max(1, Math.Round(page.Size.Height * scale))
        };
        using var buffer = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(buffer, options);
        buffer.Seek(0);
        using var stream = buffer.AsStreamForRead();
        using var source = Image.FromStream(stream);
        return new Bitmap(source);
    }

    internal static async Task<string> ExportPages(string file, int? page)
    {
        var doc = await PdfDocument.LoadFromFileAsync(await StorageFile.GetFileFromPathAsync(file));
        if (page.HasValue)
        {
            using var image = await PageImage(doc, (uint)(page.Value - 1), 2200);
            return Processing.Output(file, $"page {page}", ".png", o => image.Save(o, ImageFormat.Png));
        }
        if (doc.PageCount > 100) throw new IOException("Choose a PDF with at most 100 pages.");
        using var output = new Document();
        for (uint i = 0; i < doc.PageCount; i++)
        {
            using var bitmap = await PageImage(doc, i, 1400);
            using var memory = new MemoryStream();
            bitmap.Save(memory, ImageFormat.Jpeg); memory.Position = 0;
            using var input = XImage.FromStream(memory);
            using var original = doc.GetPage(i);
            var sheet = output.AddPage();
            sheet.Width = XUnit.FromPoint(original.Size.Width * 0.75);
            sheet.Height = XUnit.FromPoint(original.Size.Height * 0.75);
            using var gfx = XGraphics.FromPdfPage(sheet);
            gfx.DrawImage(input, 0, 0, sheet.Width.Point, sheet.Height.Point);
        }
        return Processing.Output(file, "flattened", ".pdf", o => output.Save(o));
    }

    async Task RenderPdf(string file, bool single)
    {
        if (!single && !Confirm("Make an image-only copy? This removes selectable text, signatures, links and forms. Output may be larger.")) return;
        int? page = single ? Number("Page number", 1) : null;
        var path = await Task.Run(() => ExportPages(file, page));
        files = [];
        ShowResults([TryLength(file)], [path]);
    }

    internal static bool CanInk(PdfSharp.Pdf.PdfPage page)
    {
        var media = page.MediaBox;
        var crop = page.CropBox;
        return page.Rotate == 0 && media.X1 == 0 && media.Y1 == 0 &&
            (crop.IsZero || (crop.X1 == 0 && crop.Y1 == 0 && crop.X2 == media.X2 && crop.Y2 == media.Y2));
    }

    async Task Sign(string file)
    {
        var doc = await PdfDocument.LoadFromFileAsync(await StorageFile.GetFileFromPathAsync(file));
        int index = Number("Page for handwritten ink", 1, (int)doc.PageCount) - 1;
        using var pdf = PdfReader.Open(file, PdfDocumentOpenMode.Modify);
        var page = pdf.Pages[index];
        if (!CanInk(page)) throw new IOException("Ink requires an uncropped, unrotated page starting at the origin.");
        var work = Screen.FromPoint(Cursor.Position).WorkingArea;
        using var preview = await PageImage(doc, (uint)index, (uint)Math.Clamp(Math.Min(work.Height - 180, work.Width - 100), 280, 1100));
        var strokes = new List<List<Point>>();
        using var panel = new Form { Text = "Draw on page • Backspace undoes", StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, KeyPreview = true, ClientSize = new Size(preview.Width, preview.Height + 46) };
        var surface = new PictureBox { Image = preview, Size = preview.Size, Cursor = Cursors.Cross };
        var save = new Button { Text = "Save ink on a new PDF", Dock = DockStyle.Bottom, Height = 44, DialogResult = DialogResult.OK };
        panel.Controls.AddRange([surface, save]);
        panel.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) panel.Close();
            if (e.KeyCode == Keys.Back && strokes.Count > 0) { strokes.RemoveAt(strokes.Count - 1); surface.Invalidate(); }
        };
        surface.MouseDown += (_, e) => strokes.Add([e.Location]);
        surface.MouseMove += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && strokes.Count > 0 && surface.ClientRectangle.Contains(e.Location))
            {
                strokes[^1].Add(e.Location); surface.Invalidate();
            }
        };
        surface.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.MidnightBlue, 2);
            foreach (var points in strokes.Where(s => s.Count > 1)) e.Graphics.DrawLines(pen, points.ToArray());
        };
        if (panel.ShowDialog() != DialogResult.OK || !strokes.Any(s => s.Count > 1)) return;
        using (var g = XGraphics.FromPdfPage(page))
        {
            double x = page.Width.Point / preview.Width, y = page.Height.Point / preview.Height;
            foreach (var points in strokes.Where(s => s.Count > 1))
                g.DrawLines(new XPen(XColors.MidnightBlue, 2 * x), points.Select(p => new XPoint(p.X * x, p.Y * y)).ToArray());
        }
        var result = Processing.Output(file, "ink", ".pdf", o => pdf.Save(o));
        files = [];
        ShowResults([TryLength(file)], [result]);
    }
}
