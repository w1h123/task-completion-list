using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HuaDiao
{
    public enum MenuActionKind
    {
        ToggleComplete,
        SetPriority,
        Delete
    }

    public class MenuAction
    {
        public MenuActionKind Kind;
        public int Priority;
    }

    // 自绘的轻量右键菜单：完成 / 恢复、优先级、删除
    public class TaskMenu : Form
    {
        private class Entry
        {
            public string Label;
            public bool IsSeparator;
            public bool IsHeader;
            public bool Actionable;
            public bool Danger;
            public bool Checked;
            public bool ToggleToComplete;
            public MenuActionKind Kind;
            public int PriorityArg = -1;
            public RectangleF Rect;
            public float H;
        }

        private const float LogicalW = 228f;
        private const float Pad = 6f;

        private readonly float _s;
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Font _font;
        private readonly Font _boldFont;
        private readonly Font _headerFont;
        private int _hover = -1;
        private bool _closing;

        public event Action<MenuAction> ActionChosen;

        public TaskMenu(TaskItem task, float scale)
        {
            _s = scale;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Palette.Surface;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            _font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            _boldFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            _headerFont = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular, GraphicsUnit.Point);

            BuildEntries(task);

            float y = Pad;
            foreach (Entry en in _entries)
            {
                en.Rect = new RectangleF(0f, y, S(LogicalW), en.H);
                y += en.H;
            }
            ClientSize = new Size((int)Math.Round(S(LogicalW)), (int)Math.Round(y + Pad));

            using (GraphicsPath p = Gfx.RoundedRect(new RectangleF(0f, 0f, ClientSize.Width, ClientSize.Height), S(12f)))
                Region = new Region(p);

            KeyDown += MenuKeyDown;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        private float S(float v)
        {
            return v * _s;
        }

        private void BuildEntries(TaskItem task)
        {
            _entries.Add(new Entry
            {
                Label = task.Completed ? "恢复为未完成" : "标记为完成",
                Actionable = true,
                Kind = MenuActionKind.ToggleComplete,
                ToggleToComplete = !task.Completed,
                H = S(38f)
            });
            _entries.Add(new Entry { IsSeparator = true, H = S(9f) });
            _entries.Add(new Entry { Label = "优先级", IsHeader = true, H = S(24f) });
            for (int i = 0; i < 3; i++)
            {
                _entries.Add(new Entry
                {
                    Label = PriorityName(i) + "优先级",
                    Actionable = true,
                    Kind = MenuActionKind.SetPriority,
                    PriorityArg = i,
                    Checked = task.Priority == i,
                    H = S(36f)
                });
            }
            _entries.Add(new Entry { IsSeparator = true, H = S(9f) });
            _entries.Add(new Entry
            {
                Label = "删除任务",
                Actionable = true,
                Kind = MenuActionKind.Delete,
                Danger = true,
                H = S(38f)
            });
        }

        private static string PriorityName(int p)
        {
            if (p == 0) return "高";
            if (p == 2) return "低";
            return "中";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Gfx.HighQuality(g);
            g.Clear(Palette.Surface);

            using (Pen border = new Pen(Palette.MenuBorder, Math.Max(1f, S(1f))))
                Gfx.DrawRounded(g, border, new RectangleF(0f, 0f, ClientSize.Width, ClientSize.Height), S(12f));

            float w = ClientSize.Width;
            foreach (Entry en in _entries)
            {
                RectangleF r = en.Rect;
                if (en.IsSeparator)
                {
                    float y = r.Y + r.Height / 2f;
                    using (Pen sep = new Pen(Color.FromArgb(236, 231, 222), Math.Max(1f, S(1f))))
                        g.DrawLine(sep, S(14f), y, w - S(14f), y);
                    continue;
                }
                if (en.IsHeader)
                {
                    Gfx.Draw(g, en.Label, _headerFont, new RectangleF(S(16f), r.Y, w - S(30f), r.Height), Palette.Faint, Gfx.SingleLineLeft);
                    continue;
                }

                bool hovered = _entries.IndexOf(en) == _hover;
                if (hovered)
                {
                    Color bg = en.Danger ? Color.FromArgb(252, 236, 232) : Color.FromArgb(244, 240, 232);
                    Gfx.FillRounded(g, bg, new RectangleF(S(6f), r.Y + S(1f), w - S(12f), r.Height - S(2f)), S(9f));
                }

                float cy = r.Y + r.Height / 2f;
                float iconX = S(25f);
                if (en.Kind == MenuActionKind.ToggleComplete)
                    DrawToggleIcon(g, iconX, cy, en.ToggleToComplete);
                else if (en.Kind == MenuActionKind.SetPriority)
                    DrawPriorityDot(g, iconX, cy, en.PriorityArg);
                else if (en.Kind == MenuActionKind.Delete)
                    DrawTrashIcon(g, iconX, cy);

                Color textColor = en.Danger ? Palette.Danger : Palette.Ink;
                Font font = en.Checked ? _boldFont : _font;
                RectangleF textRect = new RectangleF(S(42f), r.Y, w - S(42f) - S(38f), r.Height);
                Gfx.Draw(g, en.Label, font, textRect, textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                if (en.Checked)
                    DrawCheckMark(g, w - S(22f), cy, Palette.Accent);
            }
        }

        private void DrawToggleIcon(Graphics g, float cx, float cy, bool toComplete)
        {
            float r = S(7f);
            using (Pen circle = new Pen(Color.FromArgb(82, 76, 68), S(1.45f)))
                g.DrawEllipse(circle, cx - r, cy - r, r * 2f, r * 2f);
            if (!toComplete) return;
            using (Pen check = new Pen(Palette.Accent, S(1.8f)))
            {
                check.StartCap = LineCap.Round;
                check.EndCap = LineCap.Round;
                check.LineJoin = LineJoin.Round;
                g.DrawLines(check, new PointF[]
                {
                    new PointF(cx - S(3.2f), cy + S(0.1f)),
                    new PointF(cx - S(0.9f), cy + S(2.4f)),
                    new PointF(cx + S(3.5f), cy - S(2.6f))
                });
            }
        }

        private void DrawPriorityDot(Graphics g, float cx, float cy, int p)
        {
            float r = S(4.3f);
            using (SolidBrush b = new SolidBrush(Palette.PriorityText(p)))
                g.FillEllipse(b, cx - r, cy - r, r * 2f, r * 2f);
        }

        private void DrawTrashIcon(Graphics g, float cx, float cy)
        {
            using (Pen pen = new Pen(Palette.Danger, S(1.45f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLine(pen, cx - S(6.5f), cy - S(4.4f), cx + S(6.5f), cy - S(4.4f));
                g.DrawLine(pen, cx - S(2.2f), cy - S(7f), cx + S(2.2f), cy - S(7f));
                RectangleF body = new RectangleF(cx - S(5f), cy - S(2.6f), S(10f), S(10.4f));
                using (GraphicsPath p = Gfx.RoundedRect(body, S(2.6f)))
                    g.DrawPath(pen, p);
                g.DrawLine(pen, cx - S(1.7f), cy + S(0.2f), cx - S(1.7f), cy + S(5.2f));
                g.DrawLine(pen, cx + S(1.7f), cy + S(0.2f), cx + S(1.7f), cy + S(5.2f));
            }
        }

        private void DrawCheckMark(Graphics g, float cx, float cy, Color color)
        {
            using (Pen pen = new Pen(color, S(1.9f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - S(4.2f), cy + S(0.2f)),
                    new PointF(cx - S(1.1f), cy + S(3.2f)),
                    new PointF(cx + S(4.6f), cy - S(3.4f))
                });
            }
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry en = _entries[i];
                if (en.Actionable && en.Rect.Contains(p)) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitTest(e.Location);
            if (h != _hover)
            {
                _hover = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1)
            {
                _hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int h = HitTest(e.Location);
            if (h >= 0) ActivateEntry(h);
        }

        private void MenuKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                CloseMenu();
            }
            else if (e.KeyCode == Keys.Down)
            {
                MoveHover(1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                MoveHover(-1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if (_hover >= 0 && _entries[_hover].Actionable)
                {
                    e.Handled = true;
                    ActivateEntry(_hover);
                }
            }
        }

        private void MoveHover(int dir)
        {
            int i = _hover;
            for (int step = 0; step < _entries.Count; step++)
            {
                i += dir;
                if (i < 0) i = _entries.Count - 1;
                if (i >= _entries.Count) i = 0;
                if (_entries[i].Actionable)
                {
                    _hover = i;
                    Invalidate();
                    return;
                }
            }
        }

        private void ActivateEntry(int index)
        {
            Entry en = _entries[index];
            MenuAction action = new MenuAction { Kind = en.Kind, Priority = en.PriorityArg };
            _closing = true;
            Close();
            Action<MenuAction> handler = ActionChosen;
            if (handler != null) handler(action);
        }

        private void CloseMenu()
        {
            if (_closing) return;
            _closing = true;
            Close();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!_closing && !IsDisposed) CloseMenu();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_font != null) _font.Dispose();
                if (_boldFont != null) _boldFont.Dispose();
                if (_headerFont != null) _headerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}