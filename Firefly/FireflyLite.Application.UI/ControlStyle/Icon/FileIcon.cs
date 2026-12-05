using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>文件线框图标控件。绘制几何由 FileIconPainter 统一提供。</summary>
    public class FileIcon : Control
    {
        private Color _iconColor = FireflyTheme.MutedText;
        private float _strokeWidth = 1.5f;

        public FileIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            Size = new Size(16, 16);
            MinimumSize = new Size(12, 12);
        }

        [Category("外观")]
        [Description("文件图标的线条颜色。")]
        public Color IconColor
        {
            get { return _iconColor; }
            set { if (_iconColor == value) return; _iconColor = value; Invalidate(); }
        }

        [Category("外观")]
        [Description("文件图标描边宽度。")]
        [DefaultValue(1.5f)]
        public float StrokeWidth
        {
            get { return _strokeWidth; }
            set
            {
                float next = Math.Max(1f, value);
                if (Math.Abs(_strokeWidth - next) < 0.01f) return;
                _strokeWidth = next;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            FileIconPainter.Draw(e.Graphics, ClientRectangle, _iconColor, _strokeWidth);
        }
    }
}
