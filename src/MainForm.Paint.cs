using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace HuaDiao
{
    public partial class MainForm
    {
        private Font _fBrand, _fBrandSub, _fDate, _fHeading, _fInput;
        private Font _fSeg, _fSegNormal, _fBtn, _fTab, _fTabBold, _fCount;
        private Font _fTitle, _fPill, _fMeta, _fFooter, _fRingNum, _fRingLabel;
        private Font _fEmptyTitle, _fEmptySub, _fToast, _fToastAction, _fKeyHint, _fTip;

        private void InitializeFonts()
        {
            string yahei = "Microsoft YaHei UI";
            string heading = yahei;
            try
            {
                foreach (FontFamily ff in FontFamily.Families)
                {
                    if (ff.Name == "华文中宋" || ff.Name == "STZhongsong")
                    {
                        heading = ff.Name;
                        break;
                    }
                }
            }
            catch
            {
            }

            _fBrand = new Font(yahei, 11.5f, FontStyle.Bold, GraphicsUnit.Point);
            _fBrandSub = new Font(yahei, 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _fDate = new Font(yahei, 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _fHeading = new Font(heading, 22.5f, FontStyle.Regular, GraphicsUnit.Point);
            _fInput = new Font(yahei, 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _fSeg = new Font(yahei, 9f, FontStyle.Bold, GraphicsUnit.Point);
            _fSegNormal = new Font(yahei, 9f, FontStyle.Regular, GraphicsUnit.Point);
            _fBtn = new Font(yahei, 9.7f, FontStyle.Bold, GraphicsUnit.Point);
            _fTab = new Font(yahei, 9.7f, FontStyle.Regular, GraphicsUnit.Point);
            _fTabBold = new Font(yahei, 9.7f, FontStyle.Bold, GraphicsUnit.Point);
            _fCount = new Font(yahei, 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _fTitle = new Font(yahei, 10.8f, FontStyle.Regular, GraphicsUnit.Point);
            _fPill = new Font(yahei, 8.2f, FontStyle.Bold, GraphicsUnit.Point);
            _fMeta = new Font(yahei, 8.1f, FontStyle.Regular, GraphicsUnit.Point);
            _fFooter = new Font(yahei, 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _fRingNum = new Font(yahei, 10.2f, FontStyle.Bold, GraphicsUnit.Point);
            _fRingLabel = new Font(yahei, 7.3f, FontStyle.Regular, GraphicsUnit.Point);
            _fEmptyTitle = new Font(yahei, 11.5f, FontStyle.Bold, GraphicsUnit.Point);
            _fEmptySub = new Font(yahei, 9.2f, FontStyle.Regular, GraphicsUnit.Point);
            _fToast = new Font(yahei, 9.1f, FontStyle.Regular, GraphicsUnit.Point);
            _fToastAction = new Font(yahei, 9.1f, FontStyle.Bold, GraphicsUnit.Point);
            _fKeyHint = new Font("Segoe UI", 7.2f, FontStyle.Regular, GraphicsUnit.Point);
            _fTip = new Font(yahei, 9f, FontStyle.Regular, GraphicsUnit.Point);
        }

        private void DisposeFonts()
        {
            Font[] all = new Font[]
            {
                _fBrand, _fBrandSub, _fDate, _fHeading, _fInput, _fSeg, _fSegNormal, _fBtn,
                _fTab, _fTabBold, _fCount, _fTitle, _fPill, _fMeta, _fFooter, _fRingNum,
                _fRingLabel, _fEmptyTitle, _fEmptySub, _fToast, _fToastAction, _fKeyHint, _fTip
            };
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) all[i].Dispose();
            }
        }

        // ---------- 总绘制入口 ----------

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Gfx.HighQuality(g);
            DrawBackground(g);
            DrawChrome(g);
            DrawHeader(g);
            DrawComposer(g);
            DrawTabs(g);
            DrawList(g);
            DrawFooter(g);
            DrawHoverTip(g);
            DrawToast(g);
        }

        private void DrawBackground(Graphics g)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, ClientSize.Width, ClientSize.Height),
                Palette.BgTop, Palette.BgBottom, 90f))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
        }

        // ---------- 标题栏 ----------

        private void DrawChrome(Graphics g)
        {
            RectangleF logo = new RectangleF(S(30f), S(14f), S(26f), S(26f));
            Gfx.DrawBrandMark(g, logo);

            Gfx.Draw(g, "划掉", _fBrand, new RectangleF(S(65f), S(12f), S(60f), S(30f)),
                Palette.Ink, Gfx.SingleLineLeft);
            Size brandSize = Gfx.Measure(g, "划掉", _fBrand, TextFormatFlags.Left);
            float subX = S(65f) + brandSize.Width + S(9f);
            Gfx.Draw(g, "任务清单", _fBrandSub, new RectangleF(subX, S(14f), S(100f), S(28f)),
                Palette.Faint, Gfx.SingleLineLeft);

            RectangleF min = GetMinRect();
            RectangleF close = GetCloseRect();
            if (_hoverMin)
                Gfx.FillRounded(g, Color.FromArgb(236, 231, 221), min, S(9f));
            if (_hoverClose)
                Gfx.FillRounded(g, Palette.Danger, close, S(9f));

            Color iconColor = _hoverClose ? Palette.ToastText : Palette.InkSoft;
            float mcx = min.X + min.Width / 2f;
            float mcy = min.Y + min.Height / 2f;
            using (Pen p = new Pen(iconColor, S(1.45f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, mcx - S(5f), mcy, mcx + S(5f), mcy);
            }

            float ccx = close.X + close.Width / 2f;
            float ccy = close.Y + close.Height / 2f;
            using (Pen p = new Pen(iconColor, S(1.45f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, ccx - S(4.2f), ccy - S(4.2f), ccx + S(4.2f), ccy + S(4.2f));
                g.DrawLine(p, ccx + S(4.2f), ccy - S(4.2f), ccx - S(4.2f), ccy + S(4.2f));
            }
        }

        // ---------- 日期、标题与进度环 ----------

        private void DrawHeader(Graphics g)
        {
            DateTime now = DateTime.Now;
            string[] weekdays = { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };
            string dateText = now.ToString("yyyy年M月d日", CultureInfo.InvariantCulture) +
                "  ·  " + weekdays[(int)now.DayOfWeek];

            Gfx.Draw(g, dateText, _fDate, new RectangleF(S(30f), S(64f), S(380f), S(22f)),
                Palette.Muted, Gfx.SingleLineLeft);
            Gfx.Draw(g, "接下来要做的事", _fHeading, new RectangleF(S(29f), S(83f), S(430f), S(52f)),
                Palette.Ink, Gfx.SingleLineLeft);

            int total = _state.Tasks.Count;
            int done = 0;
            for (int i = 0; i < _state.Tasks.Count; i++)
                if (_state.Tasks[i].Completed) done++;

            RectangleF ring = new RectangleF(ClientSize.Width - S(30f) - S(64f), S(69f), S(64f), S(64f));
            float cx = ring.X + ring.Width / 2f;
            float cy = ring.Y + ring.Height / 2f;
            float rad = S(27.5f);

            using (Pen track = new Pen(Palette.RingTrack, S(4.6f)))
            {
                track.StartCap = LineCap.Round;
                track.EndCap = LineCap.Round;
                g.DrawEllipse(track, cx - rad, cy - rad, rad * 2f, rad * 2f);
            }
            if (total > 0 && done > 0)
            {
                using (Pen arc = new Pen(Palette.Accent, S(4.6f)))
                {
                    arc.StartCap = LineCap.Round;
                    arc.EndCap = LineCap.Round;
                    if (done >= total)
                        g.DrawEllipse(arc, cx - rad, cy - rad, rad * 2f, rad * 2f);
                    else
                        g.DrawArc(arc, cx - rad, cy - rad, rad * 2f, rad * 2f, -90f, 360f * done / total);
                }
            }

            string fraction = total == 0 ? "—" : done + "/" + total;
            Gfx.Draw(g, fraction, _fRingNum, new RectangleF(ring.X, ring.Y + S(14f), ring.Width, S(20f)),
                Palette.Ink, Gfx.SingleLineCenter);
            Gfx.Draw(g, "已完成", _fRingLabel, new RectangleF(ring.X, ring.Y + S(35f), ring.Width, S(14f)),
                Palette.Muted, Gfx.SingleLineCenter);
        }

        // ---------- 添加任务栏 ----------

        private void DrawComposer(Graphics g)
        {
            RectangleF c = GetComposerRect();
            Gfx.DrawSoftShadow(g, c, S(16f), 0.9f);

            Gfx.FillRounded(g, Palette.Surface, c, S(16f));
            bool focused = _input != null && _input.Focused;
            Color borderColor = focused ? Palette.InkSoft : Palette.Line;
            float bw = focused ? S(1.35f) : Math.Max(1f, S(1f));
            using (Pen border = new Pen(borderColor, bw))
                Gfx.DrawRounded(g, border, c, S(16f));

            // Enter 键帽提示
            RectangleF hint = GetKeyHintRect();
            Gfx.FillRounded(g, Color.FromArgb(250, 247, 241), hint, S(6f));
            using (Pen hp = new Pen(Color.FromArgb(232, 226, 216), Math.Max(1f, S(1f))))
                Gfx.DrawRounded(g, hp, hint, S(6f));
            Gfx.Draw(g, "Enter", _fKeyHint, hint, Color.FromArgb(182, 173, 159), Gfx.SingleLineCenter);

            // 优先级分段选择
            RectangleF grp = GetPriorityGroupRect();
            Gfx.FillRounded(g, Palette.GroupBg, grp, S(11f));
            string[] names = { "高", "中", "低" };
            for (int i = 0; i < 3; i++)
            {
                RectangleF seg = GetPrioritySegRect(i);
                bool selected = _priority == i;
                if (selected)
                {
                    Gfx.FillRounded(g, Palette.PriorityBg(i), seg, S(8f));
                    using (Pen sb = new Pen(Palette.PriorityBorder(i), Math.Max(1f, S(1f))))
                        Gfx.DrawRounded(g, sb, seg, S(8f));
                }
                else if (_hoverPrio == i)
                {
                    Gfx.FillRounded(g, Color.FromArgb(36, 255, 255, 255), seg, S(8f));
                }
                Color tc;
                if (selected) tc = Palette.PriorityText(i);
                else if (_hoverPrio == i) tc = Gfx.Blend(Palette.PrioritySoftText(i), Palette.PriorityText(i), 0.55f);
                else tc = Palette.PrioritySoftText(i);
                Gfx.Draw(g, names[i], selected ? _fSeg : _fSegNormal, seg, tc, Gfx.SingleLineCenter);
            }

            // 添加按钮
            RectangleF add = GetAddRect();
            bool canAdd = CanAdd;
            Color bg = canAdd ? (_hoverAdd ? Palette.InkHover : Palette.Ink) : Palette.DisabledBg;
            Color fg = canAdd ? Color.FromArgb(255, 253, 248) : Palette.DisabledText;
            Gfx.FillRounded(g, bg, add, S(11f));
            Gfx.Draw(g, "添加", _fBtn, add, fg, Gfx.SingleLineCenter);
        }

        // ---------- 筛选标签 ----------

        private void DrawTabs(Graphics g)
        {
            string[] names = { "全部", "待办", "已完成" };
            int total = _state.Tasks.Count;
            int done = 0;
            for (int i = 0; i < _state.Tasks.Count; i++)
                if (_state.Tasks[i].Completed) done++;
            int[] counts = { total, total - done, done };

            for (int i = 0; i < 3; i++)
            {
                RectangleF r = GetTabRect(i);
                bool selected = (int)_filter == i;
                Font f = selected ? _fTabBold : _fTab;
                Color col = selected ? Palette.Ink : (_hoverTab == i ? Palette.InkSoft : Palette.Muted);
                Size labelSize = Gfx.Measure(g, names[i], f, TextFormatFlags.Left);

                Gfx.Draw(g, names[i], f,
                    new RectangleF(r.X, r.Y, labelSize.Width + S(4f), S(26f)),
                    col, Gfx.SingleLineLeft);

                Color countColor = selected ? Palette.Muted : Palette.Faint;
                Gfx.Draw(g, counts[i].ToString(CultureInfo.InvariantCulture), _fCount,
                    new RectangleF(r.X + labelSize.Width + S(5f), r.Y + S(1f), S(30f), S(25f)),
                    countColor, Gfx.SingleLineLeft);

                if (selected)
                {
                    Gfx.FillRounded(g, Palette.Accent,
                        new RectangleF(r.X, r.Y + S(25f), labelSize.Width + S(1f), S(2.5f)), S(1.25f));
                }
            }

            Gfx.Draw(g, "高优先级在前", _fFooter,
                new RectangleF(ClientSize.Width - S(30f) - S(170f), S(221f), S(170f), S(26f)),
                Palette.Faint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        // ---------- 任务列表 ----------

        private void DrawList(Graphics g)
        {
            RectangleF vp = GetListViewport();
            GraphicsState state = g.Save();
            g.SetClip(vp, CombineMode.Intersect);

            if (_visible.Count == 0)
            {
                DrawEmptyState(g, vp);
            }
            else
            {
                long now = _clock.ElapsedMilliseconds;
                for (int i = 0; i < _visible.Count; i++)
                {
                    RectangleF row = GetRowRect(i);
                    if (row.Bottom < vp.Top - S(12f)) continue;
                    if (row.Top > vp.Bottom + S(12f)) break;
                    DrawTaskRow(g, _visible[i], row, i, now);
                }

                if (_scroll > 0.5f)
                {
                    RectangleF fade = new RectangleF(vp.X - S(6f), vp.Top, vp.Width + S(12f), S(16f));
                    using (LinearGradientBrush br = new LinearGradientBrush(
                        new RectangleF(fade.X, fade.Y - 0.5f, fade.Width, fade.Height + 1f),
                        Color.FromArgb(218, 245, 242, 235), Color.FromArgb(0, 245, 242, 235), 90f))
                    {
                        br.WrapMode = WrapMode.TileFlipXY;
                        g.FillRectangle(br, fade);
                    }
                }
                if (_scroll < MaxScroll - 0.5f)
                {
                    RectangleF fade = new RectangleF(vp.X - S(6f), vp.Bottom - S(20f), vp.Width + S(12f), S(20f));
                    using (LinearGradientBrush br = new LinearGradientBrush(
                        new RectangleF(fade.X, fade.Y - 0.5f, fade.Width, fade.Height + 1f),
                        Color.FromArgb(0, 242, 238, 230), Color.FromArgb(218, 242, 238, 230), 90f))
                    {
                        br.WrapMode = WrapMode.TileFlipXY;
                        g.FillRectangle(br, fade);
                    }
                }
            }
            g.Restore(state);

            DrawScrollBar(g, vp);
        }

        private static float EaseOutCubic(float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private bool ShouldTruncate(Graphics g, string text, float width)
        {
            Size natural = Gfx.Measure(g, text, _fTitle, TextFormatFlags.Left);
            return natural.Width > width - 1f;
        }

        private void DrawTaskRow(Graphics g, TaskItem t, RectangleF row, int index, long now)
        {
            bool completed = t.Completed;
            bool hovered = (index == _hoverRow) || (!string.IsNullOrEmpty(_menuTaskId) && t.Id == _menuTaskId);
            bool recent = _recentTaskId == t.Id && now < _recentUntil;
            float radius = S(14f);

            Color fill;
            Color borderColor;
            if (!completed)
            {
                Gfx.DrawSoftShadow(g, row, radius, hovered ? 1.1f : 0.8f);
                fill = hovered ? Palette.SurfaceHover : Palette.Surface;
                borderColor = hovered ? Palette.LineStrong : Palette.Line;
            }
            else
            {
                Gfx.DrawSoftShadow(g, row, radius, 0.3f);
                fill = hovered ? Palette.CompletedHover : Palette.CompletedSurface;
                borderColor = hovered ? Color.FromArgb(211, 203, 190) : Palette.CompletedBorder;
            }

            Gfx.FillRounded(g, fill, row, radius);
            using (Pen border = new Pen(borderColor, Math.Max(1f, S(1f))))
                Gfx.DrawRounded(g, border, row, radius);

            // 优先级标签
            int p = Math.Max(0, Math.Min(2, t.Priority));
            RectangleF pill = new RectangleF(
                row.X + S(16f), row.Y + (row.Height - S(24f)) / 2f, S(34f), S(24f));
            Color pillBg, pillBorder, pillText;
            if (completed)
            {
                pillBg = Palette.CompletedPillBg;
                pillBorder = Palette.CompletedPillBorder;
                pillText = Palette.CompletedPillText;
                Gfx.FillRounded(g, pillBg, pill, S(8f));
                using (Pen pb = new Pen(pillBorder, Math.Max(1f, S(0.9f))))
                    Gfx.DrawRounded(g, pb, pill, S(8f));
            }
            else
            {
                pillBg = Palette.PriorityBg(p);
                pillBorder = Palette.PriorityBorder(p);
                pillText = Palette.PriorityText(p);
                Gfx.FillRounded(g, pillBg, pill, S(8f));
                using (Pen pb = new Pen(pillBorder, Math.Max(1f, S(1f))))
                    Gfx.DrawRounded(g, pb, pill, S(8f));
            }
            Gfx.Draw(g, PriorityName(p), _fPill, pill, pillText, Gfx.SingleLineCenter);

            // 完成时间
            float metaW = 0f;
            if (completed)
            {
                DateTime ct = TaskStore.FromMs(t.CompletedAt > 0 ? t.CompletedAt : t.CreatedAt);
                string meta = ct.ToString("MM/dd HH:mm", CultureInfo.InvariantCulture) + " 完成";
                Size ms = Gfx.Measure(g, meta, _fMeta, TextFormatFlags.Right);
                metaW = ms.Width;
                Gfx.Draw(g, meta, _fMeta,
                    new RectangleF(row.Right - S(18f) - metaW - S(4f), row.Y, metaW + S(4f), row.Height),
                    Palette.CompletedText, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            // 标题
            float titleX = row.X + S(62f);
            float titleRight = row.Right - S(18f) - (completed ? metaW + S(16f) : 0f);
            RectangleF titleRect = new RectangleF(titleX, row.Y, Math.Max(S(40f), titleRight - titleX), row.Height);
            _titleTruncated[t.Id] = ShouldTruncate(g, t.Title, titleRect.Width);
            Gfx.Draw(g, t.Title, _fTitle, titleRect,
                completed ? Palette.CompletedText : Palette.InkStrong,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // 从左上到右下的完成斜杠
            if (completed)
            {
                float progress = 1f;
                SlashAnim anim;
                if (_slash.TryGetValue(t.Id, out anim))
                {
                    float raw = (now - anim.StartMs) / SlashMs;
                    progress = EaseOutCubic(raw);
                }
                if (progress > 0.001f)
                {
                    float inset = S(5.5f);
                    PointF a = new PointF(row.X + inset, row.Y + inset);
                    PointF b = new PointF(row.Right - inset, row.Bottom - inset);
                    PointF cur = new PointF(
                        a.X + (b.X - a.X) * progress,
                        a.Y + (b.Y - a.Y) * progress);
                    using (Pen slash = new Pen(Palette.Slash, S(3f)))
                    {
                        slash.StartCap = LineCap.Round;
                        slash.EndCap = LineCap.Round;
                        g.DrawLine(slash, a, cur);
                    }
                }
            }

            if (recent && !completed)
            {
                float fade = Math.Max(0f, Math.Min(1f, (_recentUntil - now) / 900f));
                int alpha = (int)Math.Round(215f * fade);
                if (alpha > 0)
                {
                    using (Pen highlight = new Pen(Color.FromArgb(alpha, Palette.Accent), S(1.4f)))
                        Gfx.DrawRounded(g, highlight, row, radius);
                }
            }
        }

        private void DrawEmptyState(Graphics g, RectangleF vp)
        {
            string title;
            string sub;
            if (_state.Tasks.Count == 0)
            {
                title = "还没有任务";
                sub = "在上方写下一件接下来想做的事";
            }
            else if (_filter == TaskFilter.Pending)
            {
                title = "待办已经清空";
                sub = "所有事情都划掉了，去「已完成」看看";
            }
            else if (_filter == TaskFilter.Completed)
            {
                title = "还没有划掉的事";
                sub = "完成一件事后，它会带着一道斜杠留在这里";
            }
            else
            {
                title = "这里暂时没有任务";
                sub = "在上方添加一件想做的事";
            }

            float cx = vp.X + vp.Width / 2f;
            float centerY = vp.Y + vp.Height * 0.43f;

            GraphicsState saved = g.Save();
            g.TranslateTransform(cx, centerY - S(34f));
            g.RotateTransform(-5f);
            RectangleF paper = new RectangleF(-S(66f), -S(39f), S(132f), S(78f));
            Gfx.FillRounded(g, Color.FromArgb(16, 55, 45, 32),
                new RectangleF(paper.X + S(2f), paper.Y + S(5f), paper.Width, paper.Height), S(12f));
            Gfx.FillRounded(g, Palette.Surface, paper, S(12f));
            using (Pen bp = new Pen(Palette.LineStrong, S(1.2f)))
                Gfx.DrawRounded(g, bp, paper, S(12f));
            using (SolidBrush lb = new SolidBrush(Color.FromArgb(223, 216, 204)))
            {
                Gfx.FillRounded(g, lb, new RectangleF(-S(43f), -S(22f), S(58f), S(6f)), S(3f));
                Gfx.FillRounded(g, lb, new RectangleF(-S(43f), -S(4f), S(40f), S(6f)), S(3f));
                Gfx.FillRounded(g, lb, new RectangleF(-S(43f), S(14f), S(50f), S(6f)), S(3f));
            }
            using (Pen slash = new Pen(Palette.Slash, S(4f)))
            {
                slash.StartCap = LineCap.Round;
                slash.EndCap = LineCap.Round;
                g.DrawLine(slash, -S(51f), -S(29f), S(51f), S(29f));
            }
            g.Restore(saved);

            // 小装饰点
            float dot = S(6f);
            using (SolidBrush accent = new SolidBrush(Palette.Accent))
                g.FillEllipse(accent, cx + S(80f), centerY - S(79f), dot, dot);
            using (SolidBrush faint = new SolidBrush(Color.FromArgb(188, 179, 164)))
            {
                g.FillEllipse(faint, cx - S(90f), centerY - S(70f), S(4f), S(4f));
                g.FillEllipse(faint, cx + S(68f), centerY - S(20f), S(3.5f), S(3.5f));
            }

            Gfx.Draw(g, title, _fEmptyTitle,
                new RectangleF(vp.X, centerY + S(42f), vp.Width, S(28f)),
                Palette.Ink, Gfx.SingleLineCenter);
            Gfx.Draw(g, sub, _fEmptySub,
                new RectangleF(vp.X, centerY + S(72f), vp.Width, S(24f)),
                Palette.Muted, Gfx.SingleLineCenter);
        }

        private void DrawScrollBar(Graphics g, RectangleF vp)
        {
            if (MaxScroll <= 0.5f) return;
            RectangleF track = new RectangleF(
                ClientSize.Width - S(17.5f), vp.Top + S(2f), S(3.5f), vp.Height - S(4f));
            Gfx.FillRounded(g, Color.FromArgb(234, 228, 217), track, S(1.75f));
            RectangleF thumb = GetScrollThumbVisual();
            Color tc = (_hoverThumb || _dragThumb) ? Color.FromArgb(172, 162, 146) : Color.FromArgb(201, 192, 177);
            Gfx.FillRounded(g, tc, thumb, S(2f));
        }

        // ---------- 底栏 ----------

        private void DrawFooter(Graphics g)
        {
            float top = FooterTop;
            using (Pen line = new Pen(Color.FromArgb(231, 225, 214), Math.Max(1f, S(1f))))
                g.DrawLine(line, S(30f), top, ClientSize.Width - S(30f), top);

            float h = S(24f);
            float y = top + S(9f);
            Gfx.Draw(g, "右键任务：标记完成 · 调整优先级 · 删除", _fFooter,
                new RectangleF(S(30f), y, S(360f), h), Palette.Muted, Gfx.SingleLineLeft);

            string status = _saveOk ? "本地自动保存" : "保存失败";
            Color statusColor = _saveOk ? Palette.Muted : Palette.Danger;
            Size st = Gfx.Measure(g, status, _fFooter, TextFormatFlags.Right);
            float sx = ClientSize.Width - S(30f) - st.Width;
            Gfx.Draw(g, status, _fFooter, new RectangleF(sx, y, st.Width + S(3f), h), statusColor, Gfx.SingleLineLeft);
            float dot = S(6f);
            Color dotColor = _saveOk ? Palette.SageDot : Palette.Danger;
            using (SolidBrush db = new SolidBrush(dotColor))
                g.FillEllipse(db, sx - S(11f), y + (h - dot) / 2f, dot, dot);
        }

        // ---------- 长标题完整提示 ----------

        private void DrawHoverTip(Graphics g)
        {
            if (!_tipVisible || _hoverRow < 0 || _hoverRow >= _visible.Count) return;
            TaskItem t = _visible[_hoverRow];
            if (_tipRowId == null || t.Id != _tipRowId) return;
            RectangleF row = GetRowRect(_hoverRow);

            float padX = S(12f), padY = S(8f);
            float maxTextW = Math.Min(S(420f), ContentW - S(90f));
            if (maxTextW < S(180f)) maxTextW = S(180f);
            Size sz = TextRenderer.MeasureText(
                g, t.Title, _fTip, new Size((int)Math.Round(maxTextW), 1000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            float bw = Math.Min(maxTextW, sz.Width) + padX * 2f;
            float bh = sz.Height + padY * 2f;

            float bx = row.X + S(62f);
            float maxRight = ClientSize.Width - S(30f);
            if (bx + bw > maxRight) bx = maxRight - bw;
            if (bx < S(30f)) bx = S(30f);

            float by = row.Bottom + S(7f);
            float limitBottom = FooterTop - S(12f);
            if (by + bh > limitBottom) by = row.Top - bh - S(7f);
            if (by < GetListViewport().Top) by = Math.Max(GetListViewport().Top, limitBottom - bh);

            RectangleF box = new RectangleF(bx, by, bw, bh);
            Gfx.DrawSoftShadow(g, box, S(10f), 1.2f);
            Gfx.FillRounded(g, Palette.ToastBg, box, S(10f));
            Gfx.Draw(g, t.Title, _fTip,
                new RectangleF(box.X + padX, box.Y + padY, box.Width - padX * 2f, box.Height - padY * 2f),
                Palette.ToastText, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
        }

        // ---------- 底部提示条 ----------

        private void LayoutToast(Graphics g, out RectangleF box, out RectangleF actionRect)
        {
            box = RectangleF.Empty;
            actionRect = RectangleF.Empty;
            if (_toast == null) return;

            float padX = S(18f);
            float h = S(40f);
            float maxW = ClientSize.Width - S(60f);
            Size msgSize = Gfx.Measure(g, _toast.Message, _fToast, TextFormatFlags.Left);
            float actionW = 0f;
            if (!string.IsNullOrEmpty(_toast.ActionLabel))
            {
                actionW = Gfx.Measure(g, _toast.ActionLabel, _fToastAction, TextFormatFlags.Left).Width + S(20f);
            }
            float w = msgSize.Width + padX * 2f + (actionW > 0f ? actionW + S(14f) : 0f);
            if (w > maxW) w = maxW;
            float x = (ClientSize.Width - w) / 2f;
            float y = FooterTop - S(58f);
            box = new RectangleF(x, y, w, h);
            if (actionW > 0f)
                actionRect = new RectangleF(box.Right - S(10f) - actionW, box.Y + S(5f), actionW, box.Height - S(10f));
        }

        private void DrawToast(Graphics g)
        {
            if (_toast == null)
            {
                _toastActionRect = RectangleF.Empty;
                return;
            }
            RectangleF box, actionRect;
            LayoutToast(g, out box, out actionRect);
            _toastActionRect = actionRect;

            Gfx.DrawSoftShadow(g, box, S(12f), 1.35f);
            Gfx.FillRounded(g, _toast.IsError ? Color.FromArgb(104, 47, 40) : Palette.ToastBg, box, S(12f));

            float padX = S(18f);
            float rightReserve = actionRect.IsEmpty ? padX : (box.Right - actionRect.X) + S(2f);
            RectangleF msgRect = new RectangleF(box.X + padX, box.Y, box.Width - padX - rightReserve, box.Height);
            Gfx.Draw(g, _toast.Message, _fToast, msgRect, Palette.ToastText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (!actionRect.IsEmpty)
            {
                using (Pen sep = new Pen(Color.FromArgb(52, 255, 248, 238), S(1f)))
                    g.DrawLine(sep, actionRect.X - S(7f), box.Y + S(12f), actionRect.X - S(7f), box.Bottom - S(12f));
                if (_hoverUndo)
                    Gfx.FillRounded(g, Color.FromArgb(30, 255, 255, 255), actionRect, S(8f));
                Gfx.Draw(g, _toast.ActionLabel, _fToastAction, actionRect,
                    _hoverUndo ? Palette.ToastActionHover : Palette.ToastAction, Gfx.SingleLineCenter);
            }
        }
    }
}