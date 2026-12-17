using System.ComponentModel;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace POE2Planner.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new PlannerForm());
    }
}

internal sealed class PlannerData
{
    public string Theme { get; set; } = "Dark";
    public string Accent { get; set; } = "#8B7CFF";
    public int WindowWidth { get; set; } = 1120;
    public int WindowHeight { get; set; } = 760;
    public BindingList<FarmPlan> Plans { get; set; } = new();
    public BindingList<TradeGoal> TradeGoals { get; set; } = new();
    public BindingList<SessionEntry> Sessions { get; set; } = new();
}

internal sealed class FarmPlan
{
    public string Name { get; set; } = "New plan";
    public string Activity { get; set; } = "Maps";
    public string TargetDrops { get; set; } = "";
    public int Minutes { get; set; } = 30;
    public int Priority { get; set; } = 1;
    public string RouteNotes { get; set; } = "";
}

internal sealed class TradeGoal
{
    public string Item { get; set; } = "";
    public string Category { get; set; } = "Currency";
    public string TargetCurrency { get; set; } = "";
    public string Estimate { get; set; } = "";
    public string PriceSource { get; set; } = "Manual";
    public DateTime CheckedOn { get; set; } = DateTime.Today;
    public string Notes { get; set; } = "";
}

internal sealed class SessionEntry
{
    public DateTime Date { get; set; } = DateTime.Today;
    public string Character { get; set; } = "";
    public string Plan { get; set; } = "";
    public string Duration { get; set; } = "";
    public string Results { get; set; } = "";
    public string Notes { get; set; } = "";
}

