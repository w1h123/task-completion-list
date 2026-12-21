using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace HuaDiao
{
    public partial class MainForm : Form
    {
        private const int WmNcHitTest = 0x0084;
        private const int HtClient = 1;
        private const int HtCaption = 2;
        private const float LogicalW = 600f;
        private const float LogicalH = 720f;
        private const float SlashMs = 320f;
        private const float SlashHoldMs = 140f;
        private const float TipDelayMs = 450f;

        private class SlashAnim
        {
            public long StartMs;
        }

        private class ToastState
        {
            public string Message;
            public string ActionLabel;
            public Action Action;
            public long ExpireMs;
            public bool IsError;
        }

        private readonly TaskStore _store;
        private readonly AppState _state;
        private readonly float _s;
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly Timer _timer = new Timer();
        private readonly List<TaskItem> _visible = new List<TaskItem>();
        private readonly Dictionary<string, SlashAnim> _slash = new Dictionary<string, SlashAnim>();
        private readonly Dictionary<string, bool> _titleTruncated = new Dictionary<string, bool>();

        private PlaceholderTextBox _input;
        private string _tipRowId;
        private long _tipHoverStartMs;
        private bool _tipVisible;
        private string _loadWarning;
        private TaskFilter _filter = TaskFilter.All;
        private int _priority = 1;
        private float _scroll;
        private bool _saveOk = true;
        private bool _closingApp;

        private int _hoverRow = -1;
        private int _hoverTab = -1;
        private int _hoverPrio = -1;
        private bool _hoverAdd;
        private bool _hoverMin;
        private bool _hoverClose;
        private bool _hoverUndo;
        private bool _hoverThumb;

        private bool _dragThumb;
        private float _dragStartY;
        private float _dragStartScroll;

        private string _recentTaskId;
        private long _recentUntil;
        private ToastState _toast;
        private RectangleF _toastActionRect = RectangleF.Empty;

        private TaskMenu _menu;
        private string _menuTaskId;

        public MainForm()
        {
            _store = new TaskStore(null);
            using (Graphics sys = Graphics.FromHwnd(IntPtr.Zero))
                _s = Math.Max(1f, sys.DpiX / 96f);

            _clock.Start();
            string warning;
            _state = _store.Load(out warning);
            _loadWarning = warning;

            InitializeFonts();

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = true;
            MinimizeBox = true;
            MaximizeBox = false;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            BackColor = Palette.Bg;
            Text = "划掉 · 任务清单";
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            InitInput();

            _timer.Interval = 15;
            _timer.Tick += delegate { UpdateAnimations(); };

            SetupWindowGeometry();
            RebuildVisible(false);
        }

        // ---------- 尺寸与布局 ----------

        private float S(float v)
        {
            return v * _s;
        }

        private float ContentW
        {
            get { return ClientSize.Width - S(60f); }
        }

        private float FooterTop
        {
            get { return ClientSize.Height - S(44f); }
        }

        private float RowH
        {
            get { return S(64f); }
        }

        private float RowGap
        {
            get { return S(10f); }
        }

        private RectangleF GetComposerRect()
        {
            return new RectangleF(S(30f), S(150f), ContentW, S(56f));
        }

        private RectangleF GetAddRect()
        {
            RectangleF c = GetComposerRect();
            return new RectangleF(c.Right - S(10f) - S(72f), c.Y + S(10f), S(72f), S(36f));
        }

        private RectangleF GetPriorityGroupRect()
        {
            RectangleF a = GetAddRect();
            return new RectangleF(a.X - S(10f) - S(120f), a.Y, S(120f), S(36f));
        }

        private RectangleF GetPrioritySegRect(int i)
        {
            RectangleF g = GetPriorityGroupRect();
            float pad = S(3f), gap = S(2f);
            float w = (g.Width - pad * 2f - gap * 2f) / 3f;
            return new RectangleF(g.X + pad + i * (w + gap), g.Y + pad, w, g.Height - pad * 2f);
        }

        private RectangleF GetInputRect()
        {
            RectangleF c = GetComposerRect();
            RectangleF g = GetPriorityGroupRect();
            float x = c.X + S(18f);
            float right = g.X - S(12f) - S(46f);
            return new RectangleF(x, c.Y + S(14f), right - x, S(28f));
        }

        private RectangleF GetKeyHintRect()
        {
            RectangleF input = GetInputRect();
            return new RectangleF(input.Right + S(8f), input.Y + S(4f), S(38f), input.Height - S(8f));
        }

        private RectangleF GetTabRect(int i)
        {
            return new RectangleF(S(30f + 82f * i), S(221f), S(82f), S(30f));
        }

        private RectangleF GetListViewport()
        {
            return new RectangleF(S(30f), S(262f), ContentW, FooterTop - S(10f) - S(262f));
        }

        private RectangleF GetMinRect()
        {
            return new RectangleF(ClientSize.Width - S(88f), S(9f), S(34f), S(34f));
        }

        private RectangleF GetCloseRect()
        {
            return new RectangleF(ClientSize.Width - S(50f), S(9f), S(34f), S(34f));
        }

        private RectangleF GetRowRect(int index)
        {
            RectangleF vp = GetListViewport();
            float y = vp.Top + index * (RowH + RowGap) - _scroll;
            return new RectangleF(S(30f), y, ContentW, RowH);
        }

        private float ContentHeight
        {
            get
            {
                if (_visible.Count == 0) return 0f;
                return _visible.Count * RowH + (_visible.Count - 1) * RowGap;
            }
        }

        private float MaxScroll
        {
            get { return Math.Max(0f, ContentHeight - GetListViewport().Height); }
        }

        private void ClampScroll()
        {
            if (_scroll < 0f) _scroll = 0f;
            float m = MaxScroll;
            if (_scroll > m) _scroll = m;
        }

        private void SnapScrollToRow()
        {
            if (_scroll > 0.5f)
            {
                float pitch = RowH + RowGap;
                _scroll = (float)Math.Round(_scroll / pitch) * pitch;
            }
            ClampScroll();
        }

        private RectangleF GetScrollThumbVisual()
        {
            float max = MaxScroll;
            if (max <= 0.5f) return RectangleF.Empty;
            RectangleF vp = GetListViewport();
            float content = ContentHeight;
            float trackTop = vp.Top + S(2f);
            float trackH = vp.Height - S(4f);
            float thumbH = Math.Max(S(42f), trackH * Math.Min(1f, vp.Height / content));
            float ratio = Math.Max(0f, Math.Min(1f, _scroll / max));
            float y = trackTop + (trackH - thumbH) * ratio;
            return new RectangleF(ClientSize.Width - S(18f), y, S(4f), thumbH);
        }

        private RectangleF GetScrollThumbHit()
        {
            RectangleF v = GetScrollThumbVisual();
            if (v.IsEmpty) return RectangleF.Empty;
            return new RectangleF(v.X - S(5f), v.Y - S(2f), v.Width + S(10f), v.Height + S(4f));
        }

        private void SetupWindowGeometry()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            float logicalH = LogicalH;
            float maxLogicalH = wa.Height / _s - 16f;
            if (logicalH > maxLogicalH) logicalH = Math.Max(560f, maxLogicalH);
            int w = (int)Math.Round(LogicalW * _s);
            int h = (int)Math.Round(logicalH * _s);
            ClientSize = new Size(w, h);

            bool placed = false;
            if (_state.HasWindowPos)
            {
                Rectangle cand = new Rectangle(_state.WindowX, _state.WindowY, w, h);
                foreach (Screen sc in Screen.AllScreens)
                {
                    Rectangle inter = Rectangle.Intersect(sc.WorkingArea, cand);
                    if (inter.Width >= 160 && inter.Height >= 100 &&
                        cand.Y >= sc.WorkingArea.Top - 2 && cand.Y + 60 <= sc.WorkingArea.Bottom)
                    {
                        Location = new Point(cand.X, cand.Y);
                        placed = true;
                        break;
                    }
                }
            }
            if (!placed)
                Location = new Point(wa.Left + (wa.Width - w) / 2, wa.Top + (wa.Height - h) / 2);
        }

        // ---------- 初始化 ----------

        private void InitInput()
        {
            _input = new PlaceholderTextBox();
            _input.Placeholder = "写下接下来要做的事…";
            _input.PlaceholderColor = Palette.Placeholder;
            _input.BorderStyle = BorderStyle.None;
            _input.BackColor = Palette.Surface;
            _input.ForeColor = Palette.Ink;
            _input.Font = _fInput;
            _input.MaxLength = 80;
            _input.AutoSize = false;
            _input.TabStop = true;
            _input.ShortcutsEnabled = true;
            _input.KeyDown += InputKeyDown;
            _input.TextChanged += delegate { Invalidate(); };
            _input.GotFocus += delegate { Invalidate(); };
            _input.LostFocus += delegate { Invalidate(); };
            Controls.Add(_input);
            UpdateInputBounds();
        }

        private void UpdateInputBounds()
        {
            if (_input == null) return;
            RectangleF r = GetInputRect();
            _input.SetBounds(
                (int)Math.Round(r.X), (int)Math.Round(r.Y),
                (int)Math.Round(r.Width), (int)Math.Round(r.Height));
        }

        // ---------- 窗口消息与生命周期 ----------

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.ApplyWindowChrome(Handle, true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateInputBounds();
            _input.Focus();
            if (!string.IsNullOrEmpty(_loadWarning))
                ShowToast(_loadWarning, null, null, 6000, true);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_input != null) UpdateInputBounds();
            ClampScroll();
            Invalidate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _closingApp = true;
            _timer.Stop();
            if (_menu != null)
            {
                TaskMenu m = _menu;
                _menu = null;
                m.Close();
            }
            if (WindowState == FormWindowState.Normal)
            {
                _state.WindowX = Location.X;
                _state.WindowY = Location.Y;
                _state.HasWindowPos = true;
                string err;
                _store.Save(_state, out err);
            }
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmNcHitTest)
            {
                base.WndProc(ref m);
                if ((int)m.Result == HtClient)
                {
                    long lp = m.LParam.ToInt64();
                    int sx = unchecked((short)(lp & 0xFFFF));
                    int sy = unchecked((short)((lp >> 16) & 0xFFFF));
                    Point p = PointToClient(new Point(sx, sy));
                    if (p.Y >= 0 && p.Y <= (int)Math.Round(S(54f)) &&
                        p.X >= 0 && p.X < ClientSize.Width)
                    {
                        if (!GetMinRect().Contains(p) && !GetCloseRect().Contains(p))
                            m.Result = (IntPtr)HtCaption;
                    }
                }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                DisposeFonts();
            }
            base.Dispose(disposing);
        }

        // ---------- 数据操作 ----------

        private static string PriorityName(int p)
        {
            if (p == 0) return "高";
            if (p == 2) return "低";
            return "中";
        }

        private TaskItem FindTask(string id)
        {
            for (int i = 0; i < _state.Tasks.Count; i++)
                if (_state.Tasks[i].Id == id) return _state.Tasks[i];
            return null;
        }

        private bool MatchesFilter(TaskItem t)
        {
            if (_filter == TaskFilter.All) return true;
            if (_filter == TaskFilter.Pending) return !t.Completed;
            return t.Completed;
        }

        private static int CompareTasks(TaskItem a, TaskItem b)
        {
            int c = a.Completed.CompareTo(b.Completed);
            if (c != 0) return c;
            if (!a.Completed)
            {
                c = a.Priority.CompareTo(b.Priority);
                if (c != 0) return c;
                c = b.CreatedAt.CompareTo(a.CreatedAt);
                if (c != 0) return c;
            }
            else
            {
                c = b.CompletedAt.CompareTo(a.CompletedAt);
                if (c != 0) return c;
            }
            return string.CompareOrdinal(b.Id, a.Id);
        }

        private void RebuildVisible(bool preserveScroll)
        {
            List<TaskItem> list = new List<TaskItem>();
            for (int i = 0; i < _state.Tasks.Count; i++)
                if (MatchesFilter(_state.Tasks[i])) list.Add(_state.Tasks[i]);
            list.Sort(CompareTasks);
            _visible.Clear();
            _visible.AddRange(list);
            if (!preserveScroll) _scroll = 0f;
            ClampScroll();
            _titleTruncated.Clear();
            _tipRowId = null;
            _tipVisible = false;
        }

        private void SaveState()
        {
            string error;
            bool ok = _store.Save(_state, out error);
            bool changed = ok != _saveOk;
            _saveOk = ok;
            if (!ok && changed && !_closingApp)
                ShowToast("保存失败，请检查磁盘空间或权限", null, null, 6000, true);
            if (changed) Invalidate();
        }

        private void AddTask()
        {
            string raw = _input.Text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            if (raw.Length == 0)
            {
                _input.Focus();
                return;
            }
            if (raw.Length > 80) raw = raw.Substring(0, 80);

            TaskItem t = new TaskItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Title = raw,
                Priority = _priority,
                Completed = false,
                CreatedAt = TaskStore.NowMs(),
                CompletedAt = 0
            };
            _state.Tasks.Add(t);

            _input.Text = string.Empty;
            _priority = 1;
            if (_filter == TaskFilter.Completed) _filter = TaskFilter.All;

            SaveState();
            RebuildVisible(false);
            int idx = _visible.IndexOf(t);
            if (idx >= 0) EnsureVisible(idx);
            _hoverRow = -1;
            _recentTaskId = t.Id;
            _recentUntil = _clock.ElapsedMilliseconds + 900;
            EnsureTimer();
            _input.Focus();
            Invalidate();
        }

        private void SetFilter(TaskFilter f)
        {
            if (_filter == f) return;
            _filter = f;
            RebuildVisible(false);
            _hoverRow = -1;
            _hoverTab = -1;
            HideHoverTip();
            Invalidate();
        }

        private void SetPriority(int p)
        {
            if (p < 0 || p > 2) return;
            _priority = p;
            Invalidate();
        }

        private void SetCompleted(TaskItem t, bool completed)
        {
            if (t == null || t.Completed == completed) return;
            if (completed)
            {
                t.Completed = true;
                t.CompletedAt = TaskStore.NowMs();
                _slash[t.Id] = new SlashAnim { StartMs = _clock.ElapsedMilliseconds };
                if (_recentTaskId == t.Id) _recentTaskId = null;
                SaveState();
                EnsureTimer();
                Invalidate();
            }
            else
            {
                t.Completed = false;
                t.CompletedAt = 0;
                _slash.Remove(t.Id);
                SaveState();
                RebuildVisible(true);
                SnapScrollToRow();
                int idx = _visible.IndexOf(t);
                if (idx >= 0) EnsureVisible(idx);
                _hoverRow = -1;
                Invalidate();
            }
        }

        private void DeleteTask(TaskItem t)
        {
            if (t == null) return;
            _slash.Remove(t.Id);
            if (_recentTaskId == t.Id) _recentTaskId = null;
            _state.Tasks.Remove(t);
            SaveState();
            RebuildVisible(true);
            SnapScrollToRow();
            _hoverRow = -1;
            HideHoverTip();
            string label = t.Title.Length > 11 ? t.Title.Substring(0, 11) + "…" : t.Title;
            TaskItem deleted = t;
            ShowToast("已删除「" + label + "」", "撤销", delegate { UndoDelete(deleted); }, 6000, false);
            Invalidate();
        }

        private void UndoDelete(TaskItem t)
        {
            if (t == null || FindTask(t.Id) != null) return;
            _state.Tasks.Add(t);
            bool visibleInFilter = (_filter == TaskFilter.All) ||
                (_filter == TaskFilter.Pending && !t.Completed) ||
                (_filter == TaskFilter.Completed && t.Completed);
            if (!visibleInFilter) _filter = TaskFilter.All;
            SaveState();
            RebuildVisible(true);
            SnapScrollToRow();
            int idx = _visible.IndexOf(t);
            if (idx >= 0) EnsureVisible(idx);
            _hoverRow = -1;
            Invalidate();
            ShowToast("已恢复任务", null, null, 1700, false);
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= _visible.Count) return;
            RectangleF vp = GetListViewport();
            float pitch = RowH + RowGap;
            float top = index * pitch;
            float bottom = top + RowH;
            if (top < _scroll) _scroll = top;
            else if (bottom + RowGap > _scroll + vp.Height) _scroll = bottom + RowGap - vp.Height;
            ClampScroll();
        }

        // ---------- 提示条与计时动画 ----------

        private void EnsureTimer()
        {
            if (!_timer.Enabled) _timer.Start();
        }

        private void ShowToast(string message, string actionLabel, Action action, long durationMs, bool isError)
        {
            _toast = new ToastState
            {
                Message = message,
                ActionLabel = actionLabel,
                Action = action,
                ExpireMs = _clock.ElapsedMilliseconds + durationMs,
                IsError = isError
            };
            _toastActionRect = RectangleF.Empty;
            EnsureTimer();
            Invalidate();
        }

        private void InvokeToastAction()
        {
            if (_toast == null || _toast.Action == null) return;
            Action action = _toast.Action;
            _toast = null;
            _toastActionRect = RectangleF.Empty;
            Invalidate();
            action();
        }

        private void UpdateAnimations()
        {
            long now = _clock.ElapsedMilliseconds;
            bool dirty = false;

            if (_slash.Count > 0)
            {
                List<string> finished = null;
                foreach (KeyValuePair<string, SlashAnim> kv in _slash)
                {
                    TaskItem t = FindTask(kv.Key);
                    if (t == null || !t.Completed)
                    {
                        if (finished == null) finished = new List<string>();
                        finished.Add(kv.Key);
                    }
                    else if (now - kv.Value.StartMs >= (long)(SlashMs + SlashHoldMs))
                    {
                        if (finished == null) finished = new List<string>();
                        finished.Add(kv.Key);
                    }
                }
                if (finished != null)
                {
                    bool anyCompleted = false;
                    for (int i = 0; i < finished.Count; i++)
                    {
                        TaskItem t = FindTask(finished[i]);
                        if (t != null && t.Completed) anyCompleted = true;
                        _slash.Remove(finished[i]);
                    }
                    if (anyCompleted)
                    {
                        RebuildVisible(true);
                        SnapScrollToRow();
                        _hoverRow = -1;
                    }
                }
                dirty = true;
            }

            if (_recentTaskId != null && now >= _recentUntil)
            {
                _recentTaskId = null;
                dirty = true;
            }
            if (_toast != null && now >= _toast.ExpireMs)
            {
                _toast = null;
                _toastActionRect = RectangleF.Empty;
                dirty = true;
            }

            bool keepTipTimer = false;
            if (_tipRowId != null)
            {
                bool still = _hoverRow >= 0 && _hoverRow < _visible.Count && _visible[_hoverRow].Id == _tipRowId;
                if (!still)
                {
                    _tipRowId = null;
                    _tipVisible = false;
                    dirty = true;
                }
                else if (!_tipVisible)
                {
                    if (now - _tipHoverStartMs >= (long)TipDelayMs)
                    {
                        _tipVisible = true;
                        dirty = true;
                    }
                    else
                    {
                        keepTipTimer = true;
                    }
                }
            }

            if (dirty) Invalidate();
            if (_slash.Count == 0 && _toast == null && _recentTaskId == null && !keepTipTimer) _timer.Stop();
        }

        // ---------- 右键菜单 ----------

        private void ShowTaskMenu(TaskItem task, Point screenPt)
        {
            if (task == null) return;
            if (_menu != null)
            {
                TaskMenu old = _menu;
                _menu = null;
                old.Close();
            }
            TaskMenu menu = new TaskMenu(task, _s);
            _menu = menu;
            _menuTaskId = task.Id;
            menu.ActionChosen += delegate(MenuAction action) { HandleMenuAction(task.Id, action); };
            menu.FormClosed += delegate
            {
                if (ReferenceEquals(_menu, menu))
                {
                    _menu = null;
                    _menuTaskId = null;
                    Invalidate();
                }
            };

            Rectangle wa = Screen.FromPoint(screenPt).WorkingArea;
            int gap = (int)Math.Round(S(3f));
            int edge = (int)Math.Round(S(6f));
            int x = screenPt.X + gap;
            int y = screenPt.Y + gap;
            if (x + menu.Width > wa.Right - edge) x = wa.Right - edge - menu.Width;
            if (y + menu.Height > wa.Bottom - edge) y = wa.Bottom - edge - menu.Height;
            if (x < wa.Left + edge) x = wa.Left + edge;
            if (y < wa.Top + edge) y = wa.Top + edge;
            menu.Location = new Point(x, y);

            HideHoverTip();
            menu.Show(this);
            Invalidate();
        }

        private void HandleMenuAction(string taskId, MenuAction action)
        {
            TaskItem t = FindTask(taskId);
            if (t == null || action == null) return;
            if (action.Kind == MenuActionKind.ToggleComplete)
            {
                SetCompleted(t, !t.Completed);
            }
            else if (action.Kind == MenuActionKind.SetPriority)
            {
                if (t.Priority != action.Priority)
                {
                    t.Priority = action.Priority;
                    SaveState();
                    RebuildVisible(true);
                    SnapScrollToRow();
                    int idx = _visible.IndexOf(t);
                    if (idx >= 0) EnsureVisible(idx);
                    _hoverRow = -1;
                    Invalidate();
                }
            }
            else if (action.Kind == MenuActionKind.Delete)
            {
                DeleteTask(t);
            }
        }

        // ---------- 鼠标、键盘交互 ----------

        private int HitTestRow(Point p)
        {
            RectangleF vp = GetListViewport();
            if (!vp.Contains(p)) return -1;
            for (int i = 0; i < _visible.Count; i++)
            {
                RectangleF r = GetRowRect(i);
                if (r.Top > vp.Bottom) break;
                if (p.X >= r.Left && p.X <= r.Right && p.Y >= r.Top && p.Y <= r.Bottom)
                    return i;
            }
            return -1;
        }

        private int HitTestTab(Point p)
        {
            for (int i = 0; i < 3; i++)
                if (GetTabRect(i).Contains(p)) return i;
            return -1;
        }

        private int HitTestPrioritySeg(Point p)
        {
            for (int i = 0; i < 3; i++)
                if (GetPrioritySegRect(i).Contains(p)) return i;
            return -1;
        }

        private bool CanAdd
        {
            get { return _input != null && _input.Text.Trim().Length > 0; }
        }

        private bool HitTestUndo(Point p)
        {
            return _toast != null && _toast.Action != null && !_toastActionRect.IsEmpty && _toastActionRect.Contains(p);
        }

        private void HideHoverTip()
        {
            if (_tipRowId == null && !_tipVisible) return;
            _tipRowId = null;
            _tipVisible = false;
            Invalidate();
        }

        private void UpdateHoverTip(int row)
        {
            string id = null;
            if (row >= 0 && row < _visible.Count)
            {
                TaskItem t = _visible[row];
                bool truncated;
                if (_titleTruncated.TryGetValue(t.Id, out truncated) && truncated) id = t.Id;
            }
            if (id == _tipRowId)
            {
                if (id == null && _tipVisible)
                {
                    _tipVisible = false;
                    Invalidate();
                }
                return;
            }
            bool wasVisible = _tipVisible;
            _tipRowId = id;
            _tipHoverStartMs = _clock.ElapsedMilliseconds;
            _tipVisible = false;
            if (id != null) EnsureTimer();
            if (wasVisible || id != null) Invalidate();
        }

        private void UpdateHover(Point p)
        {
            int row = HitTestRow(p);
            int tab = HitTestTab(p);
            int prio = HitTestPrioritySeg(p);
            bool add = GetAddRect().Contains(p) && CanAdd;
            bool min = GetMinRect().Contains(p);
            bool close = GetCloseRect().Contains(p);
            bool undo = HitTestUndo(p);
            bool thumb = MaxScroll > 0.5f && GetScrollThumbHit().Contains(p);

            Cursor wanted = Cursors.Default;
            if (tab >= 0 || prio >= 0 || add || min || close || undo) wanted = Cursors.Hand;
            else if (thumb) wanted = Cursors.SizeNS;
            else if (GetAddRect().Contains(p)) wanted = Cursors.Default;
            else if (GetComposerRect().Contains(p)) wanted = Cursors.IBeam;

            bool changed = row != _hoverRow || tab != _hoverTab || prio != _hoverPrio ||
                add != _hoverAdd || min != _hoverMin || close != _hoverClose ||
                undo != _hoverUndo || thumb != _hoverThumb;

            _hoverRow = row;
            _hoverTab = tab;
            _hoverPrio = prio;
            _hoverAdd = add;
            _hoverMin = min;
            _hoverClose = close;
            _hoverUndo = undo;
            _hoverThumb = thumb;

            if (Cursor != wanted) Cursor = wanted;
            UpdateHoverTip(row);
            if (changed) Invalidate();
        }

        private void ResetHover()
        {
            _hoverRow = -1;
            _hoverTab = -1;
            _hoverPrio = -1;
            _hoverAdd = false;
            _hoverMin = false;
            _hoverClose = false;
            _hoverUndo = false;
            _hoverThumb = false;
            _tipRowId = null;
            _tipVisible = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragThumb)
            {
                float trackH = GetListViewport().Height - S(4f);
                RectangleF visual = GetScrollThumbVisual();
                float range = trackH - visual.Height;
                if (range > 1f)
                {
                    float dy = e.Y - _dragStartY;
                    _scroll = _dragStartScroll + dy / range * MaxScroll;
                    ClampScroll();
                    Invalidate();
                }
                return;
            }
            UpdateHover(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_dragThumb) ResetHover();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (MaxScroll > 0.5f && GetScrollThumbHit().Contains(e.Location))
            {
                _dragThumb = true;
                _dragStartY = e.Y;
                _dragStartScroll = _scroll;
                Capture = true;
                Cursor = Cursors.SizeNS;
                HideHoverTip();
                return;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right)
            {
                int row = HitTestRow(e.Location);
                if (row >= 0 && row < _visible.Count)
                    ShowTaskMenu(_visible[row], PointToScreen(e.Location));
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            if (_dragThumb)
            {
                _dragThumb = false;
                Capture = false;
                UpdateHover(e.Location);
                return;
            }

            Point p = e.Location;
            if (HitTestUndo(p))
            {
                InvokeToastAction();
                return;
            }

            int tab = HitTestTab(p);
            if (tab >= 0)
            {
                SetFilter((TaskFilter)tab);
                return;
            }

            int prio = HitTestPrioritySeg(p);
            if (prio >= 0)
            {
                SetPriority(prio);
                _input.Focus();
                return;
            }

            if (GetAddRect().Contains(p))
            {
                AddTask();
                return;
            }

            if (GetMinRect().Contains(p))
            {
                HideHoverTip();
                WindowState = FormWindowState.Minimized;
                return;
            }

            if (GetCloseRect().Contains(p))
            {
                Close();
                return;
            }

            if (GetComposerRect().Contains(p))
            {
                _input.Focus();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            HandleWheel(e.Delta);
        }

        private void HandleWheel(int delta)
        {
            if (MaxScroll <= 0.5f) return;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0) lines = 3;
            float step = S(24.5f) * lines;
            _scroll -= (delta / 120f) * step;
            ClampScroll();
            _hoverRow = -1;
            _hoverThumb = false;
            _tipRowId = null;
            _tipVisible = false;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode == Keys.N)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                _input.Focus();
                _input.SelectAll();
            }
        }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                // 正在用输入法拼写时，回车属于输入法（关闭候选框），不能拿来提交任务
                if (_input.IsComposing) return;
                e.Handled = true;
                e.SuppressKeyPress = true;
                AddTask();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (_input.IsComposing) return;
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (_input.Text.Length > 0) _input.Text = string.Empty;
            }
        }
    }
}