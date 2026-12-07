using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 统一条码对象的离线专属原稿。码制差异由不可变编码配置表达，
    /// 不拆分一维码、矩阵码或堆叠式码，不保存编码结果及外部连接。
    /// </summary>
    public sealed class ProjectBarcodeData
    {
        /// <summary>固定编码内容原稿，保留空白和空字符串。</summary>
        public string Content { get; }

        /// <summary>已有不可变码制及互斥编码选项。</summary>
        public BarcodeEncodingSettings Encoding { get; }

        /// <summary>已有不可变离线显示尺寸、静区及反色配置。</summary>
        public BarcodeAppearanceSettings Appearance { get; }

        /// <summary>已有不可变附属文字配置，包括禁用时保留的设置。</summary>
        public HumanReadableTextSettings HumanReadableText { get; }

        /// <summary>已有不可变变量片段和人工示例，不执行真实变量读取。</summary>
        public VariableTextSettings Variables { get; }

        /// <summary>建立完整条码原稿属性，不执行编码或内容容量判断。</summary>
        /// <param name="content">固定原稿，允许空字符串。</param>
        /// <param name="encoding">经过原模型校验的编码配置。</param>
        /// <param name="appearance">经过原模型校验的外观配置。</param>
        /// <param name="humanReadableText">经过原模型校验的附属文字配置。</param>
        /// <param name="variables">经过原模型校验的变量片段配置。</param>
        public ProjectBarcodeData(string content, BarcodeEncodingSettings encoding,
            BarcodeAppearanceSettings appearance, HumanReadableTextSettings humanReadableText,
            VariableTextSettings variables)
        {
            // 1、检查编辑数据结构及文本上限，允许尚未完成的空原稿。
            if (content == null || content.Length > VariableTextSettings.MaxTextLength)
                throw new ArgumentException("条码原稿为空引用或超过编辑上限。", nameof(content));
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));
            if (appearance == null) throw new ArgumentNullException(nameof(appearance));
            if (humanReadableText == null) throw new ArgumentNullException(nameof(humanReadableText));
            if (variables == null) throw new ArgumentNullException(nameof(variables));

            // 2、属性组均不可变且经过原模型验证，直接复用避免重复定义码制及显示字段。
            // 不因属性暂未生效而清空配置，也不使用预览示例替换固定原稿。
            Content = content;
            Encoding = encoding;
            Appearance = appearance;
            HumanReadableText = humanReadableText;
            Variables = variables;
        }
    }
}
