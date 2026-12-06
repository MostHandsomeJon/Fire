using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using FireflyLite.Model.Vision;

namespace FireflyLite.Vision.Operators
{
    /// <summary>
    /// 用于通用属性控件及参数校验的基础参数类型。
    /// </summary>
    public enum VisionParameterType
    {
        /// <summary>
        /// 文本参数，按原值保存。
        /// </summary>
        Text,
        /// <summary>
        /// 32 位有符号整数。
        /// </summary>
        Integer,
        /// <summary>
        /// 有限双精度数值。
        /// </summary>
        Number,
        /// <summary>
        /// 布尔参数。
        /// </summary>
        Boolean,
        /// <summary>从定义声明的固定选项中选择，工程保存稳定值而非显示名称。</summary>
        Choice
    }

    /// <summary>
    /// 不可变端口定义，由算子提供者声明。
    /// </summary>
    public sealed class VisionPortDefinition
    {
        /// <summary>
        /// 稳定键，不使用界面显示名称作为绑定依据。
        /// </summary>
        public string Key { get; }
        /// <summary>
        /// 显示名称。
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// 数据类型，第一版只允许精确匹配。
        /// </summary>
        public VisionDataType DataType { get; }
        /// <summary>
        /// 输入是否必需。
        /// </summary>
        public bool Required { get; }

        /// <summary>
        /// 创建端口；输入端口可选，输出端口必须返回。
        /// </summary>
        /// <param name="key">稳定端口键，序列化及绑定使用。</param>
        /// <param name="name">界面显示名称。</param>
        /// <param name="dataType">声明的输入或输出数据类型。</param>
        /// <param name="required">输入是否必需；输出仍须返回。</param>
        /// <exception cref="ArgumentException">键或名称为空。</exception>
        /// <exception cref="ArgumentOutOfRangeException">数据类型未定义。</exception>
        public VisionPortDefinition(string key, string name, VisionDataType dataType, bool required = true)
        {
            // 1、先验证端口身份及类型，避免无效定义进入注册器。
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("端口键不能为空。", nameof(key));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("端口名称不能为空。", nameof(name));
            if (!Enum.IsDefined(typeof(VisionDataType), dataType)) throw new ArgumentOutOfRangeException(nameof(dataType));
            // 2、保存不可变元数据，运行期间不允许改变端口契约。
            Key = key;
            Name = name;
            DataType = dataType;
            Required = required;
        }

    }

    /// <summary>不可变选择项，显示名称与持久化值分离。</summary>
    public sealed class VisionParameterChoice
    {
        #region 字段与属性

        /// <summary>稳定选项值；不能随显示语言变化。</summary>
        public string Value { get; }

        /// <summary>用户看到的选项名称。</summary>
        public string Name { get; }

        #endregion

        #region 构造函数

        /// <summary>创建合法选项。</summary>
        /// <param name="value">稳定值。</param>
        /// <param name="name">显示名称。</param>
        /// <exception cref="ArgumentException">稳定值或名称为空。</exception>
        public VisionParameterChoice(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("选择项的值与名称不能为空。");
            }

            Value = value;
            Name = name;
        }

