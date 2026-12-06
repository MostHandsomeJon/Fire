using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>默认参考显示实现：已知参考边界、名义框和定位点，非真实轮廓。</summary>
    public sealed class CanvasReferenceRenderer : ICanvasItemRenderer
    {
        #region 公共方法

        /// <summary>绘制参考框或定位点；隐藏对象由场景调度器统一排除。</summary>
        /// <param name="graphics">当前绘制上下文。</param>
        /// <param name="item">只读对象参考。</param>
        /// <param name="frame">当前显示帧。</param>
        /// <param name="font">共享字体。</param>
        public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (!item.Visible) return;

            // 1、离屏参考框不参与绘制；不以参考框推断真实轮廓。
            var box = frame.GetReferenceFrame(item);
            var clip = box;
            clip.Inflate(12, 12);
            if (!clip.IntersectsWith(new RectangleF(0, 0, frame.Size.Width, frame.Size.Height))) return;

            // 2、沿用原画布配色及参考边界线型，选择仅改变显示样式。
            var color = frame.IsSelected(item) ? Color.FromArgb(235, 192, 112) :
                item.Placement.BoundsKind == PlacementBoundsKind.DisplayFrame
                    ? Color.FromArgb(132, 164, 149) : Color.FromArgb(128, 173, 205);
            using (var pen = new Pen(color, frame.IsSelected(item) ? 2 : 1))
            using (var ink = new SolidBrush(Color.FromArgb(185, 208, 225)))
            {
                pen.DashStyle = frame.IsSelected(item) ? DashStyle.Solid :
                    item.Placement.BoundsKind == PlacementBoundsKind.DisplayFrame ? DashStyle.Dot : DashStyle.Dash;
                if (box.Width < 1 && box.Height < 1)
                {
                    graphics.DrawLine(pen, box.X - 5, box.Y, box.X + 5, box.Y);
                    graphics.DrawLine(pen, box.X, box.Y - 5, box.X, box.Y + 5);
                    frame.RecordBounds(new RectangleF(box.X-5,box.Y-5,10,10));
                }
                else
                {
                    DrawHorizontal(graphics, pen, box.Left, box.Right, box.Top, frame.Size);
                    DrawHorizontal(graphics, pen, box.Left, box.Right, box.Bottom, frame.Size);
                    DrawVertical(graphics, pen, box.Top, box.Bottom, box.Left, frame.Size);
                    DrawVertical(graphics, pen, box.Top, box.Bottom, box.Right, frame.Size);
                    frame.RecordBounds(box);
                }

                // 3、参考名称只在参考框左上位置可见时绘制。
                if (box.Left >= 0 && box.Left < frame.Size.Width && box.Top >= 0 && box.Top < frame.Size.Height)
                    graphics.DrawString(item.Name, font, ink, box.Left + 6, box.Top + 5);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>将水平显示边裁剪至客户区，避免传入巨大离屏坐标。</summary>
        private static void DrawHorizontal(Graphics g, Pen pen, float left, float right, float y, Size size)
        {
            if (y < 0 || y > size.Height || right < 0 || left > size.Width) return;
            g.DrawLine(pen, Math.Max(0, left), y, Math.Min(size.Width, right), y);
        }

        /// <summary>将垂直显示边裁剪至客户区。</summary>
        private static void DrawVertical(Graphics g, Pen pen, float top, float bottom, float x, Size size)
        {
            if (x < 0 || x > size.Width || bottom < 0 || top > size.Height) return;
            g.DrawLine(pen, x, Math.Max(0, top), x, Math.Min(size.Height, bottom));
        }

        #endregion
    }
}
