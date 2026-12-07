using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 文字对象专属离线原稿。复用现有不可变字体、排版、造型和变量片段配置，
    /// 不持有字体句柄、预览图形、外部连接或求值结果。
    /// </summary>
    public sealed class ProjectTextData
    {
        /// <summary>固定原稿，保留原始换行、空格及空字符串。</summary>
        public string Content { get; }

        /// <summary>不可变字体类别、名称及样式配置。</summary>
        public FontSettings Font { get; }

        /// <summary>不可变文字排版配置。</summary>
        public TextLayoutSettings Layout { get; }

        /// <summary>不可变文字造型配置，包括可选参考对象身份。</summary>
        public TextShapeSettings Shape { get; }

        /// <summary>不可变变量片段和人工示例；禁用时同样保留原始配置。</summary>
        public VariableTextSettings Variables { get; }

        /// <summary>构造完整文字专属数据，不创建额外字体或外部来源。</summary>
        /// <param name="content">固定文字原稿，允许空字符串。</param>
        /// <param name="font">现有不可变字体属性。</param>
        /// <param name="layout">现有不可变排版属性。</param>
        /// <param name="shape">现有不可变造型属性。</param>
        /// <param name="variables">现有不可变变量配置。</param>
        public ProjectTextData(string content, FontSettings font, TextLayoutSettings layout,
            TextShapeSettings shape, VariableTextSettings variables)
        {
            // 1、核对文本及引用完整性。身份相关的自引用校验由对象记录恢复时完成。
            if (content == null || content.Length > VariableTextSettings.MaxTextLength)
                throw new ArgumentException("文字原稿为空引用或超过编辑上限。", nameof(content));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (shape == null) throw new ArgumentNullException(nameof(shape));
            if (variables == null) throw new ArgumentNullException(nameof(variables));

            // 2、所有属性组已经由原模型构造并校验，且不可变。
            // 安全共享配置，避免复制一套字体和排版属性定义。
            Content = content;
            Font = font;
            Layout = layout;
            Shape = shape;
            Variables = variables;
        }
    }
}
