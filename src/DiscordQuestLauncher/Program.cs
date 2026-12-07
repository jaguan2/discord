using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace DiscordQuestLauncher
{
    internal sealed class ThemePalette
    {
        public static readonly string[] Names = { "Light", "Ash", "Dark", "Onyx" };
        public static ThemePalette Current = ForName("Dark");
        public string Name;
        public Color Page, Surface, Input, Text, Muted, Border, Hover, Selection;
        public Color Accent = Color.FromArgb(88, 101, 242);
        public Color AccentHover = Color.FromArgb(71, 82, 196);
        private static Color Hex(int value) { return Color.FromArgb((value >> 16) & 255, (value >> 8) & 255, value & 255); }
        public static ThemePalette ForName(string name)
        {
            switch (name)
            {
                case "Light": return Create(name, 0xEAEBEF, 0xFFFFFF, 0xF2F3F5, 0x232428, 0x535862, 0xCDD0D7, 0xDFE1E7, 0xDCE0FF);
                case "Ash": return Create(name, 0x232428, 0x313338, 0x1E1F22, 0xF2F3F5, 0xB5BAC1, 0x45474F, 0x404249, 0x414777);
                case "Onyx": return Create(name, 0x070709, 0x121214, 0x09090B, 0xF2F3F5, 0xADB0BA, 0x303035, 0x26262C, 0x30365E);
                default: return Create("Dark", 0x17171C, 0x242429, 0x1B1B20, 0xF2F3F5, 0xB5B5C0, 0x3C3C46, 0x34343D, 0x383F70);
            }
        }
        private static ThemePalette Create(string name, int page, int surface, int input, int text, int muted, int border, int hover, int selection)
        {
            return new ThemePalette { Name = name, Page = Hex(page), Surface = Hex(surface), Input = Hex(input), Text = Hex(text), Muted = Hex(muted), Border = Hex(border), Hover = Hex(hover), Selection = Hex(selection) };
        }
        public static string LoadName(string path)
        {
            try { return ForName(File.ReadAllText(path).Trim()).Name; }
            catch (IOException) { return "Dark"; }
            catch (UnauthorizedAccessException) { return "Dark"; }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length > 0 && args[0] == "--stub")
            {
                Application.Run(new StubForm(args.Length > 1 ? args[1] : "Game"));
                return;
            }
            Application.Run(new MainForm(args.Length > 0 && args[0] == "--queue" ? args.Skip(1).ToArray() : new string[0]));
        }
    }

    internal sealed class StubForm : Form
    {
        public StubForm(string title)
        {
            Text = title;
            Width = 420;
            Height = 240;
            ShowInTaskbar = true;
            WindowState = FormWindowState.Minimized;
        }
    }

    internal sealed class GameEntry
    {
        public string Name;
        public string Id;
        public readonly List<ExecutableEntry> Executables = new List<ExecutableEntry>();
        public override string ToString() { return Name; }
    }

    internal sealed class ExecutableEntry
    {
        public string Name;
        public bool IsLauncher;
        public override string ToString() { return Name + (IsLauncher ? "  [launcher]" : ""); }
    }

    internal sealed class ThemeComboBox : ComboBox
    {
        public ThemeComboBox() { DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = 20; }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            var theme = ThemePalette.Current;
            bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var brush = new SolidBrush(selected ? theme.Selection : theme.Input)) e.Graphics.FillRectangle(brush, e.Bounds);
            string text = e.Index >= 0 ? GetItemText(Items[e.Index]) : Text;
            TextRenderer.DrawText(e.Graphics, text, Font, Rectangle.Inflate(e.Bounds, -3, 0), theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
        }
    }

    internal sealed class WarmButton : Button
    {
        private Color normalColor;
        private Color hoverColor;
        public bool Primary { get; set; }

        public void ApplyTheme()
        {
            var theme = ThemePalette.Current;
            normalColor = Primary ? theme.Accent : theme.Hover;
            hoverColor = Primary ? theme.AccentHover : theme.Border;
            BackColor = normalColor;
            ForeColor = Primary ? Color.White : theme.Text;
            Invalidate();
        }

        public WarmButton(Color normal, Color hover)
        {
            normalColor = normal;
            hoverColor = hover;
            BackColor = normalColor;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); BackColor = hoverColor; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); BackColor = normalColor; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (var path = SoftShape.Round(new Rectangle(0, 0, Width, Height), 9)) Region = new Region(path);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = Enabled ? BackColor : ThemePalette.Current.Input;
            using (var brush = new SolidBrush(Parent == null ? ThemePalette.Current.Surface : Parent.BackColor)) e.Graphics.FillRectangle(brush, ClientRectangle);
            using (var shape = SoftShape.Round(new Rectangle(0, 0, Width - 1, Height - 1), 3))
            using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, shape);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : ThemePalette.Current.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues)
            {
                var focus = Rectangle.Inflate(ClientRectangle, -4, -4);
                ControlPaint.DrawFocusRectangle(e.Graphics, focus, ForeColor, fill);
            }
        }
    }

    internal static class SoftShape
    {
        public static GraphicsPath Round(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0) return path;
            path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // Keep native text selection, keyboard navigation and accessibility. The
    // viewport clips only the system scrollbar; this host paints its replacement.
    internal sealed class SmoothScrollHost : Control
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ScrollInfo
        {
            public int Size, Mask, Min, Max, Page, Position, TrackPosition;
        }
        [DllImport("user32.dll")]
        private static extern bool GetScrollInfo(IntPtr handle, int bar, ref ScrollInfo info);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);
        private readonly Control content;
        private readonly Panel viewport;
        private readonly System.Windows.Forms.Timer timer;
        private Rectangle thumb;
        private int maximum, position, page, dragOffset;
        private bool dragging, hovering;

        public SmoothScrollHost(Control content)
        {
            this.content = content;
            Bounds = content.Bounds;
            Anchor = content.Anchor;
            BackColor = content.BackColor;
            TabStop = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            viewport = new Panel { BackColor = BackColor, TabStop = false };
            Controls.Add(viewport);
            content.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            content.Location = Point.Empty;
            viewport.Controls.Add(content);
            var list = content as ListBox;
            if (list != null) list.ScrollAlwaysVisible = true;
            Resize += delegate { LayoutContent(); };
            timer = new System.Windows.Forms.Timer { Interval = 40 };
            timer.Tick += delegate { if (Visible) SyncScroll(); };
            timer.Start();
            LayoutContent();
        }
        private void LayoutContent()
        {
            viewport.Bounds = new Rectangle(4, 4, Math.Max(1, Width - 22), Math.Max(1, Height - 8));
            content.Size = new Size(viewport.Width + SystemInformation.VerticalScrollBarWidth, viewport.Height);
            SyncScroll();
        }
        private void SyncScroll()
        {
            if (!content.IsHandleCreated) return;
            var info = new ScrollInfo { Size = Marshal.SizeOf(typeof(ScrollInfo)), Mask = 7 };
            if (!GetScrollInfo(content.Handle, 1, ref info)) return;
            maximum = Math.Max(0, info.Max - Math.Max(1, info.Page) + 1);
            page = Math.Max(1, info.Page);
            position = info.Position;
            int trackHeight = Math.Max(1, Height - 12);
            int thumbHeight = Math.Min(trackHeight, Math.Max(28, (int)(trackHeight * (double)page / Math.Max(page, info.Max + 1))));
            var next = maximum == 0 ? Rectangle.Empty : new Rectangle(Width - 13,
                6 + (int)((trackHeight - thumbHeight) * (double)position / maximum), 7, thumbHeight);
            if (thumb != next) { thumb = next; Invalidate(); }
        }
        private void ScrollTo(int value)
        {
            value = Math.Max(0, Math.Min(maximum, value));
            var list = content as ListBox;
            if (list != null) list.TopIndex = value;
            else SendMessage(content.Handle, 0x00B6, IntPtr.Zero, new IntPtr(value - position)); // EM_LINESCROLL
            SyncScroll();
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || maximum == 0) return;
            content.Focus();
            if (e.Y >= thumb.Top && e.Y < thumb.Bottom)
            {
                dragging = true; dragOffset = e.Y - thumb.Top; Capture = true;
            }
            else ScrollTo(position + (e.Y < thumb.Top ? -page : page));
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            hovering = true;
            if (dragging) ScrollTo((int)Math.Round((e.Y - 6 - dragOffset) * (double)maximum / Math.Max(1, Height - 12 - thumb.Height)));
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Capture = false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) dragging = false; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering = false; Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int lines = SystemInformation.MouseWheelScrollLines;
            ScrollTo(position - e.Delta / 120 * (lines < 0 ? page : lines));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var border = SoftShape.Round(new Rectangle(0, 0, Width - 1, Height - 1), 3))
            using (var pen = new Pen(ThemePalette.Current.Border)) e.Graphics.DrawPath(pen, border);
            if (thumb.IsEmpty) return;
            using (var path = SoftShape.Round(thumb, 4))
            using (var brush = new SolidBrush(dragging ? ThemePalette.Current.Accent : hovering ? ThemePalette.Current.Muted : ThemePalette.Current.Border))
                e.Graphics.FillPath(brush, path);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }

    internal sealed class WarmListBox : ListBox
    {
        public WarmListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 32;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color bg = selected ? ThemePalette.Current.Hover : BackColor;
            Color fg = ForeColor;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(BackColor)) e.Graphics.FillRectangle(brush, e.Bounds);
            using (var brush = new SolidBrush(bg)) e.Graphics.FillRectangle(brush, e.Bounds);
            var textBounds = new Rectangle(e.Bounds.X + 9, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, textBounds, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if ((e.State & DrawItemState.Focus) != 0) ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, fg, bg);
        }
    }

    internal sealed class WarmProgressBar : Control
    {
        private int value;
        public int Minimum { get; set; }
        public int Maximum { get; set; }
        public int Value
        {
            get { return value; }
            set { this.value = Math.Max(Minimum, Math.Min(Maximum, value)); Invalidate(); }
        }
        public WarmProgressBar()
        {
            Minimum = 0;
            Maximum = 1000;
            Height = 12;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = SoftShape.Round(track, 6))
            using (var brush = new SolidBrush(ThemePalette.Current.Input)) e.Graphics.FillPath(brush, path);
            double fraction = Maximum == Minimum ? 0 : (Value - Minimum) / (double)(Maximum - Minimum);
            var fill = new Rectangle(0, 0, (int)(track.Width * fraction), track.Height);
            if (fill.Width > 0) using (var path = SoftShape.Round(fill, 6))
                using (var brush = new SolidBrush(ThemePalette.Current.Accent)) e.Graphics.FillPath(brush, path);
        }
    }

    internal sealed partial class MainForm : Form
    {
        private const string DetectableUrl = "https://discord.com/api/v9/applications/detectable";
        private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiscordQuestLauncherUI");
        private readonly string cachePath;
        private readonly string historyPath;
        private readonly string themePath;
        private ComboBox themeBox;
        private readonly string gamesDir;
        private readonly List<GameEntry> allGames = new List<GameEntry>();
        private readonly HashSet<string> history = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<QueueItem> queue = new List<QueueItem>();
        private string[] startupGames;
        private readonly string[] commonGames = { "Marvel Rivals", "Delta Force", "Where Winds Meet", "ARC Raiders", "RuneScape", "Fallout 4", "HELLDIVERS 2", "Arknights: Endfield", "Resident Evil 2", "Umamusume: Pretty Derby" };

        private TextBox searchBox;
        private ComboBox viewBox;
        private ListBox gameList;
        private ComboBox executableBox;
        private QueueListBox queueList;
        private Label queueSummary;
        private NumericUpDown minutesBox;
        private Button addButton;
        private Button removeButton;
        private Button startButton;
        private Button stopButton;
        private Button refreshButton;
        private Label statusLabel;
        private WarmProgressBar progress;
        private TextBox logBox;
        private CancellationTokenSource cancellation;
        private Process activeProcess;
        private bool running;

        public MainForm(string[] startupGames)
        {
            this.startupGames = startupGames;
            cachePath = Path.Combine(dataDir, "detectable.json");
            historyPath = Path.Combine(dataDir, "history.txt");
            themePath = Path.Combine(dataDir, "theme.txt");
            ThemePalette.Current = ThemePalette.ForName(ThemePalette.LoadName(themePath));
            gamesDir = Path.Combine(dataDir, "games");
            Directory.CreateDirectory(dataDir);
            Directory.CreateDirectory(gamesDir);
            BuildUi();
            ApplyTheme();
            LoadHistory();
            Shown += delegate { LoadGames(false); };
            FormClosing += OnFormClosing;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme();
        }

        private void ApplyTitleBarTheme()
        {
            if (!IsHandleCreated) return;
            int dark = ThemePalette.Current.Name == "Light" ? 0 : 1;
            try
            {
                if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        private void ApplyTheme()
        {
            SuspendLayout();
            ApplyControlTheme(this);
            BackColor = ThemePalette.Current.Page;
            progress.BackColor = BackColor;
            ApplyTitleBarTheme();
            ResumeLayout(true);
            Invalidate(true);
        }

        private void ApplyControlTheme(Control control)
        {
            var theme = ThemePalette.Current;
            control.BackColor = control is Form || control is SplitContainer ? theme.Page : theme.Surface;
            control.ForeColor = theme.Text;
            if (control is TextBox || control is ComboBox || control is NumericUpDown)
                control.BackColor = theme.Input;
            if (control is Label)
            {
                control.BackColor = Color.Transparent;
                control.ForeColor = control == statusLabel ? theme.Text : theme.Muted;
                if (control.Font.Size >= 18) control.ForeColor = theme.Text;
            }
            foreach (Control child in control.Controls) ApplyControlTheme(child);
            var button = control as WarmButton;
            if (button != null) button.ApplyTheme();
            control.Invalidate();
        }

        private ListBox NewListBox(Point location, Size size)
        {
            return new WarmListBox { Location = location, Size = size, BackColor = ThemePalette.Current.Surface, ForeColor = ThemePalette.Current.Text };
        }

        private async void LoadGames(bool forceRefresh)
        {
            SetLoading(true);
            try
            {
                string json = null;
                if (!forceRefresh && File.Exists(cachePath) && DateTime.Now - File.GetLastWriteTime(cachePath) < TimeSpan.FromHours(24))
                    json = File.ReadAllText(cachePath, Encoding.UTF8);
                if (json == null)
                {
                    statusLabel.Text = "Downloading Discord's detectable-games list...";
                    json = await Task.Run(delegate
                    {
                        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                        using (var client = new WebClient())
                        {
                            client.Headers.Add(HttpRequestHeader.UserAgent, "DiscordQuestLauncher/1.0");
                            return client.DownloadString(DetectableUrl);
                        }
                    });
                    File.WriteAllText(cachePath, json, new UTF8Encoding(false));
                }
                var parsed = await Task.Run(() => ParseGames(json));
                allGames.Clear();
                allGames.AddRange(parsed);
                ApplyFilter();
                int runnable = allGames.Count(g => g.Executables.Count > 0);
                statusLabel.Text = string.Format("Loaded {0:N0} games; {1:N0} have a Windows executable.", allGames.Count, runnable);
                Log("Game list ready.");
                LoadStartupQueue();
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Could not load Discord's game list.";
                Log("ERROR: " + ex.Message);
                MessageBox.Show(this, ex.Message, "Game list error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetLoading(false); }
        }

        private static List<GameEntry> ParseGames(string json)
        {
            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 100 };
            var rows = serializer.DeserializeObject(json) as object[];
            var result = new List<GameEntry>();
            if (rows == null) return result;
            foreach (var raw in rows)
            {
                var row = raw as Dictionary<string, object>;
                if (row == null || !row.ContainsKey("name")) continue;
                var game = new GameEntry { Name = Convert.ToString(row["name"]), Id = row.ContainsKey("id") ? Convert.ToString(row["id"]) : "" };
                object executableObject;
                if (row.TryGetValue("executables", out executableObject))
                {
                    var executables = executableObject as object[];
                    if (executables != null)
                    {
                        foreach (var executableRaw in executables)
                        {
                            var executable = executableRaw as Dictionary<string, object>;
                            if (executable == null || !executable.ContainsKey("name")) continue;
                            string os = executable.ContainsKey("os") ? Convert.ToString(executable["os"]) : "";
                            if (!string.Equals(os, "win32", StringComparison.OrdinalIgnoreCase)) continue;
                            bool launcher = executable.ContainsKey("is_launcher") && Convert.ToBoolean(executable["is_launcher"]);
                            game.Executables.Add(new ExecutableEntry { Name = Convert.ToString(executable["name"]), IsLauncher = launcher });
                        }
                    }
                }
                result.Add(game);
            }
            return result.OrderBy(g => g.Name).ToList();
        }

        private void ApplyFilter()
        {
            if (gameList == null) return;
            string query = searchBox.Text.Trim();
            string mode = Convert.ToString(viewBox.SelectedItem);
            IEnumerable<GameEntry> filtered = allGames;
            if (mode == "Common") filtered = filtered.Where(g => commonGames.Any(c => string.Equals(c, g.Name, StringComparison.OrdinalIgnoreCase)));
            if (mode == "Previously run") filtered = filtered.Where(g => history.Contains(g.Id));
            if (query.Length > 0) filtered = filtered.Where(g => g.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            gameList.BeginUpdate();
            gameList.Items.Clear();
            foreach (var game in filtered.Take(1000)) gameList.Items.Add(game);
            gameList.EndUpdate();
        }

        private void OnGameSelected(object sender, EventArgs e)
        {
            executableBox.Items.Clear();
            var game = gameList.SelectedItem as GameEntry;
            if (game == null) return;
            foreach (var executable in game.Executables.OrderByDescending(e2 => ScoreExecutable(e2, game.Name)).ThenBy(e2 => e2.Name.Length))
                executableBox.Items.Add(executable);
            if (executableBox.Items.Count > 0) executableBox.SelectedIndex = 0;
            addButton.Enabled = executableBox.Items.Count > 0;
            if (game.Executables.Count == 0) statusLabel.Text = game.Name + " registers no Windows executable and cannot be impersonated.";
        }

        private static string NameKey(string text)
        {
            return new string(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        }

        private static string CatalogFileName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
            return slash >= 0 ? path.Substring(slash + 1) : path;
        }

        private static string CatalogFileNameWithoutExtension(string path)
        {
            string fileName = CatalogFileName(path);
            int dot = fileName.LastIndexOf('.');
            return dot > 0 ? fileName.Substring(0, dot) : fileName;
        }

        private static int ScoreExecutable(ExecutableEntry executable, string gameName)
        {
            string n = executable.Name.ToLowerInvariant();
            int score = 0;
            string baseName = NameKey(CatalogFileNameWithoutExtension(n));
            string game = NameKey(gameName);
            if (baseName.Length > 0 && game.Length > 0)
            {
                if (baseName == game) score += 50;
                else if (game.Contains(baseName) || baseName.Contains(game)) score += 25;
            }
            if (n.Contains("shipping")) score += 30;
            if (n.Contains("/")) score += 10;
            if (n.Contains("launcher") || n.Contains("bootstrap") || n.Contains("updater")) score -= 100;
            if (n.Contains("test") || n.Contains("benchmark") || n.Contains("editor") || n.Contains("server") || n.Contains("crash") || n.Contains("unins")) score -= 50;
            if (executable.IsLauncher) score -= 1000;
            return score;
        }

        private void AddSelectedGame(object sender, EventArgs e)
        {
            var game = gameList.SelectedItem as GameEntry;
            var executable = executableBox.SelectedItem as ExecutableEntry;
            if (game == null || executable == null) return;
            queue.Add(new QueueItem { Game = game, Executable = executable });
            RefreshQueue();
        }

        private void LoadStartupQueue()
        {
            foreach (string name in startupGames)
            {
                var matches = allGames.Where(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
                if (matches.Count > 1)
                    matches = matches.Where(g => g.Executables.Count > 0).ToList();
                if (matches.Count != 1)
                {
                    Log("Could not queue an exact, unique match for: " + name);
                    continue;
                }
                var game = matches[0];
                var executable = game.Executables.OrderByDescending(e => ScoreExecutable(e, game.Name)).ThenBy(e => e.Name.Length).FirstOrDefault();
                if (executable == null)
                {
                    Log("Cannot queue " + name + ": no registered Windows executable.");
                    continue;
                }
                queue.Add(new QueueItem { Game = game, Executable = executable });
                Log("Queued " + game.Name + " -> " + executable.Name);
            }
            startupGames = new string[0];
            RefreshQueue();
        }

        private void RemoveSelectedQueueItem()
        {
            int index = queueList.SelectedIndex;
            if (index < 0 || index >= queue.Count || running) return;
            queue.RemoveAt(index);
            RefreshQueue();
        }

        private bool CanMoveQueueItem(int index)
        {
            return index >= 0 && index < queue.Count && (!running || queue[index].State == QuestState.Waiting);
        }

        private void MoveQueueItem(int from, int slot)
        {
            if (!CanMoveQueueItem(from) || slot < 0 || slot > queue.Count) return;
            int target = slot > from ? slot - 1 : slot;
            if (target == from) return;
            // Never move a pending game across an active or completed game.
            if (running && queue.Skip(Math.Min(from, target)).Take(Math.Abs(target - from) + 1).Any(x => x.State != QuestState.Waiting)) return;
            var item = queue[from];
            queue.RemoveAt(from);
            queue.Insert(target, item);
            RefreshQueue();
            queueList.SelectedIndex = target;
        }

        private QueueItem NextQueuedItem()
        {
            return queue.FirstOrDefault(item => item.State == QuestState.Waiting);
        }

        private void RefreshQueue()
        {
            int selected = queueList.SelectedIndex;
            int top = queueList.TopIndex;
            queueList.BeginUpdate();
            queueList.Items.Clear();
            bool next = true;
            foreach (var item in queue)
            {
                item.Duration = TimeSpan.FromMinutes((int)minutesBox.Value);
                item.IsNext = item.State == QuestState.Waiting && next;
                if (item.IsNext) next = false;
                queueList.Items.Add(item);
            }
            if (selected >= 0 && selected < queue.Count) queueList.SelectedIndex = selected;
            if (queue.Count > 0) queueList.TopIndex = Math.Min(top, queue.Count - 1);
            queueList.EndUpdate();
            queueSummary.Text = queue.Count == 0 ? "Queue · Add a game to begin" : "Queue · " + queue.Count + " games · " + (queue.Count * (int)minutesBox.Value) + " min";
        }

        private async void StartQueue(object sender, EventArgs e)
        {
            if (running || queue.Count == 0) return;
            if (!Process.GetProcessesByName("Discord").Any() && !Process.GetProcesses().Any(p => p.ProcessName.StartsWith("Discord", StringComparison.OrdinalIgnoreCase)))
            {
                if (MessageBox.Show(this, "Discord does not appear to be running. Continue anyway?", "Discord not found", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }
            var competingGames = FindCompetingGames();
            if (competingGames.Count > 0)
            {
                string message = "Discord may keep another game as its visible activity instead of the queued quest:\r\n\r\n" +
                    string.Join("\r\n", competingGames.Select(x => "• " + x).ToArray()) +
                    "\r\n\r\nClose it completely before starting. Continue anyway?";
                Log("Preflight found another detected game: " + string.Join(", ", competingGames.ToArray()));
                if (MessageBox.Show(this, message, "Another game is already running", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }
            foreach (var item in queue) { item.State = QuestState.Waiting; item.Elapsed = TimeSpan.Zero; }
            RefreshQueue();
            running = true;
            cancellation = new CancellationTokenSource();
            ToggleRunningUi(true);
            int minutes = Decimal.ToInt32(minutesBox.Value);
            try
            {
                QueueItem item;
                while ((item = NextQueuedItem()) != null)
                {
                    cancellation.Token.ThrowIfCancellationRequested();
                    item.State = QuestState.Starting;
                    RefreshQueue();
                    queueList.TopIndex = queue.IndexOf(item);
                    try
                    {
                        await RunQuest(item, minutes, cancellation.Token);
                        item.State = QuestState.Completed;
                    }
                    catch (OperationCanceledException) { item.State = QuestState.Stopped; throw; }
                    catch { item.State = QuestState.Failed; throw; }
                    finally { RefreshQueue(); }
                    history.Add(item.Game.Id);
                    SaveHistory();
                }
                statusLabel.Text = "Queue complete.";
                Log("Queue complete.");
                queue.Clear();
                RefreshQueue();
            }
            catch (OperationCanceledException)
            {
                statusLabel.Text = "Queue stopped.";
                Log("Queue stopped by user.");
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Queue stopped because of an error.";
                Log("ERROR: " + ex.Message);
                MessageBox.Show(this, ex.Message, "Quest error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                running = false;
                cancellation.Dispose();
                cancellation = null;
                ToggleRunningUi(false);
                progress.Value = 0;
                CleanupEmptyGameDirectories();
            }
        }

        private async Task RunQuest(QueueItem item, int minutes, CancellationToken token)
        {
            string relative = item.Executable.Name.Replace('/', Path.DirectorySeparatorChar);
            string target = Path.GetFullPath(Path.Combine(gamesDir, relative));
            string root = Path.GetFullPath(gamesDir) + Path.DirectorySeparatorChar;
            if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Discord returned an unsafe executable path.");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(Application.ExecutablePath, target, true);
            Process process = null;
            var started = DateTime.Now;
            long discordLogOffset = GetDiscordLogPosition();
            try
            {
                process = Process.Start(new ProcessStartInfo
                {
                    FileName = target,
                    Arguments = "--stub \"" + item.Game.Name.Replace("\"", "") + "\"",
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(target)
                });
                if (process == null) throw new InvalidOperationException("The game stub could not be started.");
                activeProcess = process;
                Log("Started " + item.Game.Name + " as " + relative);
                statusLabel.Text = "Starting " + item.Game.Name + "...";
                await DelayWithCancellation(10000, token);
                process.Refresh();
                if (process.HasExited) throw new InvalidOperationException(item.Game.Name + " exited immediately; antivirus may have blocked it.");
                if (process.MainWindowHandle == IntPtr.Zero) throw new InvalidOperationException(item.Game.Name + " has no window, so Discord will ignore it.");
                Log("Verified window handle " + process.MainWindowHandle + " for " + item.Game.Name + ".");
                string visibleGame = null;
                for (int attempt = 0; attempt < 5 && visibleGame == null; attempt++)
                {
                    visibleGame = ReadDiscordVisibleGame(discordLogOffset);
                    if (visibleGame == null) await DelayWithCancellation(2000, token);
                }
                if (visibleGame != null)
                {
                    if (!string.Equals(visibleGame, item.Game.Name, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Discord kept '" + visibleGame + "' as the visible game instead of '" + item.Game.Name + "'. Close the competing game and retry.");
                    Log("Discord confirmed visibleGame=" + visibleGame + ".");
                }
                else
                {
                    Log("Discord activity log did not expose visibleGame; continuing because the process window is valid.");
                }
                item.State = QuestState.Running;
                var duration = TimeSpan.FromMinutes(minutes);
                while (DateTime.Now - started < duration)
                {
                    token.ThrowIfCancellationRequested();
                    if (process.HasExited)
                    {
                        double elapsed = (DateTime.Now - started).TotalMinutes;
                        if (elapsed < 15) throw new InvalidOperationException(item.Game.Name + " exited after only " + elapsed.ToString("N1") + " minutes.");
                        break;
                    }
                    item.Elapsed = DateTime.Now - started;
                    queueList.Invalidate();
                    TimeSpan remaining = duration - item.Elapsed;
                    statusLabel.Text = item.Game.Name + " — " + remaining.ToString(@"mm\:ss") + " remaining";
                    progress.Value = Math.Max(0, Math.Min(1000, (int)((DateTime.Now - started).TotalMilliseconds / duration.TotalMilliseconds * 1000)));
                    await DelayWithCancellation(1000, token);
                }
                Log("Completed " + item.Game.Name + " after " + (DateTime.Now - started).TotalMinutes.ToString("N1") + " minutes.");
            }
            finally
            {
                if (process != null)
                {
                    try { if (!process.HasExited) process.Kill(); } catch { }
                    process.Dispose();
                }
                activeProcess = null;
                Thread.Sleep(300);
                try { if (File.Exists(target)) File.Delete(target); } catch (Exception ex) { Log("Cleanup warning: " + ex.Message); }
            }
        }

        private static Task DelayWithCancellation(int milliseconds, CancellationToken token)
        {
            return Task.Delay(milliseconds, token);
        }

        private List<string> FindCompetingGames()
        {
            var byFileName = new Dictionary<string, List<Tuple<GameEntry, ExecutableEntry>>>(StringComparer.OrdinalIgnoreCase);
            foreach (var game in allGames)
            {
                foreach (var executable in game.Executables)
                {
                    string fileName = CatalogFileName(executable.Name);
                    if (fileName.Length == 0) continue;
                    List<Tuple<GameEntry, ExecutableEntry>> registrations;
                    if (!byFileName.TryGetValue(fileName, out registrations))
                    {
                        registrations = new List<Tuple<GameEntry, ExecutableEntry>>();
                        byFileName[fileName] = registrations;
                    }
                    registrations.Add(Tuple.Create(game, executable));
                }
            }

            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var candidate in Process.GetProcesses())
            {
                try
                {
                    if (candidate.Id == Process.GetCurrentProcess().Id || candidate.MainWindowHandle == IntPtr.Zero) continue;
                    string fileName = candidate.ProcessName + ".exe";
                    List<Tuple<GameEntry, ExecutableEntry>> registrations;
                    if (!byFileName.TryGetValue(fileName, out registrations)) continue;
                    string fullPath = null;
                    try { fullPath = candidate.MainModule.FileName; } catch { }
                    foreach (var registration in registrations)
                    {
                        string expected = registration.Item2.Name.Replace('/', Path.DirectorySeparatorChar);
                        if (expected.IndexOf(Path.DirectorySeparatorChar) >= 0 &&
                            (fullPath == null || !fullPath.EndsWith(expected, StringComparison.OrdinalIgnoreCase))) continue;
                        if (fullPath != null && fullPath.StartsWith(gamesDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                        found.Add(registration.Item1.Name + " (" + candidate.ProcessName + ")");
                    }
                }
                catch { }
                finally { candidate.Dispose(); }
            }
            return found.OrderBy(x => x).Take(8).ToList();
        }

        private static string DiscordLogPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "discord", "logs", "renderer_js.log");
        }

        private static long GetDiscordLogPosition()
        {
            try
            {
                string path = DiscordLogPath();
                return File.Exists(path) ? new FileInfo(path).Length : 0;
            }
            catch { return 0; }
        }

        private static string ReadDiscordVisibleGame(long offset)
        {
            try
            {
                string path = DiscordLogPath();
                if (!File.Exists(path)) return null;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (offset > stream.Length) offset = 0;
                    stream.Seek(offset, SeekOrigin.Begin);
                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    {
                        string last = null;
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            int start = line.IndexOf("visibleGame=", StringComparison.Ordinal);
                            if (start < 0) continue;
                            start += "visibleGame=".Length;
                            int end = line.IndexOf(" newPrimaryKey=", start, StringComparison.Ordinal);
                            if (end < 0) end = line.Length;
                            string value = line.Substring(start, end - start).Trim();
                            last = string.Equals(value, "null", StringComparison.OrdinalIgnoreCase) ? null : value;
                        }
                        return last;
                    }
                }
            }
            catch { return null; }
        }

        private void LoadHistory()
        {
            if (!File.Exists(historyPath)) return;
            foreach (string id in File.ReadAllLines(historyPath)) if (!string.IsNullOrWhiteSpace(id)) history.Add(id.Trim());
        }

        private void SaveHistory()
        {
            File.WriteAllLines(historyPath, history.OrderBy(x => x).ToArray());
        }

        private void CleanupEmptyGameDirectories()
        {
            if (!Directory.Exists(gamesDir)) return;
            foreach (string dir in Directory.GetDirectories(gamesDir, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
            {
                try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch { }
            }
        }

        private void SetLoading(bool loading)
        {
            refreshButton.Enabled = !loading && !running;
            searchBox.Enabled = !loading && !running;
            viewBox.Enabled = !loading && !running;
        }

        private void ToggleRunningUi(bool value)
        {
            startButton.Enabled = !value;
            stopButton.Enabled = value;
            addButton.Enabled = !value;
            removeButton.Enabled = !value;
            refreshButton.Enabled = !value;
            minutesBox.Enabled = !value;
        }

        private void Log(string message)
        {
            logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!running) return;
            if (MessageBox.Show(this, "A quest is running. Stop it and close?", "Queue active", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.No)
            {
                e.Cancel = true;
                return;
            }
            if (cancellation != null) cancellation.Cancel();
            if (activeProcess != null)
            {
                try { if (!activeProcess.HasExited) activeProcess.Kill(); } catch { }
            }
        }
    }
}
