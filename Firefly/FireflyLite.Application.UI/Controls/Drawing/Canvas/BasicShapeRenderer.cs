using System;
using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>五类基础图形的离线屏幕渲染器；无法绘制时保留参考标记。</summary>
    internal sealed class BasicShapeRenderer : ICanvasItemRenderer
    {
        /// <summary>已有参考渲染实现。</summary>
        private readonly CanvasReferenceRenderer _reference = new CanvasReferenceRenderer();

        /// <summary>只在当前屏幕绘制调用内使用私有显示参数。</summary>
        public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (!item.Visible) return;
            using (var pen = new Pen(frame.IsSelected(item) ? Color.FromArgb(235, 192, 112) :
                Color.FromArgb(128, 173, 205), frame.IsSelected(item) ? 2 : 1))
            {
                if (item.BasicPreview == null || !item.BasicPreview.TryDraw(graphics, frame, pen))
                    _reference.Draw(graphics, item, frame, font);
            }
        }
    }
}
