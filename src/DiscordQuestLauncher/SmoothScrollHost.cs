using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DiscordQuestLauncher
{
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
        private readonly ScrollObserver observer;
        private Rectangle thumb;
        private int maximum, position, page, dragOffset;
        private bool dragging, hovering;
        private float hoverAmount;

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
            observer = new ScrollObserver(SyncScroll);
            content.HandleCreated += ContentHandleCreated;
            content.HandleDestroyed += ContentHandleDestroyed;
            if (content.IsHandleCreated) observer.AssignHandle(content.Handle);
            timer = new System.Windows.Forms.Timer { Interval = 16 };
            timer.Tick += delegate
            {
                if (!Visible) return;
                float target = hovering || dragging ? 1F : 0F;
                float next = hoverAmount + Math.Sign(target - hoverAmount) * Math.Min(0.12F, Math.Abs(target - hoverAmount));
                if (next != hoverAmount) { hoverAmount = next; InvalidateScrollbar(); }
                if (hoverAmount == target) timer.Stop();
            };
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
            int thumbHeight = Math.Min(trackHeight, Math.Max(32, (int)(trackHeight * (double)page / Math.Max(page, info.Max + 1))));
            var next = maximum == 0 ? Rectangle.Empty : new Rectangle(Width - 13,
                6 + (int)((trackHeight - thumbHeight) * (double)position / maximum), 7, thumbHeight);
            if (thumb != next) { thumb = next; InvalidateScrollbar(); }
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
            if (e.Button != MouseButtons.Left || maximum == 0 || e.X < Width - 18) return;
            content.Focus();
            if (e.Y >= thumb.Top && e.Y < thumb.Bottom)
            {
                dragging = true; timer.Start(); dragOffset = e.Y - thumb.Top; Capture = true;
            }
            else ScrollTo(position + (e.Y < thumb.Top ? -page : page));
            InvalidateScrollbar();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool nextHover = e.X >= Width - 18;
            if (hovering != nextHover) { hovering = nextHover; timer.Start(); }
            if (dragging) ScrollTo((int)Math.Round((e.Y - 6 - dragOffset) * (double)maximum / Math.Max(1, Height - 12 - thumb.Height)));
            InvalidateScrollbar();
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Capture = false; timer.Start(); InvalidateScrollbar(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { dragging = false; timer.Start(); InvalidateScrollbar(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering = false; timer.Start(); }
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
            var theme = ThemePalette.Current;
            using (var border = SoftShape.Round(new Rectangle(0, 0, Width - 1, Height - 1), 6))
            using (var pen = new Pen(Blend(BackColor, theme.Border, 0.45F))) e.Graphics.DrawPath(pen, border);
            if (thumb.IsEmpty) return;
            if (hoverAmount > 0)
                using (var track = SoftShape.Round(new Rectangle(Width - 15, 6, 11, Height - 12), 5))
                using (var brush = new SolidBrush(Blend(BackColor, theme.Muted, 0.06F * hoverAmount)))
                    e.Graphics.FillPath(brush, track);
            int width = 5 + (int)Math.Round(3 * hoverAmount);
            var visibleThumb = new Rectangle(thumb.X + (thumb.Width - width) / 2, thumb.Y, width, thumb.Height);
            using (var path = SoftShape.Round(visibleThumb, width / 2))
            using (var brush = new SolidBrush(Blend(BackColor, theme.Muted, dragging ? 0.65F : 0.28F + 0.2F * hoverAmount)))
                e.Graphics.FillPath(brush, path);
        }
        private static Color Blend(Color background, Color foreground, float amount)
        {
            return Color.FromArgb(
                (int)(background.R + (foreground.R - background.R) * amount),
                (int)(background.G + (foreground.G - background.G) * amount),
                (int)(background.B + (foreground.B - background.B) * amount));
        }
        private void InvalidateScrollbar()
        {
            Invalidate(new Rectangle(Math.Max(0, Width - 18), 0, 18, Height));
        }
        private void ContentHandleCreated(object sender, EventArgs e)
        {
            observer.AssignHandle(content.Handle);
            SyncScroll();
        }
        private void ContentHandleDestroyed(object sender, EventArgs e) { observer.ReleaseHandle(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                content.HandleCreated -= ContentHandleCreated;
                content.HandleDestroyed -= ContentHandleDestroyed;
                observer.ReleaseHandle();
            }
            base.Dispose(disposing);
        }

        // Observe native scrolling without replacing native wheel/keyboard behavior.
        private sealed class ScrollObserver : NativeWindow
        {
            private readonly Action changed;
            public ScrollObserver(Action changed) { this.changed = changed; }
            protected override void WndProc(ref Message message)
            {
                base.WndProc(ref message);
                switch (message.Msg)
                {
                    case 0x000B: // WM_SETREDRAW (EndUpdate after catalog population)
                    case 0x000F: // WM_PAINT (native range finalized after batch updates)
                    case 0x0115: // WM_VSCROLL
                    case 0x020A: // WM_MOUSEWHEEL
                    case 0x0100: // WM_KEYDOWN
                    case 0x0197: // LB_SETTOPINDEX
                    case 0x0186: // LB_SETCURSEL
                    case 0x0180: // LB_ADDSTRING
                    case 0x0181: // LB_INSERTSTRING
                    case 0x0182: // LB_DELETESTRING
                    case 0x0184: // LB_RESETCONTENT
                    case 0x00B6: // EM_LINESCROLL
                    case 0x00B7: // EM_SCROLLCARET
                    case 0x00C2: // EM_REPLACESEL (activity log append)
                    case 0x000C: // WM_SETTEXT
                    case 0x0005: // WM_SIZE
                    case 0x0030: // WM_SETFONT
                        changed();
                        break;
                }
            }
        }
    }

}
