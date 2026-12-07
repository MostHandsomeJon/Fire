using System;
using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>条码屏幕显示入口；未接入编码器时仅绘制参考点及状态。</summary>
    internal sealed class BarcodeScreenRenderer : ICanvasItemRenderer
    {
        private readonly BarcodePreviewService _service = BarcodePreviewService.CreateScreenPreview();
        private readonly CanvasReferenceRenderer _reference = new CanvasReferenceRenderer();

        /// <summary>只显示当前正式快照；不修改原稿或生成设备数据。</summary>
        public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (!item.Visible) return;

            var request = item.BarcodePreview;
            var status = request == null ? BarcodePreviewStatus.Failed : _service.Draw(graphics, request, frame);
            // 参考点始终显示，真实显示边界和命中规则留待 G5.7。
            _reference.Draw(graphics, item, frame, font);
            var box = frame.GetReferenceFrame(item);
            if (box.X < 0 || box.X >= frame.Size.Width || box.Y < 0 || box.Y >= frame.Size.Height) return;
            string label = (request == null ? "" : request.Encoding.Symbology + " · " +
                (request.IsSample ? "变量示例 · " : "")) + BarcodePreviewService.Describe(status);
            using (var ink = new SolidBrush(Color.FromArgb(185,208,225)))
                graphics.DrawString(label, font, ink, box.X + 6, box.Y + 5 + font.Height);
        }
    }
}
