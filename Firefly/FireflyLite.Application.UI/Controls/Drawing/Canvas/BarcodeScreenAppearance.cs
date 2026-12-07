using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>八种码制共用的屏幕外观，不保存位图或输出加工轨迹。
    /// 毫米请求按视图比例量化为整数像素；固定矩阵框以留白适配，不拉伸模块。</summary>
    internal static class BarcodeScreenAppearance
    {
        private const int MaxDimension = 4096;

        internal static BarcodePreviewStatus Check(BarcodePreviewRequest request)
        {
            var text = request.HumanReadableText;
            if (text.Enabled)
            {
                var l = text.Layout;
                string value = text.CustomText ?? request.Content;
                if (value.Length > 512 || value.IndexOfAny(new[] {'\r','\n','\t'}) >= 0 ||
                    l.Arrangement != TextArrangement.Horizontal || l.SlantAngle != 0 ||
                    l.CharacterWidth.HasValue || l.SpaceWidth.HasValue ||
                    l.SpacingMode != TextSpacingMode.FontDefault || l.LineSpacing != 0 ||
                    FontResourceManager.Check(text.Font) != FontResourceStatus.Available)
                    return BarcodePreviewStatus.UnsupportedOptions;
            }
            var q = request.Appearance.QuietZone;
            if (q != null && (q.Left > 256 || q.Right > 256 || q.Top > 256 || q.Bottom > 256))
                return BarcodePreviewStatus.UnsupportedOptions;
            return BarcodePreviewStatus.Ready;
        }

        internal static BarcodePreviewStatus Draw(Graphics graphics, BarcodePreviewRequest request,
            CanvasRenderFrame frame, Bitmap image)
        {
            CanvasReference reference = null;
            foreach (var item in frame.Scene.Items)
                if (item.Id == request.ObjectId && ReferenceEquals(item.BarcodePreview, request))
                { reference = item; break; }
            if (reference == null || !reference.Visible) return BarcodePreviewStatus.Failed;

            var a = request.Appearance;
            bool linear = request.Encoding.Family == BarcodeFamily.Linear;
            var q = a.QuietZone ?? DefaultQuietZone(request.Encoding.Symbology);
            // 分数模块留白向上取整，避免请求值被减小。
            int left = (int)Math.Ceiling(q.Left), right = (int)Math.Ceiling(q.Right);
            int top = (int)Math.Ceiling(q.Top), bottom = (int)Math.Ceiling(q.Bottom);
            int unitsW = image.Width + left + right;
            int unitsH = image.Height + top + bottom;
            double scale = frame.Scale;
            int module, width, height, barHeight;

            if (a.Size.IsFixed)
            {
                if (!TryPixels(a.Size.FixedWidth.Value * scale, out width) ||
                    !TryPixels(a.Size.FixedHeight.Value * scale, out height))
                    return BarcodePreviewStatus.ViewUnavailable;
                module = width / unitsW;
                if (!linear) module = Math.Min(module, height / unitsH);
                else if (top + bottom > 0) module = Math.Min(module, (height - 1) / (top + bottom));
                if (module < 1) return BarcodePreviewStatus.ViewUnavailable;
                barHeight = linear ? height - (top + bottom) * module : image.Height * module;
            }
            else
            {
                if (!TryPixels(a.Size.ModuleSize * scale, out module))
                    return BarcodePreviewStatus.ViewUnavailable;
                if (linear)
                {
                    if (!TryPixels(a.Size.LinearBarHeight * scale, out barHeight))
                        return BarcodePreviewStatus.ViewUnavailable;
                }
                else barHeight = image.Height * module;
                width = unitsW * module;
                height = barHeight + (top + bottom) * module;
            }
            if (width < 1 || height < 1 || width > MaxDimension || height > MaxDimension ||
                barHeight < 1) return BarcodePreviewStatus.ViewUnavailable;

            var anchor = frame.GetReferenceFrame(reference);
            // 保留原参考点旁的 8px 屏幕提示间距；实际显示范围由本帧记录。
            double x = Math.Round(anchor.X) + 8;
            double bottomY = Math.Round(anchor.Y) - 8;
            var text = request.HumanReadableText;
            Font font = null;
            using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                try
                {
                    RectangleF textBox = RectangleF.Empty;
                    SizeF measured = SizeF.Empty;
                    string value = text.CustomText ?? request.Content;
                    if (text.Enabled && value.Length != 0)
                    {
                        double em = text.Layout.CharacterHeight * scale;
                        if (em < 1 || em > 512) return BarcodePreviewStatus.ViewUnavailable;
                        font = FontResourceManager.TryCreateScreenFont(text.Font, (float)em, out var fontStatus);
                        if (font == null) return BarcodePreviewStatus.UnsupportedOptions;
                        measured = graphics.MeasureString(value, font, new PointF(0,0), format);
                        double tw = text.FixedWidth.HasValue ? text.FixedWidth.Value * scale : measured.Width;
                        double th = text.FixedHeight.HasValue ? text.FixedHeight.Value * scale : measured.Height;
                        if (!ValidExtent(tw) || !ValidExtent(th) || measured.Width <= 0 || measured.Height <= 0)
                            return BarcodePreviewStatus.ViewUnavailable;
                        double tx = x;
                        if (text.Layout.Alignment == TextAlignment.Center) tx += (width - tw) / 2;
                        if (text.Layout.Alignment == TextAlignment.Right) tx += width - tw;
                        tx += text.OffsetX * scale;
                        double ty = bottomY + 2 - text.OffsetY * scale;
                        // 附属文字不得覆盖条码及静区，也不反向移动条码本体。
                        if (ty < bottomY) return BarcodePreviewStatus.ViewUnavailable;
                        if (!Fits(tx, ty, tw, th, frame.Size)) return BarcodePreviewStatus.ViewUnavailable;
                        textBox = new RectangleF((float)tx, (float)ty, (float)tw, (float)th);
                    }
                    double y = bottomY - height;
                    if (!Fits(x, y, width, height, frame.Size)) return BarcodePreviewStatus.ViewUnavailable;

                    int extraX = width - unitsW * module;
                    int extraY = height - barHeight - (top + bottom) * module;
                    int startX = (int)x + left * module + extraX / 2;
                    int startY = (int)y + top * module + extraY / 2;
                    using (var paper = new SolidBrush(a.InvertPreviewColors ? Color.Black : Color.White))
                    using (var ink = new SolidBrush(a.InvertPreviewColors ? Color.White : Color.Black))
                    {
                        graphics.SmoothingMode = SmoothingMode.None;
                        graphics.PixelOffsetMode = PixelOffsetMode.None;
                        graphics.FillRectangle(paper, (float)x, (float)y, width, height);
                        // 仅在屏幕内按连续黑色像素绘制整数矩形，不导出编码结构。
                        for (int row = 0; row < image.Height; row++)
                        {
                            int col = 0;
                            while (col < image.Width)
                            {
                                while (col < image.Width && image.GetPixel(col,row).R >= 128) col++;
                                int start = col;
                                while (col < image.Width && image.GetPixel(col,row).R < 128) col++;
                                if (col > start)
                                    graphics.FillRectangle(ink, startX + start * module,
                                        startY + row * module, (col - start) * module,
                                        linear ? barHeight : module);
                            }
                        }
                        if (font != null)
                        {
                            graphics.FillRectangle(paper, textBox);
                            var state = graphics.Save();
                            try
                            {
                                graphics.SetClip(textBox, CombineMode.Intersect);
                                graphics.TranslateTransform(textBox.X, textBox.Y);
                                graphics.ScaleTransform(textBox.Width / measured.Width, textBox.Height / measured.Height);
                                graphics.DrawString(value, font, ink, 0, 0, format);
                            }
                            finally { graphics.Restore(state); }
                        }
                    }
                    frame.RecordBounds(new RectangleF((float)x,(float)y,width,height));
                    if(font!=null)frame.RecordBounds(textBox);
                    return BarcodePreviewStatus.Drawn;
                }
                finally { font?.Dispose(); }
            }
        }

        private static BarcodeQuietZone DefaultQuietZone(BarcodeSymbology kind)
        {
            // 屏幕预览默认留白策略，不代表码制标准合规或实体扫码验收。
            switch (kind)
            {
                case BarcodeSymbology.QrCode: return new BarcodeQuietZone(4,4,4,4);
                case BarcodeSymbology.DataMatrix: return new BarcodeQuietZone(2,2,2,2);
                case BarcodeSymbology.Pdf417: return new BarcodeQuietZone(4,4,4,4);
                default: return new BarcodeQuietZone(11,11,2,2);
            }
        }

        private static bool ValidExtent(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value >= 1 && value <= MaxDimension;

        private static bool TryPixels(double value, out int pixels)
        {
            pixels = 0;
            if (!ValidExtent(value)) return false;
            pixels = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            return pixels >= 1;
        }

        private static bool Fits(double x, double y, double w, double h, Size size) =>
            !double.IsNaN(x) && !double.IsNaN(y) && x >= 0 && y >= 0 &&
            x + w <= size.Width && y + h <= size.Height;
    }
}