internal sealed class PlannerForm : Form
{
    private static readonly string DataPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "POE2Planner", "planner.json");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private PlannerData _data;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Padding = new Point(18, 6) };
    private readonly Label _status = new() { AutoSize = true, Text = "Ready" };
    private readonly Label _summary = new() { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly List<DataGridView> _grids = new();

    public PlannerForm()
    {
        _data = LoadData();
        Text = "POE2 Planner — Desktop Companion";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(860, 560);
        Size = new Size(Math.Clamp(_data.WindowWidth, 860, 1800), Math.Clamp(_data.WindowHeight, 560, 1200));
        KeyPreview = true;
        BuildUi();
        ApplyTheme();
        RefreshSummary();
        FormClosing += (_, _) => SaveData();
        KeyDown += HandleHotkey;
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        Controls.Add(root);

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = new Label { Text = "POE2 Planner", Font = new Font("Segoe UI", 19, FontStyle.Bold), AutoSize = true, Anchor = AnchorStyles.Left };
        var headerActions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        headerActions.Controls.Add(MakeButton("Save", (_, _) => SaveData()));
        headerActions.Controls.Add(MakeButton("Export", (_, _) => ExportData()));
        headerActions.Controls.Add(MakeButton("Appearance", (_, _) => ShowAppearance()));
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(headerActions, 1, 0);
        root.Controls.Add(header, 0, 0);

        var dashboard = new TabPage("Overview");
        var dashLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(20) };
        dashLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        dashLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        dashLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var welcome = new Label
        {
            Text = "Plan your next session. Track goals and notes in one place.",
            Font = new Font("Segoe UI", 15, FontStyle.Regular), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
        };
        dashLayout.Controls.Add(welcome, 0, 0);
        dashLayout.Controls.Add(_summary, 0, 1);
        var notice = new Label
        {
            Text = "Manual companion only — no game attachment, memory reading, input automation, or live price feed. " +
                   "Enter your own observations and verify market estimates before trading.\r\n\r\n" +
                   "Shortcuts: Ctrl+S save · Ctrl+1 overview · Ctrl+2 farm plans · Ctrl+3 trade goals · Ctrl+4 session log",
            AutoSize = false, Dock = DockStyle.Fill, Padding = new Padding(18), TextAlign = ContentAlignment.MiddleLeft
        };
        dashLayout.Controls.Add(notice, 0, 2);
        dashboard.Controls.Add(dashLayout);
        _tabs.TabPages.Add(dashboard);

        _tabs.TabPages.Add(CreateGridPage("Farm plans", _data.Plans, [
            (nameof(FarmPlan.Name), "Plan", 150), (nameof(FarmPlan.Activity), "Activity", 120),
            (nameof(FarmPlan.TargetDrops), "Target drops", 170), (nameof(FarmPlan.Minutes), "Minutes", 80),
            (nameof(FarmPlan.Priority), "Priority", 80), (nameof(FarmPlan.RouteNotes), "Route / checklist notes", 320)
        ], () => _data.Plans.Add(new FarmPlan())));

        _tabs.TabPages.Add(CreateGridPage("Trade goals", _data.TradeGoals, [
            (nameof(TradeGoal.Item), "Item", 180), (nameof(TradeGoal.Category), "Category", 110),
            (nameof(TradeGoal.TargetCurrency), "Target currency", 120), (nameof(TradeGoal.Estimate), "Your estimate", 110),
            (nameof(TradeGoal.PriceSource), "Source", 100), (nameof(TradeGoal.CheckedOn), "Checked", 110),
            (nameof(TradeGoal.Notes), "Notes", 300)
        ], () => _data.TradeGoals.Add(new TradeGoal())));

        _tabs.TabPages.Add(CreateGridPage("Session log", _data.Sessions, [
            (nameof(SessionEntry.Date), "Date", 110), (nameof(SessionEntry.Character), "Character", 140),
            (nameof(SessionEntry.Plan), "Plan", 140), (nameof(SessionEntry.Duration), "Duration", 100),
            (nameof(SessionEntry.Results), "Results", 220), (nameof(SessionEntry.Notes), "Notes", 300)
        ], () => _data.Sessions.Add(new SessionEntry())));

        root.Controls.Add(_tabs, 0, 1);
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(new Label { Text = "Local data is stored in %LOCALAPPDATA%\\POE2Planner\\planner.json", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        footer.Controls.Add(_status, 1, 0);
        root.Controls.Add(footer, 0, 2);
    }

    private TabPage CreateGridPage<T>(string title, BindingList<T> rows, (string Property, string Header, int Width)[] columns, Action add) where T : class
    {
        var page = new TabPage(title);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            DataSource = rows,
            ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText
        };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        actions.Controls.Add(MakeButton("Add row", (_, _) => { add(); MarkDirty(); }));
        actions.Controls.Add(MakeButton("Remove selected", (_, _) =>
        {
            if (grid.CurrentRow?.DataBoundItem is T item) rows.Remove(item);
            MarkDirty();
        }));
        var search = new TextBox { Width = 220, PlaceholderText = "Filter this list…", Margin = new Padding(8, 7, 4, 4) };
        search.TextChanged += (_, _) =>
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (!row.IsNewRow)
                    row.Visible = string.IsNullOrWhiteSpace(search.Text) || row.Cells.Cast<DataGridViewCell>()
                        .Any(cell => cell.FormattedValue?.ToString()?.Contains(search.Text, StringComparison.OrdinalIgnoreCase) == true);
            }
        };
        actions.Controls.Add(search);
        foreach (var (property, header, width) in columns)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                HeaderText = header,
                Width = width,
                MinimumWidth = 70,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }
        grid.CellEndEdit += (_, _) => MarkDirty();
        grid.RowsRemoved += (_, _) => { MarkDirty(); RefreshSummary(); };
        grid.DataError += (_, e) => { e.ThrowException = false; _status.Text = "Invalid value — please correct the cell."; };
        _grids.Add(grid);
        actions.Controls.Add(MakeButton("Duplicate", (_, _) =>
        {
            if (grid.CurrentRow?.DataBoundItem is T item)
            {
                var clone = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(item, JsonOptions), JsonOptions);
                if (clone is not null) rows.Add(clone);
                MarkDirty();
            }
        }));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        page.Controls.Add(layout);
        rows.ListChanged += (_, _) => { MarkDirty(); RefreshSummary(); };
        return page;
    }

    private static Button MakeButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(92, 32), Margin = new Padding(4) };
        button.Click += handler;
        return button;
    }

    private void ShowAppearance()
    {
        using var dialog = new Form
        {
            Text = "Appearance", StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
            ClientSize = new Size(360, 170)
        };
        var themeLabel = new Label { Text = "Theme", Left = 18, Top = 24, AutoSize = true };
        var theme = new ComboBox { Left = 130, Top = 18, Width = 195, DropDownStyle = ComboBoxStyle.DropDownList };
        theme.Items.AddRange(["Dark", "Light"]);
        theme.SelectedItem = _data.Theme;
        var colorLabel = new Label { Text = "Accent color", Left = 18, Top = 70, AutoSize = true };
        var selectedAccent = _data.Accent;
        var colorButton = MakeButton(_data.Accent, (_, _) => { });
        colorButton.Click += (_, _) =>
        {
            using var picker = new ColorDialog { FullOpen = true, Color = ParseColor(selectedAccent) };
            if (picker.ShowDialog(dialog) == DialogResult.OK)
            {
                selectedAccent = ToHex(picker.Color);
                colorButton.Text = selectedAccent;
            }
        };
        colorButton.Left = 130; colorButton.Top = 60; colorButton.Width = 195;
        var ok = MakeButton("Apply", (_, _) => { _data.Theme = (string?)theme.SelectedItem ?? "Dark"; _data.Accent = selectedAccent; ApplyTheme(); MarkDirty(); dialog.Close(); });
        ok.Left = 230; ok.Top = 112;
        dialog.Controls.AddRange([themeLabel, theme, colorLabel, colorButton, ok]);
        if (_data.Theme == "Dark") { dialog.BackColor = Color.FromArgb(30, 32, 38); dialog.ForeColor = Color.WhiteSmoke; }
        dialog.ShowDialog(this);
    }

    private void ApplyTheme()
    {
        var dark = string.Equals(_data.Theme, "Dark", StringComparison.OrdinalIgnoreCase);
        var background = dark ? Color.FromArgb(27, 29, 35) : Color.FromArgb(246, 247, 250);
        var surface = dark ? Color.FromArgb(38, 41, 49) : Color.White;
        var foreground = dark ? Color.FromArgb(232, 234, 240) : Color.FromArgb(32, 34, 40);
        var accent = ParseColor(_data.Accent);
        BackColor = background;
        ForeColor = foreground;
        StyleControls(this, background, surface, foreground, accent);
        foreach (var grid in _grids)
        {
            grid.BackgroundColor = surface;
            grid.DefaultCellStyle.BackColor = surface;
            grid.DefaultCellStyle.ForeColor = foreground;
            grid.DefaultCellStyle.SelectionBackColor = accent;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.BackColor = dark ? Color.FromArgb(49, 52, 62) : Color.FromArgb(230, 232, 238);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = foreground;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = dark ? Color.FromArgb(57, 60, 70) : Color.FromArgb(220, 222, 228);
        }
    }

    private static void StyleControls(Control parent, Color background, Color surface, Color foreground, Color accent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is DataGridView) continue;
            control.BackColor = control is Button ? accent : control is TabPage ? background : surface;
            control.ForeColor = control is Button ? Color.White : foreground;
            if (control is Button button) { button.FlatStyle = FlatStyle.Flat; button.FlatAppearance.BorderSize = 0; }
            StyleControls(control, background, surface, foreground, accent);
        }
    }

    private void HandleHotkey(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.S) { SaveData(); e.SuppressKeyPress = true; }
        else if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D4)
        {
            _tabs.SelectedIndex = (int)e.KeyCode - (int)Keys.D1;
            e.SuppressKeyPress = true;
        }
    }

    private void MarkDirty()
    {
        _status.Text = "Unsaved changes";
    }

    private void RefreshSummary()
    {
        if (_data is null) return;
        _summary.Text = $"Farm plans: {_data.Plans.Count}     Trade goals: {_data.TradeGoals.Count}     Session entries: {_data.Sessions.Count}";
    }

    private PlannerData LoadData()
    {
        try
        {
            if (File.Exists(DataPath))
            {
                var loaded = JsonSerializer.Deserialize<PlannerData>(File.ReadAllText(DataPath), JsonOptions);
                if (loaded is not null)
                {
                    loaded.Plans ??= new BindingList<FarmPlan>();
                    loaded.TradeGoals ??= new BindingList<TradeGoal>();
                    loaded.Sessions ??= new BindingList<SessionEntry>();
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Could not load planner data. A fresh plan will be opened.\r\n\r\n{ex.Message}", "Planner data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        return new PlannerData();
    }

    private void SaveData()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DataPath)!);
            _data.WindowWidth = Width;
            _data.WindowHeight = Height;
            var temp = DataPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_data, JsonOptions));
            File.Move(temp, DataPath, true);
            _status.Text = $"Saved {DateTime.Now:t}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _status.Text = "Save failed";
            MessageBox.Show($"Could not save planner data.\r\n\r\n{ex.Message}", "Planner data", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportData()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export planner data",
            Filter = "Planner JSON (*.json)|*.json",
            FileName = $"poe2-planner-{DateTime.Today:yyyy-MM-dd}.json",
            AddExtension = true,
            DefaultExt = "json"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(_data, JsonOptions));
            _status.Text = "Exported planner backup";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Could not export planner data.\r\n\r\n{ex.Message}", "Planner export", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Color ParseColor(string value)
    {
        try { return ColorTranslator.FromHtml(value); }
        catch { return Color.MediumPurple; }
    }

    private static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}
