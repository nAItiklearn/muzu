namespace Muzu;

sealed partial class Launcher
{
    Form? shelf;
    internal static IEnumerable<string> CombineFiles(IEnumerable<string> existing, IEnumerable<string> added) =>
        existing.Concat(added).Where(Path.Exists).Distinct(StringComparer.OrdinalIgnoreCase);

    void Shelf()
    {
        if (shelf == null || shelf.IsDisposed)
        {
            var window = new Form { Text = "Muzu • File shelf", TopMost = true, AllowDrop = true, Icon = mark,
                StartPosition = FormStartPosition.CenterScreen, Size = new Size(490,300), BackColor = BackColor };
            shelf = window;
            var list = new ListBox { Dock = DockStyle.Fill, SelectionMode = SelectionMode.MultiExtended,
                Font = bold, HorizontalScrollbar = true, AccessibleName = "Held paths", AllowDrop = true };
            var add = new Button { Text = "Add files", Dock = DockStyle.Top, Height = 40 };
            var clear = new Button { Text = "Remove selected paths from shelf", Dock = DockStyle.Bottom, Height = 40 };
            window.Controls.AddRange([list, add, clear]);
            list.DragEnter += (_,e) => { if (e.Data?.GetDataPresent(DataFormats.FileDrop)==true) e.Effect = DragDropEffects.Copy; };
            list.DragDrop += (_,e) => { if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths) FillShelf(list, paths); };
            add.Click += (_,_) => {
                using var picker = new OpenFileDialog { Multiselect = true };
                if (picker.ShowDialog(window)==DialogResult.OK) FillShelf(list, picker.FileNames);
            };
            clear.Click += (_,_) => { foreach (var i in list.SelectedIndices.Cast<int>().Reverse().ToArray()) list.Items.RemoveAt(i); };
            Point? start = null;
            list.MouseDown += (_,e) => start = list.IndexFromPoint(e.Location)>=0 ? e.Location : null;
            list.MouseMove += (_,e) => {
                if (e.Button!=MouseButtons.Left || start is not Point origin || Math.Abs(e.X-origin.X)+Math.Abs(e.Y-origin.Y)<8) return;
                start = null;
                var paths = list.SelectedItems.Cast<string>().Where(Path.Exists).ToArray();
                if (paths.Length>0) list.DoDragDrop(new DataObject(DataFormats.FileDrop,paths),DragDropEffects.Copy);
            };
            window.Show();
        }
        FillShelf(shelf.Controls.OfType<ListBox>().Single(),files);
        files = [];
        shelf.Activate();
    }

    static void FillShelf(ListBox list, string[] paths)
    {
        var all = CombineFiles(list.Items.Cast<string>(),paths).ToArray();
        list.Items.Clear();
        list.Items.AddRange(all);
    }
}