        #endregion
    }

    /// <summary>
    /// 通用参数定义；单位和有效范围由视觉接口提供者确认。
    /// </summary>
    public sealed class VisionParameterDefinition
    {
        /// <summary>
        /// 参数稳定键。
        /// </summary>
        public string Key { get; }
        /// <summary>
        /// 参数显示名称。
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// 参数类型。
        /// </summary>
        public VisionParameterType Type { get; }
        /// <summary>
        /// 创建节点时复制的默认值。
        /// </summary>
        public string DefaultValue { get; }
        /// <summary>
        /// 显示单位；适配器负责与厂商接口单位转换。
        /// </summary>
        public string Unit { get; }
        /// <summary>
        /// 可选数值下界。
        /// </summary>
        public double? Minimum { get; }
        /// <summary>
        /// 可选数值上界。
        /// </summary>
        public double? Maximum { get; }

        /// <summary>不可变选择项列表；非 Choice 参数为空列表。</summary>
        public IReadOnlyList<VisionParameterChoice> Choices { get; }

        /// <summary>
        /// 创建定义并检查默认值，数值范围含边界。
        /// </summary>
        /// <param name="key">参数稳定键。</param>
        /// <param name="name">属性面板显示名称。</param>
        /// <param name="type">参数类型。</param>
        /// <param name="defaultValue">不变区域语言格式的默认值。</param>
        /// <param name="unit">显示单位，可为空。</param>
        /// <param name="minimum">可选下界，含边界。</param>
        /// <param name="maximum">可选上界，含边界。</param>
        /// <param name="choices">Choice 参数的合法选项，其他类型不得提供。</param>
        /// <exception cref="ArgumentException">定义、范围或默认值不合法。</exception>
        public VisionParameterDefinition(string key, string name, VisionParameterType type, string defaultValue,
            string unit = "", double? minimum = null, double? maximum = null,
            IEnumerable<VisionParameterChoice> choices = null)
        {
            // 1、验证参数身份、类型与数值范围，范围只适用于数值参数。
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("参数键不能为空。", nameof(key));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("参数名称不能为空。", nameof(name));
            if (!Enum.IsDefined(typeof(VisionParameterType), type)) throw new ArgumentOutOfRangeException(nameof(type));
            if ((minimum.HasValue && !Finite(minimum.Value)) || (maximum.HasValue && !Finite(maximum.Value))
                || (minimum.HasValue && maximum.HasValue && minimum.Value > maximum.Value))
                throw new ArgumentException("参数范围无效。");
            if ((minimum.HasValue || maximum.HasValue) && type != VisionParameterType.Integer && type != VisionParameterType.Number)
                throw new ArgumentException("仅数值参数允许设置范围。");
            // 2、复制选项并检查唯一稳定值；禁止空选择列表或向非选择参数附加选项。
            var choiceList = (choices ?? Enumerable.Empty<VisionParameterChoice>()).ToList();
            if (choiceList.Any(c => c == null) ||
                choiceList.Select(c => c.Value).Distinct(StringComparer.Ordinal).Count() != choiceList.Count ||
                (type == VisionParameterType.Choice ? choiceList.Count == 0 : choiceList.Count != 0))
            {
                throw new ArgumentException("参数选择项定义不合法。", nameof(choices));
            }

            Choices = choiceList.AsReadOnly();
            // 3、固定参数元数据，再使用同一校验规则核对默认值。
            Key = key;
            Name = name;
            Type = type;
            DefaultValue = defaultValue;
            Unit = unit ?? "";
            Minimum = minimum;
            Maximum = maximum;
            if (!IsValid(defaultValue)) throw new ArgumentException("默认参数不合法。", nameof(defaultValue));
        }

        /// <summary>
        /// 按不变区域语言检查文本值，拒绝 NaN、Infinity 及超界数值。
        /// </summary>
        /// <param name="value">待检查的文本参数。</param>
        /// <returns>符合类型、有限性及范围约束时返回 true。</returns>
        public bool IsValid(string value)
        {
            // 1、先处理空值与非数值类型，文本允许空字符串。
            if (value == null) return false;
            if (Type == VisionParameterType.Text) return true;
            if (Type == VisionParameterType.Choice) return Choices.Any(c => string.Equals(c.Value, value, StringComparison.Ordinal));
            if (Type == VisionParameterType.Boolean) { bool b; return bool.TryParse(value, out b); }
            // 2、数值采用固定区域语言解析，避免不同操作系统小数格式造成工程不一致。
            double number;
            if (Type == VisionParameterType.Integer)
            {
                int i;
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return false;
                number = i;
            }
            else if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)) return false;
            // 3、拒绝非有限值，并检查可选上下界。
            return Finite(number) && (!Minimum.HasValue || number >= Minimum.Value)
                && (!Maximum.HasValue || number <= Maximum.Value);
        }

        /// <summary>
        /// 判断数值能否作为有限参数使用。
        /// </summary>
        /// <param name="value">待检查的双精度数值。</param>
        /// <returns>非 NaN 且非正负无穷时返回 true。</returns>
        private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }

    /// <summary>
    /// 算子元数据与实际节点参数分离；定义可被多个节点共享。
    /// </summary>
    public sealed class OperatorDefinition
    {
        /// <summary>
        /// 稳定算子类型标识。
        /// </summary>
        public string TypeId { get; }
        /// <summary>
        /// 工具箱显示名称。
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// 工具箱分类，例如 2D、3D、数据转换。
        /// </summary>
        public string Category { get; }
        /// <summary>
        /// 参数编辑器标识；不引用实际 WinForms/WPF 控件。
        /// </summary>
        public string EditorKey { get; }
        /// <summary>
        /// 输入端口定义。
        /// </summary>
        public IReadOnlyList<VisionPortDefinition> Inputs { get; }
        /// <summary>
        /// 输出端口定义。
        /// </summary>
        public IReadOnlyList<VisionPortDefinition> Outputs { get; }
        /// <summary>
        /// 参数定义。
        /// </summary>
        public IReadOnlyList<VisionParameterDefinition> Parameters { get; }

        /// <summary>
        /// 创建不可变算子定义，拒绝重复端口及参数键。
        /// </summary>
        /// <param name="typeId">全局稳定类型键。</param>
        /// <param name="name">算子名称。</param>
        /// <param name="category">工具箱分类。</param>
        /// <param name="inputs">输入端口定义，null 视为空集合。</param>
        /// <param name="outputs">输出端口定义，null 视为空集合。</param>
        /// <param name="parameters">参数定义，可为空。</param>
        /// <param name="editorKey">专用编辑器键，默认 Auto。</param>
        /// <exception cref="ArgumentException">标识为空、定义包含空项或重复键。</exception>
        public OperatorDefinition(string typeId, string name, string category,
            IEnumerable<VisionPortDefinition> inputs, IEnumerable<VisionPortDefinition> outputs,
            IEnumerable<VisionParameterDefinition> parameters = null, string editorKey = null)
        {
            // 1、确保算子类型和显示名称可识别。
            if (string.IsNullOrWhiteSpace(typeId)) throw new ArgumentException("算子类型不能为空。", nameof(typeId));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("算子名称不能为空。", nameof(name));
            TypeId = typeId;
            Name = name;
            Category = category ?? "";
            EditorKey = editorKey ?? "Auto";
            // 2、分别冻结输入、输出和参数定义；输入与输出可以使用相同键。
            Inputs = Freeze(inputs, x => x.Key);
            Outputs = Freeze(outputs, x => x.Key);
            Parameters = Freeze(parameters, x => x.Key);
        }

        /// <summary>
        /// 复制并冻结定义列表，避免提供者事后改变已注册契约。
        /// </summary>
        /// <typeparam name="T">定义项的引用类型。</typeparam>
        /// <param name="source">待复制的定义集合，可为空。</param>
        /// <param name="key">获取稳定键的函数。</param>
        /// <returns>保持输入顺序的只读列表。</returns>
        /// <exception cref="ArgumentException">存在空项或重复键。</exception>
        private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> source, Func<T, string> key) where T : class
        {
            // 1、先复制集合，再判定空项和重复键；避免共享可变列表。
            var values = (source ?? Enumerable.Empty<T>()).ToList();
            if (values.Any(x => x == null) || values.Select(key).Distinct(StringComparer.Ordinal).Count() != values.Count)
                throw new ArgumentException("定义包含空项或重复键。");
            return new ReadOnlyCollection<T>(values);
        }
    }
}
