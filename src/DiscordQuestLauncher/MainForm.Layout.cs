using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DiscordQuestLauncher
{
    internal sealed partial class MainForm
    {
        private void BuildUi()
        {
            Text = "Quest Launcher";
            Icon = SystemIcons.Application;
            MinimumSize = new Size(1100, 740);
            Size = new Size(1440, 940);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);
            var header = new Label { Text = "Quest Launcher", Font = new Font("Segoe UI Semibold", 16F), AutoSize = true, Location = new Point(20, 15) };
            var reminder = new Label { Text = "Accept quests in Discord and keep the desktop app open.", AutoSize = true, Location = new Point(22, 49) };
            var appearanceLabel = new Label { Text = "Appearance", AutoSize = true, Location = new Point(1160, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            themeBox = new ThemeComboBox { Location = new Point(1244, 22), Width = 152, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Top | AnchorStyles.Right, AccessibleName = "Appearance theme" };
            themeBox.Items.AddRange(ThemePalette.Names);
            themeBox.SelectedItem = ThemePalette.Current.Name;
            themeBox.SelectedIndexChanged += delegate
            {
                ThemePalette.Current = ThemePalette.ForName((string)themeBox.SelectedItem);
                ApplyTheme();
                try { File.WriteAllText(themePath, ThemePalette.Current.Name); }
                catch (Exception ex) { Log("Could not save appearance: " + ex.Message); }
            };
            Controls.AddRange(new Control[] { header, reminder, appearanceLabel, themeBox });

            var split = new SplitContainer { Location = new Point(20, 82), Size = new Size(1376, 620), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, SplitterDistance = 460, SplitterWidth = 8, BorderStyle = BorderStyle.None };
            split.Panel1MinSize = 340;
            split.Panel2MinSize = 600;
            Controls.Add(split);
            split.Panel1.Controls.Add(new Label { Text = "Games", Font = new Font("Segoe UI Semibold", 10F), AutoSize = true, Location = new Point(12, 12) });
            queueSummary = new Label { Text = "Queue", Font = new Font("Segoe UI Semibold", 10F), AutoSize = true, Location = new Point(12, 12) };
            split.Panel2.Controls.Add(queueSummary);
            searchBox = new TextBox { Location = new Point(12, 42), Width = 238, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle, AccessibleName = "Search games" };
            searchBox.TextChanged += delegate { ApplyFilter(); };
            viewBox = new ThemeComboBox { Location = new Point(258, 41), Width = 112, Anchor = AnchorStyles.Top | AnchorStyles.Right, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            viewBox.Items.AddRange(new object[] { "All games", "Common", "Previously run" });
            viewBox.SelectedIndex = 0;
            viewBox.SelectedIndexChanged += delegate { ApplyFilter(); };
            refreshButton = NewButton("Refresh", new Point(378, 38), 70, false);
            refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            refreshButton.Click += delegate { LoadGames(true); };
            gameList = NewListBox(new Point(12, 78), new Size(436, 414));
            gameList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gameList.SelectedIndexChanged += OnGameSelected;
            var executableLabel = new Label { Text = "Executable", AutoSize = true, Location = new Point(12, 507), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            executableBox = new ThemeComboBox { Location = new Point(12, 530), Width = 436, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            addButton = NewButton("Add to queue", new Point(12, 571), 436, true);
            addButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            addButton.Click += AddSelectedGame;
            split.Panel1.Controls.AddRange(new Control[] { searchBox, viewBox, refreshButton, new SmoothScrollHost(gameList), executableLabel, executableBox, addButton });

            queueList = new QueueListBox { Location = new Point(12, 42), Size = new Size(884, 478), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            queueList.CanMove = CanMoveQueueItem;
            queueList.ReorderRequested += MoveQueueItem;
            removeButton = NewButton("Remove", new Point(12, 537), 76, false);
            removeButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            removeButton.Click += delegate { RemoveSelectedQueueItem(); };
            var minutesLabel = new Label { Text = "Minutes / game", AutoSize = true, Location = new Point(108, 546), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            minutesBox = new NumericUpDown { Minimum = 15, Maximum = 120, Value = 17, Width = 56, Location = new Point(202, 541), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, AccessibleName = "Minutes per quest" };
            minutesBox.ValueChanged += delegate { RefreshQueue(); };
            startButton = NewButton("Start queue", new Point(664, 537), 136, true);
            startButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            startButton.Click += StartQueue;
            stopButton = NewButton("Stop", new Point(808, 537), 88, false);
            stopButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            stopButton.Enabled = false;
            stopButton.Click += delegate { if (cancellation != null) cancellation.Cancel(); };
            var queueHint = new Label { Text = "Drag to reorder  |  Alt + Up / Down  |  Only waiting games can move during a run", AutoSize = true, Location = new Point(12, 587), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            split.Panel2.Controls.AddRange(new Control[] { new SmoothScrollHost(queueList), removeButton, minutesLabel, minutesBox, startButton, stopButton, queueHint });
            statusLabel = new Label { Text = "Loading Discord game list...", Location = new Point(20, 718), Size = new Size(1376, 24), Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            progress = new WarmProgressBar { Location = new Point(20, 748), Size = new Size(1376, 4), Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, Minimum = 0, Maximum = 1000 };
            var logTitle = new Label { Text = "Activity log", AutoSize = true, Location = new Point(20, 768), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            logBox = new TextBox { Location = new Point(20, 792), Size = new Size(1376, 86), Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None };
            Controls.AddRange(new Control[] { statusLabel, progress, logTitle, new SmoothScrollHost(logBox) });
        }

        private Button NewButton(string text, Point location, int width, bool primary)
        {
            var theme = ThemePalette.Current;
            return new WarmButton(primary ? theme.Accent : theme.Hover, primary ? theme.AccentHover : theme.Border)
            { Primary = primary, Text = text, Location = location, Width = width, Height = 30, Font = new Font("Segoe UI", 9F) };
        }
    }
}
