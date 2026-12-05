using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 矩形四个圆角的示意图。画一个正方形，四个角按各自的圆角程度取圆角。
    /// 圆角程度是百分比：100% 表示该角的半径等于边长的一半，四个角都是 100% 时正方形变成圆形。
    /// 只显示，不接收输入。
    /// </summary>
    internal sealed class RectangleCornersPreview : Control
    {
        private static readonly Color FillColor = Color.FromArgb(34, 35, 55);
        private static readonly Color BorderColor = Color.FromArgb(126, 134, 166);
        private static readonly Color DisabledBorderColor = Color.FromArgb(78, 84, 112);

        private decimal _topLeft;
        private decimal _topRight;
        private decimal _bottomLeft;
        private decimal _bottomRight;

        public RectangleCornersPreview()
        {
            // 1、全部自己画，背景透明，缩放时重画。
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        /// <summary>
        /// 设置四个角的圆角程度（百分比，超出 0 到 100 的按边界处理）并重画。
        /// </summary>
        public void SetCorners(decimal topLeft, decimal topRight, decimal bottomLeft, decimal bottomRight)
        {
            // 1、记下新值，只在有变化时重画。
            decimal tl = Clamp(topLeft);
            decimal tr = Clamp(topRight);
            decimal bl = Clamp(bottomLeft);
            decimal br = Clamp(bottomRight);
            if (tl == _topLeft && tr == _topRight && bl == _bottomLeft && br == _bottomRight)
            {
                return;
            }

            _topLeft = tl;
            _topRight = tr;
            _bottomLeft = bl;
            _bottomRight = br;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 1、留出边框线宽，取正方形区域并居中。
            float line = Math.Max(1f, DeviceDpi / 96f);
            float side = Math.Min(ClientSize.Width, ClientSize.Height) - line;
            if (side <= 2f)
            {
                return;
            }

            RectangleF box = new RectangleF(
                (ClientSize.Width - side) / 2f,
                (ClientSize.Height - side) / 2f,
                side,
                side);

            // 2、半径 = 百分比 × 半边长。相邻两角在一条边上的半径和不会超过边长。
            float half = side / 2f;
            float tl = (float)_topLeft / 100f * half;
            float tr = (float)_topRight / 100f * half;
            float bl = (float)_bottomLeft / 100f * half;
            float br = (float)_bottomRight / 100f * half;

            // 3、沿顺时针连接四个角；半径为 0 的角直接落在直角上。
            using (GraphicsPath path = new GraphicsPath())
            {
                AddCorner(path, box.Left, box.Top, tl, 180f, new PointF(box.Left, box.Top));
                AddCorner(path, box.Right - 2f * tr, box.Top, tr, 270f, new PointF(box.Right, box.Top));
                AddCorner(path, box.Right - 2f * br, box.Bottom - 2f * br, br, 0f, new PointF(box.Right, box.Bottom));
                AddCorner(path, box.Left, box.Bottom - 2f * bl, bl, 90f, new PointF(box.Left, box.Bottom));
                path.CloseFigure();

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush brush = new SolidBrush(FillColor))
                using (Pen pen = new Pen(Enabled ? BorderColor : DisabledBorderColor, line))
                {
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        /// <summary>
        /// 往路径里加一个角。半径为 0 时加直角顶点，否则加四分之一圆弧。
        /// </summary>
        private static void AddCorner(GraphicsPath path, float x, float y, float radius, float startAngle, PointF corner)
        {
            if (radius < 0.5f)
            {
                path.AddLine(corner, corner);
                return;
            }

            path.AddArc(x, y, radius * 2f, radius * 2f, startAngle, 90f);
        }

        private static decimal Clamp(decimal value)
        {
            return Math.Max(0m, Math.Min(100m, value));
        }
    }
}
