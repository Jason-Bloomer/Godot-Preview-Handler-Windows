using System.Drawing;
using System.Windows.Forms;

namespace GodotPreviewHandler;

public sealed class GodotPreviewControl : UserControl
{
    private GodotDocument? _document;
    private bool _darkMode = true;

    // Theme Palette
    private Color _bgPrimary;
    private Color _bgSecondary;
    private Color _bgPanel;
    private Color _fgPrimary;
    private Color _fgMuted;
    private Color _accentBlue;
    private Color _accentTeal;
    private Color _accentGold;
    private Color _borderColor;

    // Header Controls
    private readonly Panel _headerPanel;
    private readonly Label _badgeLabel;
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;
    private readonly Label _statsLabel;

    // Search / Toolbar
    private readonly Panel _toolbarPanel;
    private readonly TextBox _searchBox;
    private readonly Button _expandAllBtn;
    private readonly Button _collapseAllBtn;
    private readonly Label _helpHintLabel;

    // Main Tabs
    private readonly TabControl _tabControl;

    // Tab 1: Hierarchy & Inspector
    private readonly SplitContainer _hierarchySplit;
    private readonly TreeView _nodeTree;
    private readonly Panel _inspectorContainer;
    private readonly Label _inspectorHeaderLabel;
    private readonly Label _attachedScriptBanner;
    private readonly DataGridView _propertyGrid;

    // Tab 2: Scripts & External Resources
    private readonly DataGridView _extResourceGrid;

    // Tab 3: Sub-Resources
    private readonly SplitContainer _subResourceSplit;
    private readonly ListBox _subResourceList;
    private readonly DataGridView _subResourcePropGrid;

    // Tab 4: Signals
    private readonly DataGridView _signalsGrid;

    // Tab 5: Raw Source
    private readonly TextBox _rawTextBox;

    // Error / Empty Banner
    private readonly Label _statusOverlayLabel;

    private readonly ToolTip _toolTip;

    public GodotPreviewControl()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        Font = new Font("Segoe UI", 9f);
        _toolTip = new ToolTip { AutoPopDelay = 8000, InitialDelay = 300, ReshowDelay = 200 };

