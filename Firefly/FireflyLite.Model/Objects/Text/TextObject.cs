using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 统一离线文字对象。原稿、字体、排版、造型及变量示例分组保存，
    /// 不持有字体句柄、渲染结果、设备对象或外部连接。
    /// </summary>
    public sealed class TextObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>唯一文字对象类型，条码独立管理。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Text;

        /// <summary>支持编辑位置；实际包围盒尚未测量，不宣称支持通用宽高面板。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.Position;

        /// <summary>原稿放置参考点，具体定位点转换留待公共属性契约。</summary>
        public PlanarPoint Position { get; private set; }

        /// <summary>固定文本原稿，保留换行和空格。</summary>
        public string Content { get; private set; }

        /// <summary>不可变字体属性。</summary>
        public FontSettings Font { get; private set; }

        /// <summary>不可变排版属性。</summary>
        public TextLayoutSettings Layout { get; private set; }

        /// <summary>不可变造型配置。</summary>
        public TextShapeSettings Shape { get; private set; }

        /// <summary>不可变变量片段及离线示例配置。</summary>
        public VariableTextSettings Variables { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>建立可编辑的默认文字对象；字体可用性尚未验证。</summary>
        public TextObject() : base("文字")
        {
            Position = default(PlanarPoint);
            Content = "Firefly";
            Font = new FontSettings(TextFontKind.TrueType, "Arial");
            Layout = new TextLayoutSettings();
            Shape = TextShapeSettings.Plain();
            Variables = new VariableTextSettings(false, new VariableTextPart[0]);
        }

        #endregion

        #region 公共方法

        /// <summary>设置原稿参考位置及平面高度。</summary>
        /// <param name="position">二维参考点。</param>
        /// <param name="z">平面高度。</param>
        public void SetPosition(PlanarPoint position, double z)
        {
            ObjectCoordinateRules.Check(z, nameof(z));
            Position = position;
            Z = z;
        }

        /// <summary>整体应用文字专属配置，失败时原属性保持不变。</summary>
        /// <param name="content">固定文本原稿，允许空字符串。</param>
        /// <param name="font">已验证字体配置。</param>
        /// <param name="layout">已验证排版配置。</param>
        /// <param name="shape">已验证造型配置。</param>
        /// <param name="variables">已验证变量示例配置。</param>
        public void SetTextProperties(string content, FontSettings font, TextLayoutSettings layout,
            TextShapeSettings shape, VariableTextSettings variables)
        {
            // 1、完整验证引用及文本大小，禁止文字直接引用自身为参考曲线。
            if (content == null || content.Length > VariableTextSettings.MaxTextLength)
            {
                throw new ArgumentException("文字内容为空引用或超过编辑上限。", nameof(content));
            }

            if (font == null || layout == null || shape == null || variables == null)
            {
                throw new ArgumentException("文字属性组不能为空。");
            }

            if (shape.Curve != null && shape.Curve.ReferenceObjectId == Id)
            {
                throw new ArgumentException("文字不能引用自身为参考曲线。", nameof(shape));
            }

            // 2、所有属性组均不可变，整体替换而不是逐项改写共享配置。
            Content = content;
            Font = font;
            Layout = layout;
            Shape = shape;
            Variables = variables;
        }

        /// <summary>返回固定原稿或人工填写的组合示例，不执行真实变量求值。</summary>
        /// <returns>仅供离线预览的文字内容。</returns>
        public string GetPreviewText()
        {
            return Variables.Enabled ? Variables.GetSampleText() : Content;
        }

        #endregion

        #region 保护方法

        /// <summary>复制完整文字数据；不可变属性组可安全共享。</summary>
        /// <returns>独立可编辑文字对象。</returns>
        protected override PlanarObject CopyGeometry()
        {
            var copy = new TextObject();
            copy.SetPosition(Position, Z);
            copy.SetTextProperties(Content, Font, Layout, Shape, Variables);
            return copy;
        }

        #endregion
    }
}
