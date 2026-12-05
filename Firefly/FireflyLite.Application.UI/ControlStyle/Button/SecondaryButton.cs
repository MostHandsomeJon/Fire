using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 次要操作按钮。深色底、浅色字、暗边。禁用时不用系统默认的黑字和白边。
    /// </summary>
    public class SecondaryButton : Button
    {
        private static readonly Color NormalBack = Color.FromArgb(54, 58, 90);
        private static readonly Color HoverBack = Color.FromArgb(70, 74, 100);
        private static readonly Color NormalText = Color.FromArgb(220, 227, 241);
        private static readonly Color HoverText = Color.FromArgb(232, 239, 250);
        private static readonly Color Border = Color.FromArgb(102, 105, 129);
        private static readonly Color DisabledText = Color.FromArgb(112, 121, 145);
        private static readonly Color DisabledBack = Color.FromArgb(43, 46, 66);
        private static readonly Color DisabledBorder = Color.FromArgb(64, 67, 88);

        private bool _hover;

        /// <summary>
        /// 创建次要按钮。自己绘制边框和文字。
        /// </summary>
        public SecondaryButton()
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
        /// 画底色、边框和文字。禁用时边框和文字都变暗。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            Color back = Enabled ? (_hover ? HoverBack : NormalBack) : DisabledBack;
            Color text = Enabled ? (_hover ? HoverText : NormalText) : DisabledText;
            Color border = Enabled ? Border : DisabledBorder;
            using (var brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            using (var pen = new Pen(border))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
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
        /// 可用状态变化后重画。
        /// </summary>
        protected override void OnEnabledChanged(System.EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }
}
