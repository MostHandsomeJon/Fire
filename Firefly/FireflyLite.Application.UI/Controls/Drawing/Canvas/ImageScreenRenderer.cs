using System;
using System.Drawing;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>图片正式快照的屏幕显示入口；失败保留参考框及明确原因。</summary>
    internal sealed class ImageScreenRenderer : ICanvasItemRenderer
    {
        private readonly ImagePreviewService _service;
        private readonly CanvasReferenceRenderer _reference = new CanvasReferenceRenderer();

        public ImageScreenRenderer(ImagePreviewService service)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
        }

        public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
        {
            if (!item.Visible) return;
            var request = item.ImagePreview;
            var status = request == null ? ImagePreviewStatus.Failed :
                _service.Draw(graphics,request,frame);
            var box = frame.GetReferenceFrame(item);
            if (status == ImagePreviewStatus.Drawn)
            {
                // 正常显示不叠加名称；选中时才绘制名义框，不改变命中规则。
                if (frame.IsSelected(item))
                    using (var pen = new Pen(Color.FromArgb(235,192,112),1))
                        graphics.DrawRectangle(pen,box.X,box.Y,box.Width,box.Height);
                return;
            }

            _reference.Draw(graphics,item,frame,font);
            if (box.Left < 0 || box.Left >= frame.Size.Width || box.Top < 0 || box.Top >= frame.Size.Height)
                return;
            using (var ink = new SolidBrush(Color.FromArgb(185,208,225)))
                graphics.DrawString(ImagePreviewService.Describe(status),font,ink,
                    box.Left+6,box.Top+5+font.Height);
        }
    }
}
