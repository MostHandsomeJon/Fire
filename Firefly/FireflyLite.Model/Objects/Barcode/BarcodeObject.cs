using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 统一离线条码对象。一维、矩阵、堆叠式码制只是内部配置差异。
    /// 保存原稿和属性，不持有编码图像、外部连接或设备资源。
    /// </summary>
    public sealed class BarcodeObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>统一条码业务类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Barcode;

        /// <summary>提供位置数据；实际包围盒尚未计算，不声明通用宽高能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.Position;

        /// <summary>原稿参考点。</summary>
        public PlanarPoint Position { get; private set; }

        /// <summary>固定编码内容原稿，不裁剪空白、不进行隐式转义。</summary>
        public string Content { get; private set; }

        /// <summary>不可变码制及专属编码配置。</summary>
        public BarcodeEncodingSettings Encoding { get; private set; }

        /// <summary>当前码制，由 Encoding 派生。</summary>
        public BarcodeSymbology Symbology => Encoding.Symbology;

        /// <summary>不可变离线外观配置。</summary>
        public BarcodeAppearanceSettings Appearance { get; private set; }

        /// <summary>不可变人可读文字配置。</summary>
        public HumanReadableTextSettings HumanReadableText { get; private set; }

        /// <summary>复用文字对象的变量片段示例配置。</summary>
        public VariableTextSettings Variables { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认 Code128 离线对象，未执行编码验证。</summary>
        public BarcodeObject() : base("条码")
        {
            Position = default(PlanarPoint);
            Content = "Firefly-001";
            Encoding = BarcodeEncodingSettings.CreateDefault(BarcodeSymbology.Code128);
            Appearance = new BarcodeAppearanceSettings(new BarcodeSizeSettings());
            HumanReadableText = new HumanReadableTextSettings(false,
                new FontSettings(TextFontKind.TrueType, "Arial"), new TextLayoutSettings(2));
            Variables = new VariableTextSettings(false, new VariableTextPart[0]);
        }

        #endregion

        #region 公共方法

        /// <summary>更新原稿位置及平面高度。</summary>
        /// <param name="position">二维位置。</param>
        /// <param name="z">平面高度。</param>
        public void SetPosition(PlanarPoint position, double z)
        {
            ObjectCoordinateRules.Check(z, nameof(z));
            Position = position;
            Z = z;
        }

        /// <summary>整体应用条码专属属性；失败时保留原有属性。</summary>
        /// <param name="content">固定内容原稿，允许编辑阶段为空。</param>
        /// <param name="encoding">合法的码制配置。</param>
        /// <param name="appearance">合法的外观配置。</param>
        /// <param name="humanReadableText">合法的附属文字配置。</param>
        /// <param name="variables">合法的变量片段配置。</param>
        public void SetBarcodeProperties(string content, BarcodeEncodingSettings encoding,
            BarcodeAppearanceSettings appearance, HumanReadableTextSettings humanReadableText,
            VariableTextSettings variables)
        {
            // 1、仅校验编辑数据结构，具体内容容量及校验位由实际编码器验证。
            if (content == null || content.Length > VariableTextSettings.MaxTextLength)
            {
                throw new ArgumentException("条码原稿为空引用或超过编辑上限。", nameof(content));
            }

            if (encoding == null || appearance == null || humanReadableText == null || variables == null)
            {
                throw new ArgumentException("条码属性组不能为空。");
            }

            // 2、全部通过后一次替换属性；不可变配置不会污染其他副本。
            Content = content;
            Encoding = encoding;
            Appearance = appearance;
            HumanReadableText = humanReadableText;
            Variables = variables;
        }

        /// <summary>
        /// 切换码制并重建该码制默认选项，保留内容、位置及公共外观。
        /// 同一码制重复选择不会清除已编辑选项。
        /// </summary>
        /// <param name="symbology">目标码制。</param>
        public void ChangeSymbology(BarcodeSymbology symbology)
        {
            if (symbology == Symbology)
            {
                return;
            }

            // 先验证目标码制，成功后仅替换编码配置。
            Encoding = BarcodeEncodingSettings.CreateDefault(symbology);
        }

        /// <summary>返回离线原稿或人工示例，不执行编码和变量求值。</summary>
        /// <returns>用于后续预览输入的文字。</returns>
        public string GetPreviewContent()
        {
            return Variables.Enabled ? Variables.GetSampleText() : Content;
        }

        #endregion

        #region 保护方法

        /// <summary>复制完整条码原稿和配置，安全共享不可变属性。</summary>
        /// <returns>独立可编辑条码对象。</returns>
        protected override PlanarObject CopyGeometry()
        {
            var copy = new BarcodeObject();
            copy.SetPosition(Position, Z);
            copy.SetBarcodeProperties(Content, Encoding, Appearance, HumanReadableText, Variables);
            return copy;
        }

        #endregion
    }
}
