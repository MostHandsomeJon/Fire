using System;
using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>扩展图形的屏幕渲染分发实现。</summary>
    internal sealed class ExtendedShapeRenderer : ICanvasItemRenderer
    {
        /// <summary>无法显示时沿用原有参考渲染器。</summary>
        private readonly CanvasReferenceRenderer _reference = new CanvasReferenceRenderer();

        /// <summary>仅绘制当前屏幕帧，不修改原稿。</summary>
        public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (!item.Visible) return;
            using (var pen = new Pen(frame.IsSelected(item) ? Color.FromArgb(235,192,112) :
                Color.FromArgb(128,173,205), frame.IsSelected(item) ? 2 : 1))
            {
                if (item.ExtendedPreview == null ||
                    !item.ExtendedPreview.TryDraw(graphics, item, frame, pen, font))
                    _reference.Draw(graphics, item, frame, font);
            }
        }
    }
}
