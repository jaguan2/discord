using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DiscordQuestLauncher
{
    internal enum QuestState { Waiting, Starting, Running, Completed, Stopped, Failed }

    internal sealed class QueueItem
    {
        public GameEntry Game;
        public ExecutableEntry Executable;
        public QuestState State;
        public TimeSpan Elapsed;
        public TimeSpan Duration = TimeSpan.FromMinutes(17);
        public bool IsNext;
        public double Fraction { get { return Math.Max(0, Math.Min(1, Elapsed.TotalSeconds / Duration.TotalSeconds)); } }
        public string StatusText
        {
            get
            {
                switch (State)
                {
                    case QuestState.Starting: return "Starting · checking game window";
                    case QuestState.Running:
                        var remaining = Duration - Elapsed;
                        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
                        return "Playing · " + (int)remaining.TotalMinutes + ":" + remaining.Seconds.ToString("00") + " remaining";
                    case QuestState.Completed: return "Run complete";
                    case QuestState.Stopped: return "Stopped · ready to retry";
                    case QuestState.Failed: return "Needs attention · see activity log";
                    default: return IsNext ? "Next in queue" : "Waiting in queue";
                }
            }
        }
        public override string ToString() { return Game.Name + " — " + StatusText; }
    }

    // The form owns queue order. This control reports insertion slots for both
    // pointer and keyboard moves, so the view cannot diverge from the runner.
    internal sealed class QueueListBox : ListBox
    {
        public event Action<int, int> ReorderRequested;
        public Func<int, bool> CanMove;
        private int dragFrom = -1, dropSlot = -1;
        private Point dragOrigin;
        private bool dragging;
        private bool releasingMouse;

        public QueueListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 62;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
            AccessibleName = "Quest queue; drag to reorder or use Alt plus Up or Down";
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int index = IndexFromPoint(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0 && (CanMove == null || CanMove(index)))
            {
                dragFrom = index;
                dragOrigin = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragFrom < 0 || e.Button != MouseButtons.Left) return;
            if (!dragging && Math.Abs(e.Y - dragOrigin.Y) < SystemInformation.DragSize.Height &&
                Math.Abs(e.X - dragOrigin.X) < SystemInformation.DragSize.Width) return;
            dragging = true;
            Capture = true;
            if (e.Y < 16 && TopIndex > 0) TopIndex--;
            else if (e.Y > ClientSize.Height - 16 && TopIndex < Items.Count - 1) TopIndex++;
            int index = IndexFromPoint(new Point(10, Math.Max(0, Math.Min(ClientSize.Height - 1, e.Y))));
            dropSlot = index < 0 ? Items.Count : index + (e.Y > GetItemRectangle(index).Top + ItemHeight / 2 ? 1 : 0);
            Cursor = Cursors.SizeNS;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int from = dragFrom, slot = dropSlot;
            bool move = dragging && ClientRectangle.Contains(e.Location);
            CancelDrag();
            base.OnMouseUp(e);
            if (move && ReorderRequested != null) ReorderRequested(from, slot);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && !releasingMouse) CancelDrag();
        }

        protected override void WndProc(ref Message message)
        {
            // Native ListBox releases capture before raising MouseUp. Preserve
            // the pending drop until that MouseUp has consumed it.
            if (message.Msg != 0x0202) { base.WndProc(ref message); return; }
            releasingMouse = true;
            try { base.WndProc(ref message); }
            finally { releasingMouse = false; }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { CancelDrag(); e.Handled = true; return; }
            if (e.Alt && SelectedIndex >= 0 && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
            {
                if (ReorderRequested != null) ReorderRequested(SelectedIndex, e.KeyCode == Keys.Up ? SelectedIndex - 1 : SelectedIndex + 2);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void CancelDrag()
        {
            dragFrom = dropSlot = -1;
            dragging = false;
            Cursor = Cursors.Default;
            Capture = false;
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            var item = (QueueItem)Items[e.Index];
            var theme = ThemePalette.Current;
            bool active = item.State == QuestState.Running || item.State == QuestState.Starting;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            var row = e.Bounds;
            using (var brush = new SolidBrush(selected ? theme.Hover : theme.Surface)) e.Graphics.FillRectangle(brush, row);
            using (var pen = new Pen(theme.Border)) e.Graphics.DrawLine(pen, row.Left, row.Bottom - 1, row.Right, row.Bottom - 1);
            if (active) using (var brush = new SolidBrush(theme.Accent)) e.Graphics.FillRectangle(brush, row.Left, row.Top + 9, 3, row.Height - 18);
            var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics, "≡", Font, new Rectangle(row.X + 10, row.Y + 16, 20, 24), theme.Muted, flags);
            int meterX = row.Right - 192;
            using (var titleFont = new Font(Font.FontFamily, 10F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, item.Game.Name, titleFont, new Rectangle(row.X + 38, row.Y + 8, row.Width - 246, 22), theme.Text, flags);
            TextRenderer.DrawText(e.Graphics, item.StatusText, Font,
                new Rectangle(row.X + 38, row.Y + 31, row.Width - 246, 20), theme.Muted, flags);
            string timing = active ? (int)(item.Fraction * 100) + "%" : (int)item.Duration.TotalMinutes + " min";
            TextRenderer.DrawText(e.Graphics, timing, Font, new Rectangle(meterX, row.Y + 9, 174, 20), theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            var track = new Rectangle(meterX, row.Y + 37, 174, 4);
            using (var brush = new SolidBrush(theme.Border)) e.Graphics.FillRectangle(brush, track);
            int width = (int)(track.Width * item.Fraction);
            if (width > 0) using (var brush = new SolidBrush(theme.Accent)) e.Graphics.FillRectangle(brush, track.X, track.Y, width, track.Height);
            if (dragging && (dropSlot == e.Index || (dropSlot == Items.Count && e.Index == Items.Count - 1)))
            {
                int y = dropSlot == e.Index ? row.Top + 1 : row.Bottom - 2;
                using (var pen = new Pen(theme.Accent, 2)) e.Graphics.DrawLine(pen, row.Left, y, row.Right, y);
            }
            if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
        }
    }
}
