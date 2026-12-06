using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>QR Code 的纠错等级请求。</summary>
    public enum QrErrorCorrection
    {
        /// <summary>L 等级。</summary>
        L,
        /// <summary>M 等级。</summary>
        M,
        /// <summary>Q 等级。</summary>
        Q,
        /// <summary>H 等级。</summary>
        H
    }

    /// <summary>QR Code 编码模式请求；具体可编码性由编码器判断。</summary>
    public enum QrEncodingMode
    {
        /// <summary>自动选择。</summary>
        Auto,
        /// <summary>数字。</summary>
        Numeric,
        /// <summary>字母数字。</summary>
        Alphanumeric,
        /// <summary>字节。</summary>
        Byte,
        /// <summary>日文汉字。</summary>
        Kanji
    }

    /// <summary>不可变 QR Code 专属配置，不生成二维码。</summary>
    public sealed class QrBarcodeOptions
    {
        #region 字段与属性

        /// <summary>请求的纠错等级。</summary>
        public QrErrorCorrection ErrorCorrection { get; }

        /// <summary>空值表示自动选择版本；指定版本为 1 至 40。</summary>
        public int? Version { get; }

        /// <summary>空值表示自动选择掩码；指定值为 0 至 7。</summary>
        public int? Mask { get; }

        /// <summary>编码模式请求。</summary>
        public QrEncodingMode Mode { get; }

        #endregion

        #region 构造函数

        /// <summary>完整验证并保存 QR Code 参数。</summary>
        /// <param name="errorCorrection">纠错等级。</param>
        /// <param name="version">可选版本。</param>
        /// <param name="mask">可选掩码。</param>
        /// <param name="mode">编码模式。</param>
        public QrBarcodeOptions(QrErrorCorrection errorCorrection = QrErrorCorrection.M,
            int? version = null, int? mask = null, QrEncodingMode mode = QrEncodingMode.Auto)
        {
            // 1、区分自动选择和具体值，不将版本 0 当成真实版本。
            if (!Enum.IsDefined(typeof(QrErrorCorrection), errorCorrection) ||
                !Enum.IsDefined(typeof(QrEncodingMode), mode))
            {
                throw new ArgumentException("QR Code 参数枚举未定义。");
            }

            if (version.HasValue && (version.Value < 1 || version.Value > 40))
            {
                throw new ArgumentOutOfRangeException(nameof(version));
            }

            if (mask.HasValue && (mask.Value < 0 || mask.Value > 7))
            {
                throw new ArgumentOutOfRangeException(nameof(mask));
            }

            // 2、保存用户选择，容量及内容校验留给独立编码器。
            ErrorCorrection = errorCorrection;
            Version = version;
            Mask = mask;
            Mode = mode;
        }

        #endregion
    }

    /// <summary>不可变 DataMatrix ECC200 配置；指定尺寸仍需编码器确认支持。</summary>
    public sealed class DataMatrixBarcodeOptions
    {
        #region 字段与属性

        /// <summary>指定矩阵行数；空值表示自动。</summary>
        public int? Rows { get; }

        /// <summary>指定矩阵列数；空值表示自动。</summary>
        public int? Columns { get; }

        #endregion

        #region 构造函数

        /// <summary>保存自动或完整的指定矩阵尺寸请求。</summary>
        /// <param name="rows">可选行数。</param>
        /// <param name="columns">可选列数。</param>
        public DataMatrixBarcodeOptions(int? rows = null, int? columns = null)
        {
            // 自动尺寸需要两者同时为空；指定尺寸必须同时提供正值。
            // 这里只限制输入范围，不宣称所有行列组合均符合 ECC200。
            if (rows.HasValue != columns.HasValue ||
                (rows.HasValue && (rows.Value <= 0 || rows.Value > 144 ||
                    columns.Value <= 0 || columns.Value > 144)))
            {
                throw new ArgumentException("DataMatrix 矩阵尺寸请求无效。");
            }

            Rows = rows;
            Columns = columns;
        }

        #endregion
    }

    /// <summary>不可变 PDF417 专属参数，仅表达编码请求。</summary>
    public sealed class Pdf417BarcodeOptions
    {
        #region 字段与属性

        /// <summary>指定行数；空值表示自动。</summary>
        public int? Rows { get; }

        /// <summary>指定列数；空值表示自动。</summary>
        public int? Columns { get; }

        /// <summary>指定纠错级别 0 至 8；空值表示自动。</summary>
        public int? ErrorCorrection { get; }

        /// <summary>是否请求缩短形式。</summary>
        public bool Compact { get; }

        #endregion

        #region 构造函数

        /// <summary>验证并保存 PDF417 配置请求。</summary>
        /// <param name="rows">可选行数，3 至 90。</param>
        /// <param name="columns">可选列数，1 至 30。</param>
        /// <param name="errorCorrection">可选纠错级别。</param>
        /// <param name="compact">是否请求缩短形式。</param>
        public Pdf417BarcodeOptions(int? rows = null, int? columns = null,
            int? errorCorrection = null, bool compact = false)
        {
            // 1、分别检查可选值；不在模型层推断实际容量。
            if (rows.HasValue && (rows.Value < 3 || rows.Value > 90))
            {
                throw new ArgumentOutOfRangeException(nameof(rows));
            }

            if (columns.HasValue && (columns.Value < 1 || columns.Value > 30))
            {
                throw new ArgumentOutOfRangeException(nameof(columns));
            }

            if (errorCorrection.HasValue && (errorCorrection.Value < 0 || errorCorrection.Value > 8))
            {
                throw new ArgumentOutOfRangeException(nameof(errorCorrection));
            }

            // 2、保存请求，联合约束由实际编码器验证。
            Rows = rows;
            Columns = columns;
            ErrorCorrection = errorCorrection;
            Compact = compact;
        }

        #endregion
    }

    /// <summary>不可变线性条码专属选项。</summary>
    public sealed class LinearBarcodeOptions
    {
        #region 字段与属性

        /// <summary>Code39 可选校验字符；不适用于其他码制。</summary>
        public bool Code39CheckCharacter { get; }

        /// <summary>Code39 可选字符间距请求，按模块倍数表示。</summary>
        public double? Code39InterCharacterGap { get; }

        #endregion

        #region 构造函数

        /// <summary>保存线性条码配置请求。</summary>
        /// <param name="code39CheckCharacter">是否请求 Code39 可选校验字符。</param>
        /// <param name="code39InterCharacterGap">可选非负间距倍数。</param>
        public LinearBarcodeOptions(bool code39CheckCharacter = false, double? code39InterCharacterGap = null)
        {
            if (code39InterCharacterGap.HasValue)
            {
                double gap = code39InterCharacterGap.Value;
                ObjectCoordinateRules.Check(gap, nameof(code39InterCharacterGap));
                if (gap < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(code39InterCharacterGap));
                }
            }

            Code39CheckCharacter = code39CheckCharacter;
            Code39InterCharacterGap = code39InterCharacterGap;
        }

        #endregion
    }

    /// <summary>
    /// 码制与专属参数的不可变联合配置。
    /// 每次仅允许一个参数组存在，防止跨码制错误解释纠错等级或校验字符。
    /// </summary>
    public sealed class BarcodeEncodingSettings
    {
        #region 字段与属性

        /// <summary>选中的码制。</summary>
        public BarcodeSymbology Symbology { get; }

        /// <summary>当前有效参数类别。</summary>
        public BarcodeFamily Family { get; }

        /// <summary>线性码配置，非线性码时为空。</summary>
        public LinearBarcodeOptions Linear { get; }

        /// <summary>QR Code 配置，其他码制时为空。</summary>
        public QrBarcodeOptions Qr { get; }

        /// <summary>DataMatrix 配置，其他码制时为空。</summary>
        public DataMatrixBarcodeOptions DataMatrix { get; }

        /// <summary>PDF417 配置，其他码制时为空。</summary>
        public Pdf417BarcodeOptions Pdf417 { get; }

        #endregion

        #region 构造函数

        /// <summary>内部构造，由公共工厂保证参数组互斥。</summary>
        /// <param name="symbology">码制。</param>
        /// <param name="family">类别。</param>
        /// <param name="linear">线性码参数。</param>
        /// <param name="qr">QR 参数。</param>
        /// <param name="dataMatrix">DataMatrix 参数。</param>
        /// <param name="pdf417">PDF417 参数。</param>
        private BarcodeEncodingSettings(BarcodeSymbology symbology, BarcodeFamily family,
            LinearBarcodeOptions linear, QrBarcodeOptions qr,
            DataMatrixBarcodeOptions dataMatrix, Pdf417BarcodeOptions pdf417)
        {
            Symbology = symbology;
            Family = family;
            Linear = linear;
            Qr = qr;
            DataMatrix = dataMatrix;
            Pdf417 = pdf417;
        }

        #endregion

        #region 公共方法

        /// <summary>按明确登记的码制创建默认参数。</summary>
        /// <param name="symbology">目标码制。</param>
        /// <returns>对应默认配置。</returns>
        public static BarcodeEncodingSettings CreateDefault(BarcodeSymbology symbology)
        {
            // 统一分派；未知码制不能静默降级成其他类型。
            switch (symbology)
            {
                case BarcodeSymbology.Code39:
                case BarcodeSymbology.Code128:
                case BarcodeSymbology.Ean13:
                case BarcodeSymbology.Ean8:
                case BarcodeSymbology.UpcA:
                    return ForLinear(symbology, new LinearBarcodeOptions());
                case BarcodeSymbology.QrCode:
                    return ForQr(new QrBarcodeOptions());
                case BarcodeSymbology.DataMatrix:
                    return ForDataMatrix(new DataMatrixBarcodeOptions());
                case BarcodeSymbology.Pdf417:
                    return ForPdf417(new Pdf417BarcodeOptions());
                default:
                    throw new ArgumentOutOfRangeException(nameof(symbology));
            }
        }

        /// <summary>创建线性码配置，拒绝矩阵码和不适用的 Code39 专属参数。</summary>
        /// <param name="symbology">线性码制。</param>
        /// <param name="options">线性码选项。</param>
        /// <returns>独立不可变配置。</returns>
        public static BarcodeEncodingSettings ForLinear(BarcodeSymbology symbology, LinearBarcodeOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (symbology != BarcodeSymbology.Code39 && symbology != BarcodeSymbology.Code128 &&
                symbology != BarcodeSymbology.Ean13 && symbology != BarcodeSymbology.Ean8 &&
                symbology != BarcodeSymbology.UpcA)
            {
                throw new ArgumentOutOfRangeException(nameof(symbology));
            }

            if (symbology != BarcodeSymbology.Code39 &&
                (options.Code39CheckCharacter || options.Code39InterCharacterGap.HasValue))
            {
                throw new ArgumentException("Code39 专属选项不适用于当前码制。", nameof(options));
            }

            return new BarcodeEncodingSettings(symbology, BarcodeFamily.Linear, options, null, null, null);
        }

        /// <summary>创建 QR Code 配置。</summary>
        /// <param name="options">QR 专属选项。</param>
        /// <returns>仅 QR 参数组有效的配置。</returns>
        public static BarcodeEncodingSettings ForQr(QrBarcodeOptions options)
        {
            return new BarcodeEncodingSettings(BarcodeSymbology.QrCode, BarcodeFamily.Matrix, null,
                options ?? throw new ArgumentNullException(nameof(options)), null, null);
        }

        /// <summary>创建 DataMatrix 配置。</summary>
        /// <param name="options">DataMatrix 专属选项。</param>
        /// <returns>仅 DataMatrix 参数组有效的配置。</returns>
        public static BarcodeEncodingSettings ForDataMatrix(DataMatrixBarcodeOptions options)
        {
            return new BarcodeEncodingSettings(BarcodeSymbology.DataMatrix, BarcodeFamily.Matrix, null, null,
                options ?? throw new ArgumentNullException(nameof(options)), null);
        }

        /// <summary>创建 PDF417 配置。</summary>
        /// <param name="options">PDF417 专属选项。</param>
        /// <returns>仅 PDF417 参数组有效的配置。</returns>
        public static BarcodeEncodingSettings ForPdf417(Pdf417BarcodeOptions options)
        {
            return new BarcodeEncodingSettings(BarcodeSymbology.Pdf417, BarcodeFamily.Stacked, null, null, null,
                options ?? throw new ArgumentNullException(nameof(options)));
        }

        #endregion
    }
}
