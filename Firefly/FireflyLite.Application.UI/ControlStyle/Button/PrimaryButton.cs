using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 主操作按钮。深色底、浅色字。禁用时不用系统默认的黑字。
    /// </summary>
    public class PrimaryButton : Button
    {
        private static readonly Color NormalText = Color.FromArgb(220, 227, 241);
        private static readonly Color HoverText = Color.FromArgb(232, 239, 250);
        private static readonly Color AccentBorder = Color.FromArgb(130, 216, 234);
        private static readonly Color DisabledText = Color.FromArgb(112, 121, 145);
        private static readonly Color DisabledBack = Color.FromArgb(43, 46, 66);

        private bool _hover;

        /// <summary>
        /// 创建主按钮。自己绘制，避免禁用时系统把文字画成黑色。
        /// </summary>
        public PrimaryButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = FireflyTheme.UiFont;
            Size = new Size(72, 28);
            Cursor = Cursors.Hand;
        }

        /// <summary>
        /// 画底色、强调边和文字。禁用时文字用 #707991。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color back = Enabled ? (_hover ? FireflyTheme.PrimaryButtonHover : FireflyTheme.PrimaryButton) : DisabledBack;
            Color text = Enabled ? (_hover ? HoverText : NormalText) : DisabledText;
            using (var brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            if (Enabled)
            {
                using (var pen = new Pen(AccentBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        /// <summary>
        /// 鼠标进入时提亮。
        /// </summary>
        protected override void OnMouseEnter(System.EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        /// <summary>
        /// 鼠标离开时恢复。
        /// </summary>
        protected override void OnMouseLeave(System.EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        /// <summary>
        /// 可用状态变化后重画，换禁用色。
        /// </summary>
        protected override void OnEnabledChanged(System.EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }
}