        // --- Header ---
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(12, 10, 12, 8)
        };

        _badgeLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Padding = new Padding(7, 3, 7, 3),
            Location = new Point(12, 10),
            ForeColor = Color.White
        };

        _titleLabel = new Label
        {
            AutoSize = false,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Location = new Point(120, 8),
            Height = 26,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            AutoEllipsis = true
        };

        _subtitleLabel = new Label
        {
            AutoSize = false,
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(12, 38),
            Height = 18,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            AutoEllipsis = true
        };

        _statsLabel = new Label
        {
            AutoSize = false,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Location = new Point(12, 56),
            Height = 18,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            AutoEllipsis = true
        };

        _headerPanel.Controls.AddRange(new Control[] { _badgeLabel, _titleLabel, _subtitleLabel, _statsLabel });

        // --- Toolbar ---
        _toolbarPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(10, 5, 10, 5)
        };

        _searchBox = new TextBox
        {
            PlaceholderText = "Filter nodes, scripts, or resources...",
            Width = 220,
            Location = new Point(10, 6),
            BorderStyle = BorderStyle.FixedSingle
        };
        _searchBox.TextChanged += (_, _) => ApplyFilter();

        _expandAllBtn = new Button
        {
            Text = "Expand All",
            FlatStyle = FlatStyle.Flat,
            Size = new Size(80, 24),
            Location = new Point(238, 5),
            Cursor = Cursors.Hand
        };
        _expandAllBtn.Click += (_, _) => _nodeTree.ExpandAll();

        _collapseAllBtn = new Button
        {
            Text = "Collapse All",
            FlatStyle = FlatStyle.Flat,
            Size = new Size(86, 24),
            Location = new Point(324, 5),
            Cursor = Cursors.Hand
        };
        _collapseAllBtn.Click += (_, _) => _nodeTree.CollapseAll();

        _helpHintLabel = new Label
        {
            Text = "Click any node to inspect its script & property overrides",
            AutoSize = true,
            Location = new Point(420, 9),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic)
        };

        _toolbarPanel.Controls.AddRange(new Control[] { _searchBox, _expandAllBtn, _collapseAllBtn, _helpHintLabel });

        // --- Tab Control ---
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(10, 4)
        };

        // Tab 1: Hierarchy & Inspector
        var tabHierarchy = new TabPage("Scene Tree & Inspector");
        _hierarchySplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 5,
            Panel1MinSize = 110,
            Panel2MinSize = 110
        };

        _nodeTree = new TreeView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            FullRowSelect = true,
            HideSelection = false,
            ShowLines = true,
            ShowPlusMinus = true,
            ShowRootLines = true,
            Indent = 18,
            ItemHeight = 22
        };
        _nodeTree.AfterSelect += OnTreeNodeSelected;

        _inspectorContainer = new Panel { Dock = DockStyle.Fill };

        _inspectorHeaderLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 8, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "Inspector — Select a node above to view overridden properties"
        };

        _attachedScriptBanner = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 8, 0),
            Font = new Font("Consolas", 8.5f, FontStyle.Bold),
            Visible = false
        };

        _propertyGrid = CreateReadOnlyGrid();
        _propertyGrid.Columns.Add("Property", "Property");
        _propertyGrid.Columns.Add("Value", "Override Value");
        _propertyGrid.Columns.Add("Resolved", "Resolved Reference");
        _propertyGrid.Columns[0].FillWeight = 30;
        _propertyGrid.Columns[1].FillWeight = 40;
        _propertyGrid.Columns[2].FillWeight = 30;

        _inspectorContainer.Controls.Add(_propertyGrid);
        _inspectorContainer.Controls.Add(_attachedScriptBanner);
        _inspectorContainer.Controls.Add(_inspectorHeaderLabel);

        _hierarchySplit.Panel1.Controls.Add(_nodeTree);
        _hierarchySplit.Panel2.Controls.Add(_inspectorContainer);
        tabHierarchy.Controls.Add(_hierarchySplit);

        // Tab 2: Scripts & External Resources
        var tabExtResources = new TabPage("Scripts & Resources");
        _extResourceGrid = CreateReadOnlyGrid();
        _extResourceGrid.Columns.Add("Id", "ID");
        _extResourceGrid.Columns.Add("Type", "Type");
        _extResourceGrid.Columns.Add("Path", "Resource Path (res://)");
        _extResourceGrid.Columns.Add("Uid", "UID");
        _extResourceGrid.Columns[0].FillWeight = 14;
        _extResourceGrid.Columns[1].FillWeight = 20;
        _extResourceGrid.Columns[2].FillWeight = 46;
        _extResourceGrid.Columns[3].FillWeight = 20;
        tabExtResources.Controls.Add(_extResourceGrid);

        // Tab 3: Sub-Resources
        var tabSubResources = new TabPage("Sub-Resources");
        _subResourceSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 5,
            Panel1MinSize = 80,
            Panel2MinSize = 80
        };

        _subResourceList = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            ItemHeight = 22
        };
        _subResourceList.SelectedIndexChanged += OnSubResourceSelected;

        _subResourcePropGrid = CreateReadOnlyGrid();
        _subResourcePropGrid.Columns.Add("Property", "Property");
        _subResourcePropGrid.Columns.Add("Value", "Value");
        _subResourcePropGrid.Columns.Add("Resolved", "Resolved Reference");
        _subResourcePropGrid.Columns[0].FillWeight = 30;
        _subResourcePropGrid.Columns[1].FillWeight = 45;
        _subResourcePropGrid.Columns[2].FillWeight = 25;

        _subResourceSplit.Panel1.Controls.Add(_subResourceList);
        _subResourceSplit.Panel2.Controls.Add(_subResourcePropGrid);
        tabSubResources.Controls.Add(_subResourceSplit);

        // Tab 4: Signals
        var tabSignals = new TabPage("Signals");
        _signalsGrid = CreateReadOnlyGrid();
        _signalsGrid.Columns.Add("Signal", "Signal");
        _signalsGrid.Columns.Add("From", "From Node");
        _signalsGrid.Columns.Add("To", "Target Node");
        _signalsGrid.Columns.Add("Method", "Handler Method");
        tabSignals.Controls.Add(_signalsGrid);

        // Tab 5: Raw Source
        var tabRaw = new TabPage("Raw Text");
        _rawTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 9f)
        };
        tabRaw.Controls.Add(_rawTextBox);

        _tabControl.TabPages.AddRange(new[] { tabHierarchy, tabExtResources, tabSubResources, tabSignals, tabRaw });

        // Status / Error Overlay
        _statusOverlayLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10f),
            Visible = false,
            Padding = new Padding(24)
        };

        Controls.Add(_tabControl);
        Controls.Add(_toolbarPanel);
        Controls.Add(_headerPanel);
        Controls.Add(_statusOverlayLabel);
        _statusOverlayLabel.BringToFront();

        // Tooltips for beginners
        _toolTip.SetToolTip(_searchBox, "Filter nodes by name, type, or attached script path.");
        _toolTip.SetToolTip(_expandAllBtn, "Expand every branch of the Scene Tree.");
        _toolTip.SetToolTip(_collapseAllBtn, "Collapse all nodes in the Scene Tree.");

        ApplyTheme(darkMode: true);

        Resize += (_, _) => LayoutHeaderTitle();
    }

    private static DataGridView CreateReadOnlyGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 28,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        };
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        return grid;
    }

    public void ApplyExplorerBackground(Color bgColor)
    {
        double luminance = (0.299 * bgColor.R + 0.587 * bgColor.G + 0.114 * bgColor.B) / 255.0;
        ApplyTheme(darkMode: luminance < 0.5);
    }

    public void ApplyTheme(bool darkMode)
    {
        _darkMode = darkMode;
        if (darkMode)
        {
            _bgPrimary = Color.FromArgb(30, 33, 39);
            _bgSecondary = Color.FromArgb(38, 42, 50);
            _bgPanel = Color.FromArgb(24, 27, 32);
            _fgPrimary = Color.FromArgb(230, 234, 240);
            _fgMuted = Color.FromArgb(154, 165, 180);
            _accentBlue = Color.FromArgb(71, 140, 191);
            _accentTeal = Color.FromArgb(52, 168, 138);
            _accentGold = Color.FromArgb(228, 182, 86);
            _borderColor = Color.FromArgb(55, 62, 74);
        }
        else
        {
            _bgPrimary = Color.FromArgb(248, 249, 251);
            _bgSecondary = Color.FromArgb(236, 239, 244);
            _bgPanel = Color.White;
            _fgPrimary = Color.FromArgb(32, 36, 42);
            _fgMuted = Color.FromArgb(95, 105, 120);
            _accentBlue = Color.FromArgb(54, 118, 170);
            _accentTeal = Color.FromArgb(36, 138, 112);
            _accentGold = Color.FromArgb(168, 116, 12);
            _borderColor = Color.FromArgb(210, 216, 224);
        }

        BackColor = _bgPrimary;
        ForeColor = _fgPrimary;

        _headerPanel.BackColor = _bgSecondary;
        _titleLabel.ForeColor = _fgPrimary;
        _subtitleLabel.ForeColor = _fgMuted;
        _statsLabel.ForeColor = _accentBlue;

        _toolbarPanel.BackColor = _bgPrimary;
        _searchBox.BackColor = _bgPanel;
        _searchBox.ForeColor = _fgPrimary;
        _helpHintLabel.ForeColor = _fgMuted;

        StyleButton(_expandAllBtn);
        StyleButton(_collapseAllBtn);

        _nodeTree.BackColor = _bgPanel;
        _nodeTree.ForeColor = _fgPrimary;
        _nodeTree.LineColor = _borderColor;

        _inspectorContainer.BackColor = _bgPrimary;
        _inspectorHeaderLabel.BackColor = _bgSecondary;
        _inspectorHeaderLabel.ForeColor = _fgPrimary;

        _attachedScriptBanner.BackColor = darkMode ? Color.FromArgb(46, 44, 30) : Color.FromArgb(255, 248, 220);
        _attachedScriptBanner.ForeColor = _accentGold;

        StyleGrid(_propertyGrid);
        StyleGrid(_extResourceGrid);
        StyleGrid(_subResourcePropGrid);
        StyleGrid(_signalsGrid);

        _subResourceList.BackColor = _bgPanel;
        _subResourceList.ForeColor = _fgPrimary;

        _rawTextBox.BackColor = _bgPanel;
        _rawTextBox.ForeColor = _fgPrimary;

        _statusOverlayLabel.BackColor = _bgPrimary;
        _statusOverlayLabel.ForeColor = _fgMuted;
    }

    private void StyleButton(Button btn)
    {
        btn.BackColor = _bgSecondary;
        btn.ForeColor = _fgPrimary;
        btn.FlatAppearance.BorderColor = _borderColor;
        btn.FlatAppearance.BorderSize = 1;
    }

    private void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = _bgPanel;
        grid.GridColor = _borderColor;
        grid.DefaultCellStyle.BackColor = _bgPanel;
        grid.DefaultCellStyle.ForeColor = _fgPrimary;
        grid.DefaultCellStyle.SelectionBackColor = _accentBlue;
        grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.AlternatingRowsDefaultCellStyle.BackColor = _darkMode
            ? Color.FromArgb(29, 32, 38)
            : Color.FromArgb(245, 247, 250);
        grid.ColumnHeadersDefaultCellStyle.BackColor = _bgSecondary;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = _fgPrimary;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
    }

    private void LayoutHeaderTitle()
    {
        int left = _badgeLabel.Right + 10;
        _titleLabel.Left = left;
        _titleLabel.Width = Math.Max(60, _headerPanel.ClientSize.Width - left - 12);
        _subtitleLabel.Width = Math.Max(60, _headerPanel.ClientSize.Width - 24);
        _statsLabel.Width = Math.Max(60, _headerPanel.ClientSize.Width - 24);
    }

    public void ShowError(string message)
    {
        _statusOverlayLabel.Text = message;
        _statusOverlayLabel.Visible = true;
    }

    public void LoadDocument(GodotDocument doc)
    {
        _document = doc;
        _statusOverlayLabel.Visible = false;

        bool isScene = doc.Kind == GodotFileKind.Scene;
        _badgeLabel.Text = isScene ? "SCENE (.tscn)" : "RESOURCE (.tres)";
        _badgeLabel.BackColor = isScene ? _accentBlue : _accentTeal;

        string primaryName = isScene
            ? (doc.RootNodes.FirstOrDefault()?.Name ?? Path.GetFileNameWithoutExtension(doc.FileName))
            : (!string.IsNullOrEmpty(doc.ScriptClass)
                ? $"{doc.ScriptClass} ({doc.HeaderResourceType})"
                : (!string.IsNullOrEmpty(doc.HeaderResourceType) ? doc.HeaderResourceType : Path.GetFileName(doc.FileName)));

        _titleLabel.Text = string.IsNullOrWhiteSpace(primaryName) ? "Godot File" : primaryName;

        string uidPart = string.IsNullOrEmpty(doc.Uid) ? "" : $"  |  {doc.Uid}";
        _subtitleLabel.Text = $"{doc.GodotEngineVersionLabel}{uidPart}";

        _statsLabel.Text = isScene
            ? $"Nodes: {doc.AllNodes.Count}   •   Scripts: {doc.ScriptCount}   •   Ext Resources: {doc.ExternalResources.Count}   •   Sub-Resources: {doc.SubResources.Count}   •   Signals: {doc.Connections.Count}"
            : $"Properties: {doc.RootResourceProperties.Count}   •   Scripts: {doc.ScriptCount}   •   Ext Resources: {doc.ExternalResources.Count}   •   Sub-Resources: {doc.SubResources.Count}";

        LayoutHeaderTitle();

        _tabControl.TabPages[0].Text = isScene ? $"Scene Tree ({doc.AllNodes.Count})" : "Resource Inspector";
        _tabControl.TabPages[1].Text = $"Scripts & Resources ({doc.ExternalResources.Count})";
        _tabControl.TabPages[2].Text = $"Sub-Resources ({doc.SubResources.Count})";
        _tabControl.TabPages[3].Text = $"Signals ({doc.Connections.Count})";

        PopulateHierarchy(filter: string.Empty);
        PopulateExternalResources(filter: string.Empty);

        _subResourceList.Items.Clear();
        _subResourcePropGrid.Rows.Clear();
        foreach (var sub in doc.SubResources)
        {
            _subResourceList.Items.Add($"[{sub.Type}]  {sub.Id}  ({sub.Properties.Count} properties)");
        }
        if (_subResourceList.Items.Count > 0)
            _subResourceList.SelectedIndex = 0;

        _signalsGrid.Rows.Clear();
        foreach (var conn in doc.Connections)
        {
            _signalsGrid.Rows.Add(conn.Signal, conn.From, conn.To, conn.Method);
        }

        _rawTextBox.Text = doc.RawPreviewText;
    }

    private void ApplyFilter()
    {
        if (_document == null) return;
        string filter = _searchBox.Text.Trim();
        PopulateHierarchy(filter);
        PopulateExternalResources(filter);
    }

    private void PopulateHierarchy(string filter)
    {
        if (_document == null) return;

        _nodeTree.BeginUpdate();
        _nodeTree.Nodes.Clear();
        _propertyGrid.Rows.Clear();
        _attachedScriptBanner.Visible = false;

        if (_document.Kind == GodotFileKind.Scene)
        {
            foreach (var root in _document.RootNodes)
            {
                var treeNode = BuildTreeNode(root, filter);
                if (treeNode != null)
                    _nodeTree.Nodes.Add(treeNode);
            }
            _nodeTree.ExpandAll();
        }
        else
        {
            string resTitle = string.IsNullOrEmpty(_document.HeaderResourceType)
                ? "Root Resource"
                : $"[Resource] {_document.HeaderResourceType}";

            var rootTreeNode = new TreeNode(resTitle) { Tag = _document };
            foreach (var sub in _document.SubResources)
            {
                if (string.IsNullOrEmpty(filter) ||
                    sub.Type.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                    sub.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    rootTreeNode.Nodes.Add(new TreeNode($"[SubResource] {sub.Type} ({sub.Id})") { Tag = sub });
                }
            }
            _nodeTree.Nodes.Add(rootTreeNode);
            rootTreeNode.Expand();
        }

        _nodeTree.EndUpdate();

        if (_nodeTree.Nodes.Count > 0)
            _nodeTree.SelectedNode = _nodeTree.Nodes[0];
    }

    private TreeNode? BuildTreeNode(GodotNode node, string filter)
    {
        bool selfMatches = string.IsNullOrEmpty(filter)
            || node.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || node.DisplayType.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || node.AttachedScriptPath.Contains(filter, StringComparison.OrdinalIgnoreCase);

        var childTreeNodes = new List<TreeNode>();
        foreach (var child in node.Children)
        {
            var childTv = BuildTreeNode(child, filter);
            if (childTv != null)
                childTreeNodes.Add(childTv);
        }

        if (!selfMatches && childTreeNodes.Count == 0)
            return null;

        string tagPrefix = GetNodeCategoryTag(node);
        string scriptSuffix = string.IsNullOrEmpty(node.AttachedScriptPath)
            ? ""
            : $"  [Script: {Path.GetFileName(node.AttachedScriptPath)}]";
        string uniqueSuffix = node.UniqueNameInOwner ? "  %" : "";
        string groupsSuffix = node.Groups.Count > 0 ? $"  [groups: {string.Join(", ", node.Groups)}]" : "";

        string label = $"{tagPrefix} {node.Name} ({node.DisplayType}){uniqueSuffix}{scriptSuffix}{groupsSuffix}";
        var tvNode = new TreeNode(label)
        {
            Tag = node,
            ForeColor = !string.IsNullOrEmpty(node.AttachedScriptPath) ? _accentGold : _fgPrimary
        };

        foreach (var c in childTreeNodes)
            tvNode.Nodes.Add(c);

        return tvNode;
    }

    private static string GetNodeCategoryTag(GodotNode node)
    {
        if (!string.IsNullOrEmpty(node.InstanceScenePath) || !string.IsNullOrEmpty(node.InstanceRef))
            return "[Scene]";
        string t = node.Type;
        if (t.EndsWith("3D", StringComparison.Ordinal) || t.Contains("Mesh") || t.Contains("Light3D"))
            return "[3D]";
        if (t.EndsWith("2D", StringComparison.Ordinal) || t.Contains("Sprite") || t.Contains("TileMap"))
            return "[2D]";
        if (t.Contains("Control") || t.Contains("Button") || t.Contains("Label") || t.Contains("Container") || t.Contains("Panel"))
            return "[UI]";
        if (t.Contains("Audio"))
            return "[Audio]";
        if (t.Contains("Animation") || t.Contains("Timer"))
            return "[Anim]";
        return "[Node]";
    }

    private void OnTreeNodeSelected(object? sender, TreeViewEventArgs e)
    {
        _propertyGrid.Rows.Clear();
        _attachedScriptBanner.Visible = false;

        if (e.Node?.Tag is GodotNode gNode)
        {
            string extra = !string.IsNullOrEmpty(gNode.InstanceScenePath)
                ? $"  —  Instance of {gNode.InstanceScenePath}"
                : "";
            _inspectorHeaderLabel.Text = $"Inspector: {gNode.Name} ({gNode.DisplayType}){extra}   [{gNode.Properties.Count} overrides]";

            if (!string.IsNullOrEmpty(gNode.AttachedScriptPath))
            {
                _attachedScriptBanner.Text = $"Attached Script: {gNode.AttachedScriptPath}";
                _attachedScriptBanner.Visible = true;
            }

            foreach (var prop in gNode.Properties)
                _propertyGrid.Rows.Add(prop.Name, prop.Value, prop.ResolvedNote);
        }
        else if (e.Node?.Tag is GodotDocument doc)
        {
            _inspectorHeaderLabel.Text = $"Root Resource Properties ({doc.HeaderResourceType})   [{doc.RootResourceProperties.Count} properties]";
            var scriptProp = doc.RootResourceProperties.FirstOrDefault(p => p.Name == "script");
            if (scriptProp != null && !string.IsNullOrEmpty(scriptProp.ResolvedNote))
            {
                _attachedScriptBanner.Text = $"Resource Script: {scriptProp.ResolvedNote}";
                _attachedScriptBanner.Visible = true;
            }

            foreach (var prop in doc.RootResourceProperties)
                _propertyGrid.Rows.Add(prop.Name, prop.Value, prop.ResolvedNote);
        }
        else if (e.Node?.Tag is GodotSubResource sub)
        {
            _inspectorHeaderLabel.Text = $"Sub-Resource: {sub.Type} ({sub.Id})   [{sub.Properties.Count} properties]";
            foreach (var prop in sub.Properties)
                _propertyGrid.Rows.Add(prop.Name, prop.Value, prop.ResolvedNote);
        }
    }

    private void PopulateExternalResources(string filter)
    {
        if (_document == null) return;
        _extResourceGrid.Rows.Clear();

        foreach (var ext in _document.ExternalResources)
        {
            if (!string.IsNullOrEmpty(filter) &&
                !ext.Path.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !ext.Type.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !ext.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int rowIdx = _extResourceGrid.Rows.Add(ext.Id, ext.Type, ext.Path, ext.Uid);
            if (ext.Type.Equals("Script", StringComparison.OrdinalIgnoreCase))
            {
                _extResourceGrid.Rows[rowIdx].DefaultCellStyle.ForeColor = _accentGold;
            }
        }
    }

    private void OnSubResourceSelected(object? sender, EventArgs e)
    {
        _subResourcePropGrid.Rows.Clear();
        if (_document == null) return;
        int idx = _subResourceList.SelectedIndex;
        if (idx < 0 || idx >= _document.SubResources.Count) return;

        var sub = _document.SubResources[idx];
        foreach (var prop in sub.Properties)
            _subResourcePropGrid.Rows.Add(prop.Name, prop.Value, prop.ResolvedNote);
    }
}
