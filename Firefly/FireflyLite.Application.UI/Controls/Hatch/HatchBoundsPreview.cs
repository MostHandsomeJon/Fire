using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 背景配置面板的预览：用两个矩形示意被填充对象（实心）和背景实例（虚线）的位置与尺寸。
    /// 只画包围盒，不画曲线内容。Y 向上，按两者的并集等比缩放到控件中央。
    /// </summary>
    public sealed partial class HatchBoundsPreview : UserControl
    {
        /// <summary>
        /// 留白（像素）。
        /// </summary>
        private const int PreviewPadding = 16;

        /// <summary>
        /// 被填充对象的包围盒，没有时为空。
        /// </summary>
        private HatchBounds? target;

        /// <summary>
        /// 背景实例的包围盒（已应用变换），没有时为空。
        /// </summary>
        private HatchBounds? source;

        /// <summary>
        /// 创建预览控件。
        /// </summary>
        public HatchBoundsPreview()
        {
            // 1、布局与颜色、字体、尺寸来自设计器（HatchBoundsPreview.Designer.cs）。
            InitializeComponent();

            // 2、开启双缓冲，减少拖动数字时的闪烁。
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        /// <summary>
        /// 更新要画的两个包围盒。传 null 表示该项不可用。
        /// </summary>
        /// <param name="targetBounds">被填充对象的包围盒。</param>
        /// <param name="sourceBounds">背景实例的包围盒。</param>
        public void SetShapes(HatchBounds? targetBounds, HatchBounds? sourceBounds)
        {
            // 1、保存并请求重绘。
            target = targetBounds;
            source = sourceBounds;
            Invalidate();
        }

        /// <summary>
        /// 绘制两个包围盒；两者都没有时显示提示文字。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            // 1、清空背景。
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            // 2、两个都没有时只显示提示。
            if (!target.HasValue && !source.HasValue)
            {
                TextRenderer.DrawText(g, "暂无几何数据", Font, ClientRectangle, ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            // 3、求并集，宽高为 0 时取 1，避免除以 0。
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            Include(target, ref minX, ref minY, ref maxX, ref maxY);
            Include(source, ref minX, ref minY, ref maxX, ref maxY);
            double width = Math.Max(maxX - minX, 1);
            double height = Math.Max(maxY - minY, 1);

            // 4、等比缩放到留白之内并居中。
            double availableWidth = Math.Max(ClientSize.Width - 2 * PreviewPadding, 1);
            double availableHeight = Math.Max(ClientSize.Height - 2 * PreviewPadding, 1);
            double scale = Math.Min(availableWidth / width, availableHeight / height);
            double originX = (ClientSize.Width - width * scale) / 2;
            double originY = (ClientSize.Height - height * scale) / 2;

            // 5、先画被填充对象（实心），再画背景实例（虚线），使虚线压在上面。
            if (target.HasValue)
            {
                RectangleF rect = ToScreen(target.Value, minX, minY, scale, originX, originY);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(80, 110, 150, 200)))
                using (Pen pen = new Pen(Color.FromArgb(130, 180, 220), 1.5F))
                {
                    g.FillRectangle(brush, rect);
                    g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                }
            }

            if (source.HasValue)
            {
                RectangleF rect = ToScreen(source.Value, minX, minY, scale, originX, originY);
                using (Pen pen = new Pen(Color.FromArgb(232, 190, 90), 2F))
                {
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                }
            }
        }

        /// <summary>
        /// 把包围盒并入已有的范围。
        /// </summary>
        private static void Include(HatchBounds? bounds, ref double minX, ref double minY, ref double maxX, ref double maxY)
        {
            if (!bounds.HasValue)
            {
                return;
            }

            HatchBounds b = bounds.Value;
            minX = Math.Min(minX, b.X);
            minY = Math.Min(minY, b.Y);
            maxX = Math.Max(maxX, b.Right);
            maxY = Math.Max(maxY, b.Top);
        }

        /// <summary>
        /// 把模型坐标（Y 向上）换算为屏幕矩形（Y 向下）。
        /// </summary>
        private RectangleF ToScreen(HatchBounds bounds, double minX, double minY, double scale, double originX, double originY)
        {
            float left = (float)(originX + (bounds.X - minX) * scale);
            float right = (float)(originX + (bounds.Right - minX) * scale);
            float bottom = (float)(ClientSize.Height - (originY + (bounds.Y - minY) * scale));
            float top = (float)(ClientSize.Height - (originY + (bounds.Top - minY) * scale));
            return RectangleF.FromLTRB(left, top, right, bottom);
        }
    }
}
