using System;
using System.Collections.Generic;
using System.Drawing;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线屏幕预览的分阶段状态；通过检查不表示已成功编码。</summary>
    public enum BarcodePreviewStatus
    {
        /// <summary>适配器检查通过，尚未绘制。</summary>
        Ready,
        /// <summary>适配器报告屏幕绘制完成，不代表扫码验证通过。</summary>
        Drawn,
        /// <summary>固定原稿或变量示例为空。</summary>
        EmptyContent,
        /// <summary>超过本阶段屏幕预览输入限制。</summary>
        InputLimitExceeded,
        /// <summary>码制尚未登记屏幕适配器。</summary>
        AdapterUnavailable,
        /// <summary>适配器拒绝内容。</summary>
        InvalidContent,
        /// <summary>适配器不支持所请求参数。</summary>
        UnsupportedOptions,
        /// <summary>适配器报告预览失败。</summary>
        Failed,
        /// <summary>当前屏幕无法完整显示预览位图。</summary>
        ViewUnavailable
    }

    /// <summary>离线条码屏幕请求；只冻结原稿配置，不读取外部变量。</summary>
    public sealed class BarcodePreviewRequest
    {
        #region 属性

        /// <summary>原稿身份，仅供显示关联。</summary>
        public Guid ObjectId { get; }

        /// <summary>固定原稿或人工示例，原样保留空白。</summary>
        public string Content { get; }

        /// <summary>是否使用人工变量示例。</summary>
        public bool IsSample { get; }

        /// <summary>不可变码制配置。</summary>
        public BarcodeEncodingSettings Encoding { get; }

        /// <summary>不可变屏幕外观请求。</summary>
        public BarcodeAppearanceSettings Appearance { get; }

        /// <summary>不可变附属文字请求。</summary>
        public HumanReadableTextSettings HumanReadableText { get; }

        #endregion

        /// <summary>从独立正式原稿或属性候选捕获显示请求。</summary>
        /// <param name="item">条码对象。</param>
        public BarcodePreviewRequest(BarcodeObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            ObjectId = item.Id;
            Content = item.GetPreviewContent();
            IsSample = item.Variables.Enabled;
            Encoding = item.Encoding;
            Appearance = item.Appearance;
            HumanReadableText = item.HumanReadableText;
        }
    }

    /// <summary>单个码制的离线屏幕编码适配契约。</summary>
    public interface IBarcodeScreenEncoder
    {
        /// <summary>检查内容与全部适用配置，不修改请求，不访问外部数据。</summary>
        /// <param name="request">冻结的屏幕预览请求。</param>
        /// <returns>Ready 或明确的拒绝状态；不可返回 Drawn。</returns>
        BarcodePreviewStatus Check(BarcodePreviewRequest request);

        /// <summary>只在调用期间使用当前屏幕 Graphics，不输出编码模块、轮廓或设备数据。</summary>
        /// <param name="graphics">调用方持有的屏幕上下文。</param>
        /// <param name="request">已通过检查的显示请求。</param>
        /// <param name="frame">当前屏幕显示帧。</param>
        /// <returns>Drawn 或明确失败状态；失败不得绘制伪造条码。</returns>
        BarcodePreviewStatus Draw(Graphics graphics, BarcodePreviewRequest request, CanvasRenderFrame frame);
    }

    /// <summary>按明确码制登记和调度离线屏幕适配器，不自动降级成其他码制。</summary>
    public sealed class BarcodePreviewService
    {
        #region 字段

        /// <summary>屏幕请求字符上限，不是具体码制的容量标准。</summary>
        public const int MaxPreviewCharacters = 4096;

        private readonly Dictionary<BarcodeSymbology, IBarcodeScreenEncoder> _encoders =
            new Dictionary<BarcodeSymbology, IBarcodeScreenEncoder>();

        #endregion

        /// <summary>复制适配器映射；默认不登记任何编码器。</summary>
        /// <param name="encoders">可选的明确码制适配器；由调用方持有。</param>
        public BarcodePreviewService(IEnumerable<KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>> encoders = null)
        {
            if (encoders == null) return;
            foreach (var pair in encoders)
            {
                if (!Enum.IsDefined(typeof(BarcodeSymbology), pair.Key) ||
                    pair.Value == null || _encoders.ContainsKey(pair.Key))
                    throw new ArgumentException("条码适配器登记无效或重复。", nameof(encoders));
                _encoders.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>创建工程窗口与属性页共用的八种码制屏幕预览服务。</summary>
        public static BarcodePreviewService CreateScreenPreview()
        {
            var linear = new LinearBarcodeScreenEncoder();
            return new BarcodePreviewService(new[]
            {
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.Code39, linear),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.Code128, linear),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.Ean13, linear),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.Ean8, linear),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.UpcA, linear),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.QrCode, new QrBarcodeScreenEncoder()),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.DataMatrix, new MatrixStackedBarcodeScreenEncoder()),
                new KeyValuePair<BarcodeSymbology, IBarcodeScreenEncoder>(BarcodeSymbology.Pdf417, new MatrixStackedBarcodeScreenEncoder())
            });
        }

        /// <summary>执行公共输入预检及指定码制适配器检查。</summary>
        public BarcodePreviewStatus Check(BarcodePreviewRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            // 1、空字符串与空格原稿不同；具体字符集由编码器验证。
            if (request.Content.Length == 0) return BarcodePreviewStatus.EmptyContent;
            if (request.Content.Length > MaxPreviewCharacters) return BarcodePreviewStatus.InputLimitExceeded;

            // 2、无适配器时不得声称码制内容合法或已编码。
            if (!_encoders.TryGetValue(request.Encoding.Symbology, out var encoder))
                return BarcodePreviewStatus.AdapterUnavailable;
            var status = encoder.Check(request);
            return status == BarcodePreviewStatus.Drawn ||
                !Enum.IsDefined(typeof(BarcodePreviewStatus), status)
                ? BarcodePreviewStatus.Failed : status;
        }

        /// <summary>通过检查后才分发屏幕绘制，恢复调用方绘图状态。</summary>
        public BarcodePreviewStatus Draw(Graphics graphics, BarcodePreviewRequest request, CanvasRenderFrame frame)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Content.Length == 0) return BarcodePreviewStatus.EmptyContent;
            if (request.Content.Length > MaxPreviewCharacters) return BarcodePreviewStatus.InputLimitExceeded;
            if (!_encoders.TryGetValue(request.Encoding.Symbology, out var encoder))
                return BarcodePreviewStatus.AdapterUnavailable;
            // 内置编码器的 Draw 已完整预检并创建位图；外部适配器仍保留先 Check 的契约。
            bool builtIn = encoder is LinearBarcodeScreenEncoder || encoder is QrBarcodeScreenEncoder ||
                encoder is MatrixStackedBarcodeScreenEncoder;
            var status = builtIn ? BarcodePreviewStatus.Ready : Check(request);
            if (status != BarcodePreviewStatus.Ready) return status;
            var state = graphics.Save();
            try
            {
                status = encoder.Draw(graphics, request, frame);
                return status == BarcodePreviewStatus.Ready ||
                    !Enum.IsDefined(typeof(BarcodePreviewStatus), status)
                    ? BarcodePreviewStatus.Failed : status;
            }
            finally { graphics.Restore(state); }
        }

        /// <summary>公共中文状态说明，不把预检通过写成实际编码成功。</summary>
        public static string Describe(BarcodePreviewStatus status)
        {
            switch (status)
            {
                case BarcodePreviewStatus.Ready: return "预检通过，尚未绘制";
                case BarcodePreviewStatus.Drawn: return "按视图比例量化预览，未验证扫码";
                case BarcodePreviewStatus.ViewUnavailable: return "当前视图无法完整显示条码";
                case BarcodePreviewStatus.EmptyContent: return "条码预览内容为空";
                case BarcodePreviewStatus.InputLimitExceeded: return "超出条码屏幕预览长度上限";
                case BarcodePreviewStatus.AdapterUnavailable: return "当前码制编码适配尚未接入";
                case BarcodePreviewStatus.InvalidContent: return "当前码制内容不支持";
                case BarcodePreviewStatus.UnsupportedOptions: return "当前码制参数组合不支持";
                default: return "条码屏幕预览失败";
            }
        }
    }
}
