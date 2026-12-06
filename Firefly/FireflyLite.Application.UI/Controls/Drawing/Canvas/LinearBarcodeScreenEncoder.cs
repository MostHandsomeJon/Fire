using System;
using System.Drawing;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;
using ZXing;
using ZXing.Common;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>一维码离线屏幕位图适配；固定像素预览，不提供实际毫米尺寸或几何输出。</summary>
    internal sealed class LinearBarcodeScreenEncoder : IBarcodeScreenEncoder
    {
        #region 字段与属性

        /// <summary>限制单个屏幕预览的输入及位图大小。</summary>
        private const int MaxContentLength = 80;
        private const int PreviewWidth = 320;
        private const int PreviewHeight = 80;
        private const int MaxBitmapWidth = 1600;
        private const string Code39Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";

        #endregion

        #region 公共方法

        /// <summary>校验配置并尝试创建临时位图，成功不代表已显示或扫码验证。</summary>
        public BarcodePreviewStatus Check(BarcodePreviewRequest request)
        {
            using (var image = TryCreate(request, out var status))
                return status;
        }

        /// <summary>仅在当前客户区内原尺寸显示临时位图，释放后不保留像素数据。</summary>
        public BarcodePreviewStatus Draw(Graphics graphics, BarcodePreviewRequest request, CanvasRenderFrame frame)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            using (var image = TryCreate(request, out var status))
            {
                if (image == null) return status;

                // 1、从当前显示快照查找原稿参考点，不将位图尺寸写回对象。
                CanvasReference reference = null;
                foreach (var item in frame.Scene.Items)
                    if (item.Id == request.ObjectId && ReferenceEquals(item.BarcodePreview, request))
                    {
                        reference = item;
                        break;
                    }
                if (reference == null || !reference.Visible) return BarcodePreviewStatus.Failed;
                var box = frame.GetReferenceFrame(reference);
                double x = Math.Round(box.X) + 8, y = Math.Round(box.Y) - image.Height - 8;

                // 2、拒绝裁切显示，避免残缺码图被误解为完整预览。
                if (double.IsNaN(x) || double.IsNaN(y) || x < 0 || y < 0 ||
                    x + image.Width > frame.Size.Width || y + image.Height > frame.Size.Height)
                    return BarcodePreviewStatus.ViewUnavailable;

                graphics.DrawImageUnscaled(image, (int)x, (int)y);
                return BarcodePreviewStatus.Drawn;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>调用第三方库生成短生命周期屏幕位图，失败返回明确状态。</summary>
        private static Bitmap TryCreate(BarcodePreviewRequest request, out BarcodePreviewStatus status)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            status = Validate(request, out var format);
            if (status != BarcodePreviewStatus.Ready) return null;
            try
            {
                // 仅使用库默认留白和固定屏幕像素，不提取或导出条码结构。
                var writer = new BarcodeWriter
                {
                    Format = format,
                    Options = new EncodingOptions { Width = PreviewWidth, Height = PreviewHeight, PureBarcode = true }
                };
                var bitmap = writer.Write(request.Content);
                if (bitmap == null || bitmap.Width > MaxBitmapWidth || bitmap.Height != PreviewHeight)
                {
                    bitmap?.Dispose();
                    status = BarcodePreviewStatus.ViewUnavailable;
                    return null;
                }
                return bitmap;
            }
            catch (ArgumentException) { status = BarcodePreviewStatus.InvalidContent; return null; }
            catch (WriterException) { status = BarcodePreviewStatus.InvalidContent; return null; }
            catch (ExternalException) { status = BarcodePreviewStatus.Failed; return null; }
            catch (InvalidOperationException) { status = BarcodePreviewStatus.Failed; return null; }
        }

        /// <summary>检查本阶段允许的内容及参数，实际校验位交由编码库验证。</summary>
        private static BarcodePreviewStatus Validate(BarcodePreviewRequest request, out BarcodeFormat format)
        {
            format = default(BarcodeFormat);
            if (request.Content.Length == 0) return BarcodePreviewStatus.EmptyContent;
            if (request.Content.Length > MaxContentLength) return BarcodePreviewStatus.InputLimitExceeded;
            if (request.Encoding.Family != BarcodeFamily.Linear) return BarcodePreviewStatus.AdapterUnavailable;

            // 1、非默认外观与附属文字留待独立显示阶段，不能静默忽略。
            if (request.Appearance.Size.IsFixed || request.Appearance.QuietZone != null ||
                request.Appearance.InvertPreviewColors || request.HumanReadableText.Enabled ||
                request.Encoding.Linear.Code39CheckCharacter ||
                request.Encoding.Linear.Code39InterCharacterGap.HasValue)
                return BarcodePreviewStatus.UnsupportedOptions;

            // 2、只支持标准基础字符，不隐式转换大小写、扩展字符或裁剪空白。
            int digits = 0;
            switch (request.Encoding.Symbology)
            {
                case BarcodeSymbology.Code39:
                    format = BarcodeFormat.CODE_39;
                    foreach (char c in request.Content)
                        if (Code39Characters.IndexOf(c) < 0) return BarcodePreviewStatus.InvalidContent;
                    break;
                case BarcodeSymbology.Code128:
                    format = BarcodeFormat.CODE_128;
                    foreach (char c in request.Content)
                        if (c < ' ' || c > '~') return BarcodePreviewStatus.InvalidContent;
                    break;
                case BarcodeSymbology.Ean13: format = BarcodeFormat.EAN_13; digits = 13; break;
                case BarcodeSymbology.Ean8: format = BarcodeFormat.EAN_8; digits = 8; break;
                case BarcodeSymbology.UpcA: format = BarcodeFormat.UPC_A; digits = 12; break;
                default: return BarcodePreviewStatus.AdapterUnavailable;
            }
            if (digits != 0)
            {
                if (request.Content.Length != digits && request.Content.Length != digits - 1)
                    return BarcodePreviewStatus.InvalidContent;
                foreach (char c in request.Content)
                    if (c < '0' || c > '9') return BarcodePreviewStatus.InvalidContent;
            }
            return BarcodePreviewStatus.Ready;
        }

        #endregion
    }
}
