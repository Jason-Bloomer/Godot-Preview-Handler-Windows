using GodotPreviewHandler;

namespace GodotPreviewTester;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var form = new Form
        {
            Text = "Godot Preview Handler — Standalone Tester (Drag & Drop .tscn / .tres)",
            Size = new Size(920, 680),
            StartPosition = FormStartPosition.CenterScreen,
            AllowDrop = true
        };

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 38,
            BackColor = Color.FromArgb(20, 22, 26),
            Padding = new Padding(8, 6, 8, 6)
        };

        var openBtn = new Button
        {
            Text = "Open .tscn / .tres...",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(71, 140, 191),
            Location = new Point(8, 6)
        };

        var themeBtn = new Button
        {
            Text = "Toggle Light / Dark",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(55, 62, 74),
            Location = new Point(155, 6)
        };

        var pathLabel = new Label
        {
            Text = "Drag & drop any .tscn or .tres file here, or click Open.",
            ForeColor = Color.LightGray,
            AutoSize = true,
            Location = new Point(305, 11)
        };

        topBar.Controls.AddRange(new Control[] { openBtn, themeBtn, pathLabel });

        var preview = new GodotPreviewControl { Dock = DockStyle.Fill };
        bool isDark = true;

        void LoadFile(string filePath)
        {
            if (!File.Exists(filePath)) return;
            string content = File.ReadAllText(filePath);
            var doc = GodotTextParser.Parse(content, Path.GetFileName(filePath));
            preview.LoadDocument(doc);
            pathLabel.Text = filePath;
        }

        openBtn.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog
            {
                Filter = "Godot Scene & Resource (*.tscn;*.tres)|*.tscn;*.tres|All Files (*.*)|*.*"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                LoadFile(dlg.FileName);
        };

        themeBtn.Click += (_, _) =>
        {
            isDark = !isDark;
            preview.ApplyTheme(isDark);
        };

        form.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        };

        form.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                LoadFile(files[0]);
        };

        form.Controls.Add(preview);
        form.Controls.Add(topBar);

        if (args.Length > 0 && File.Exists(args[0]))
            LoadFile(args[0]);
        else
            preview.ShowError("Drop a Godot .tscn or .tres file onto this window to test the Preview Handler UI.");

        Application.Run(form);
    }
}
