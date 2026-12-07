using System;
using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通文字的屏幕显示器；保留参考位置和未支持原因。</summary>
    internal sealed class TextScreenRenderer : ICanvasItemRenderer
    {
        #region 字段

        /// <summary>默认参考显示器。</summary>
        private readonly CanvasReferenceRenderer _reference = new CanvasReferenceRenderer();

        #endregion

        #region 公共方法

        /// <summary>绘制离线文字，不提取或输出字形几何。</summary>
        public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (!item.Visible) return;

            // 1、排版区域及可见参考点均记录于同一帧；提示文字不纳入选择区域。
            var box = frame.GetReferenceFrame(item);
            var color = frame.IsSelected(item) ? Color.FromArgb(235,192,112) : Color.FromArgb(128,173,205);
            string reason = "文字预览不可用";
            using (var ink = new SolidBrush(color))
            {
                if (item.TextPreview != null && item.TextPreview.TryDraw(graphics, frame, ink, out reason))
                {
                    // 2、使用小十字指示参考点；示例数据明确标注。
                    if (box.X >= 0 && box.X < frame.Size.Width && box.Y >= 0 && box.Y < frame.Size.Height)
                    {
                        using (var pen = new Pen(color))
                        {
                            graphics.DrawLine(pen, box.X - 4, box.Y, box.X + 4, box.Y);
                            graphics.DrawLine(pen, box.X, box.Y - 4, box.X, box.Y + 4);
                            frame.RecordBounds(new RectangleF(box.X-4,box.Y-4,8,8));
                        }
                        string label = item.TextPreview.IsArc
                            ? (item.TextPreview.IsSample ? "圆弧预览 · 变量示例" : "圆弧预览")
                            : (item.TextPreview.IsSample ? "变量示例" : null);
                        if (label != null)
                            graphics.DrawString(label, font, ink, box.X + 6, box.Y - font.Height);
                    }
                    return;
                }

                // 3、未支持的配置或字体不可用时显示原因，而非静默替代。
                _reference.Draw(graphics, item, frame, font);
                if (box.X >= 0 && box.X < frame.Size.Width && box.Y >= 0 && box.Y < frame.Size.Height)
                    graphics.DrawString(reason ?? "文字预览不可用", font, ink, box.X + 6, box.Y + 5 + font.Height);
            }
        }

        #endregion
    }
}
