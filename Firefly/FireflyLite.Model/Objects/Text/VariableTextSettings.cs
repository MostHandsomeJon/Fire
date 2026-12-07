using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>手册所列文字来源类别，仅用于离线配置及界面示例，不执行来源读取。</summary>
    public enum TextSourceKind
    {
        /// <summary>固定文本片段。</summary>
        Literal = 0,
        /// <summary>序列号配置引用。</summary>
        SerialNumber = 1,
        /// <summary>日期配置引用。</summary>
        Date = 2,
        /// <summary>时间配置引用。</summary>
        Time = 3,
        /// <summary>网络来源配置引用。</summary>
        Network = 4,
        /// <summary>串口来源配置引用。</summary>
        SerialPort = 5,
        /// <summary>文件来源配置引用。</summary>
        File = 6,
        /// <summary>人工输入配置引用。</summary>
        Keyboard = 7,
        /// <summary>数据库来源配置引用。</summary>
        Database = 8
    }

    /// <summary>不可变文字片段，保存逻辑来源及人工填写的离线预览示例。</summary>
    public sealed class VariableTextPart
    {
        #region 字段与属性

        /// <summary>片段来源类别。</summary>
        public TextSourceKind Kind { get; }

        /// <summary>外部来源的逻辑配置键；固定片段为空。不保存连接信息或凭据。</summary>
        public string SourceKey { get; }

        /// <summary>人工指定的示例文本；固定片段即实际固定内容。</summary>
        public string SampleText { get; }

        #endregion

        #region 构造函数

        /// <summary>建立独立片段，拒绝未知来源及空配置键。</summary>
        /// <param name="kind">来源类型。</param>
        /// <param name="sourceKey">逻辑配置键；固定片段为空。</param>
        /// <param name="sampleText">离线示例，可为空字符串但不可为空引用。</param>
        public VariableTextPart(TextSourceKind kind, string sourceKey, string sampleText)
        {
            // 1、验证类别及来源身份，不解释来源键或访问外部资源。
            if (!Enum.IsDefined(typeof(TextSourceKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (kind == TextSourceKind.Literal ? !string.IsNullOrWhiteSpace(sourceKey) : string.IsNullOrWhiteSpace(sourceKey))
            {
                throw new ArgumentException("来源键与文字片段类型不一致。", nameof(sourceKey));
            }

            if (sampleText == null || sampleText.Length > VariableTextSettings.MaxTextLength)
            {
                throw new ArgumentException("示例文本为空引用或超过编辑上限。", nameof(sampleText));
            }

            // 2、只保存不可变字符串，离线示例不代表真实外部数据。
            Kind = kind;
            SourceKey = string.IsNullOrWhiteSpace(sourceKey) ? string.Empty : sourceKey.Trim();
            SampleText = sampleText;
        }

        #endregion
    }

    /// <summary>不可变有序片段配置，支持固定文本与多个来源组合；不执行变量求值。</summary>
    public sealed class VariableTextSettings
    {
        #region 字段与属性

        /// <summary>离线文本编辑上限，按 UTF-16 代码单元计数。</summary>
        public const int MaxTextLength = 65536;

        /// <summary>离线变量片段数量上限。</summary>
        public const int MaxParts = 1024;

        /// <summary>是否启用组合文本示例。</summary>
        public bool Enabled { get; }

        /// <summary>有序只读片段列表，禁用时可保留原配置。</summary>
        public IReadOnlyList<VariableTextPart> Parts { get; }

        #endregion

        #region 构造函数

        /// <summary>复制并校验变量片段数据。</summary>
        /// <param name="enabled">是否启用。</param>
        /// <param name="parts">有序片段，禁用时允许空集合。</param>
        public VariableTextSettings(bool enabled, IEnumerable<VariableTextPart> parts)
        {
            // 1、限制片段数量及文本总量，避免无界枚举进入编辑模型。
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            var copy = parts.Take(MaxParts + 1).ToArray();
            if (copy.Length > MaxParts || (enabled && copy.Length == 0) ||
                copy.Any(p => p == null) || copy.Sum(p => (long)p.SampleText.Length) > MaxTextLength)
            {
                throw new ArgumentException("变量片段数量或文本长度无效。", nameof(parts));
            }

            // 2、片段本身不可变，可安全共享其引用；列表不能被外部修改。
            Enabled = enabled;
            Parts = Array.AsReadOnly(copy);
        }

        #endregion

        #region 公共方法

        /// <summary>按列表顺序拼接人工填写的预览内容，不读取真实来源。</summary>
        /// <returns>离线示例文本。</returns>
        public string GetSampleText()
        {
            return string.Concat(Parts.Select(p => p.SampleText));
        }

        #endregion
    }
}
