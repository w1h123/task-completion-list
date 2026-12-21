using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HuaDiao
{
    // 带自绘占位提示的单行输入框，保留原生中文输入法与文本选择能力
    public class PlaceholderTextBox : TextBox
    {
        private const int WmPaint = 0x000F;
        private const int WmImeStartComposition = 0x010D;
        private const int WmImeEndComposition = 0x010E;
        private const uint GcsCompStr = 0x0008;

        [DllImport("imm32.dll")]
        private static extern IntPtr ImmGetContext(IntPtr hWnd);

        [DllImport("imm32.dll")]
        private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);

        [DllImport("imm32.dll")]
        private static extern int ImmGetCompositionStringW(IntPtr hIMC, uint index, IntPtr buf, int len);

        private bool _composingComposition;
        private bool _composingPaint;

        public string Placeholder { get; set; }
        public Color PlaceholderColor { get; set; }

        public PlaceholderTextBox()
        {
            PlaceholderColor = Color.FromArgb(172, 164, 151);
        }

        // 中文输入法正在拼写（尚未上屏）时，占位提示必须让位给组合字符串和候选框
        public bool IsComposing
        {
            get { return _composingComposition || HasImeComposition(); }
        }

        private bool HasImeComposition()
        {
            IntPtr himc = IntPtr.Zero;
            try
            {
                himc = ImmGetContext(Handle);
                if (himc == IntPtr.Zero) return false;
                return ImmGetCompositionStringW(himc, GcsCompStr, IntPtr.Zero, 0) > 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (himc != IntPtr.Zero) ImmReleaseContext(Handle, himc);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmImeStartComposition)
            {
                _composingComposition = true;
                base.WndProc(ref m);
                Invalidate();
                return;
            }
            if (m.Msg == WmImeEndComposition)
            {
                base.WndProc(ref m);
                _composingComposition = false;
                Invalidate();
                return;
            }

            base.WndProc(ref m);

            if (m.Msg == WmPaint && string.IsNullOrEmpty(Text) && !_composingPaint &&
                !_composingComposition && !string.IsNullOrEmpty(Placeholder))
            {
                _composingPaint = true;
                try
                {
                    bool composing = HasImeComposition();
                    // 双重检查：WM_PAINT 期间输入法可能刚好开始组合
                    if (!composing && !_composingComposition)
                    {
                        using (Graphics g = Graphics.FromHwnd(Handle))
                        {
                            Gfx.Draw(
                                g, Placeholder, Font,
                                new RectangleF(1f, 0f, Width - 2f, Height),
                                PlaceholderColor,
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        }
                    }
                }
                finally
                {
                    _composingPaint = false;
                }
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (_composingComposition)
            {
                _composingComposition = false;
                Invalidate();
            }
        }
    }
}