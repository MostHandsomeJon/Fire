using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using FireflyLite.Model.Objects;
using ZXing;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// QR Code 固定像素离线位图预览。仅调用第三方屏幕编码器，
    /// 不输出编码矩阵、轮廓、实际尺寸或设备数据。
    /// </summary>
    internal sealed class QrBarcodeScreenEncoder : IBarcodeScreenEncoder
    {
        #region 常量

        /// <summary>屏幕预览请求尺寸（像素），与实际对象尺寸无关。</summary>
        private const int PreviewSize = 240;

        /// <summary>屏幕预览 UTF-8 输入资源限制，不代表 QR 码制容量。</summary>
        private const int MaxBytes = 2048;

        #endregion

        #region 公共方法

        /// <summary>验证请求并尝试创建临时位图，不代表已显示或扫码验证。</summary>
        /// <param name="request">冻结的预览请求。</param>
        /// <returns>预检状态。</returns>
        public BarcodePreviewStatus Check(BarcodePreviewRequest request)
        {
            using (var image = TryCreate(request, out var status))
                return status;
        }

        /// <summary>仅在当前视图完整显示固定像素位图，不修改原稿。</summary>
        /// <param name="graphics">调用方持有的屏幕绘图上下文。</param>
        /// <param name="request">冻结的预览请求。</param>
        /// <param name="frame">当前屏幕显示帧。</param>
        /// <returns>显示状态。</returns>
        public BarcodePreviewStatus Draw(Graphics graphics, BarcodePreviewRequest request, CanvasRenderFrame frame)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            using (var image = TryCreate(request, out var status))
            {
                if (image == null) return status;

                // 1、仅接受当前显示快照中的同一请求，不使用已过期请求。
                CanvasReference reference = null;
                foreach (var item in frame.Scene.Items)
                    if (item.Id == request.ObjectId && ReferenceEquals(item.BarcodePreview, request))
                    {
                        reference = item;
                        break;
                    }
                if (reference == null || !reference.Visible) return BarcodePreviewStatus.Failed;

                // 2、固定像素显示在参考点右上方，禁止裁切和隐式缩放。
                var box = frame.GetReferenceFrame(reference);
                double x = Math.Round(box.X) + 8, y = Math.Round(box.Y) - image.Height - 8;
                if (double.IsNaN(x) || double.IsNaN(y) || x < 0 || y < 0 ||
                    x + image.Width > frame.Size.Width || y + image.Height > frame.Size.Height)
                    return BarcodePreviewStatus.ViewUnavailable;

                graphics.DrawImageUnscaled(image, (int)x, (int)y);
                return BarcodePreviewStatus.Drawn;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>创建短生命周期屏幕位图，保留编码器默认静区和 ECI 行为。</summary>
        /// <param name="request">冻结的预览请求。</param>
        /// <param name="status">成功或拒绝状态。</param>
        /// <returns>由调用方释放的位图，失败时为空。</returns>
        private static Bitmap TryCreate(BarcodePreviewRequest request, out BarcodePreviewStatus status)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            status = Validate(request);
            if (status != BarcodePreviewStatus.Ready) return null;
            try
            {
                // 1、映射明确的 QR 参数；自动版本和掩码保留为空。
                var qr = request.Encoding.Qr;
                var options = new QrCodeEncodingOptions
                {
                    Width = PreviewSize,
                    Height = PreviewSize,
                    PureBarcode = true,
                    CharacterSet = "UTF-8",
                    DisableECI = false,
                    QrCompact = false,
                    ErrorCorrection = ToErrorCorrection(qr.ErrorCorrection),
                    QrVersion = qr.Version,
                    QrMaskPattern = qr.Mask
                };

                // 2、只请求屏幕 Bitmap，不读取或保存编码模块。
                var writer = new BarcodeWriter { Format = BarcodeFormat.QR_CODE, Options = options };
                var bitmap = writer.Write(request.Content);
                if (bitmap == null || bitmap.Width != PreviewSize || bitmap.Height != PreviewSize)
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

        /// <summary>检查本阶段支持的配置，不静默覆盖强制模式或其他外观。</summary>
        private static BarcodePreviewStatus Validate(BarcodePreviewRequest request)
        {
            if (request.Encoding.Symbology != BarcodeSymbology.QrCode)
                return BarcodePreviewStatus.AdapterUnavailable;
            if (request.Content.Length == 0) return BarcodePreviewStatus.EmptyContent;
            if (request.Content.Length > BarcodePreviewService.MaxPreviewCharacters)
                return BarcodePreviewStatus.InputLimitExceeded;

            // 不接受无效 UTF-16 代理项；避免 UTF-8 转换时替换正式内容。
            try
            {
                if (new UTF8Encoding(false, true).GetByteCount(request.Content) > MaxBytes)
                    return BarcodePreviewStatus.InputLimitExceeded;
            }
            catch (EncoderFallbackException) { return BarcodePreviewStatus.InvalidContent; }

            if (request.Encoding.Qr.Mode != QrEncodingMode.Auto ||
                request.Appearance.Size.IsFixed || request.Appearance.QuietZone != null ||
                request.Appearance.InvertPreviewColors || request.HumanReadableText.Enabled)
                return BarcodePreviewStatus.UnsupportedOptions;

            return BarcodePreviewStatus.Ready;
        }

        /// <summary>按明确枚举映射纠错等级，不依赖第三方枚举数值。</summary>
        private static ErrorCorrectionLevel ToErrorCorrection(QrErrorCorrection value)
        {
            switch (value)
            {
                case QrErrorCorrection.L: return ErrorCorrectionLevel.L;
                case QrErrorCorrection.M: return ErrorCorrectionLevel.M;
                case QrErrorCorrection.Q: return ErrorCorrectionLevel.Q;
                case QrErrorCorrection.H: return ErrorCorrectionLevel.H;
                default: throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        #endregion
    }
}
