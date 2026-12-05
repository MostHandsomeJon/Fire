using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using FireflyLite.Model.Vision;

namespace FireflyLite.Vision.Operators
{
    /// <summary>用于通用属性控件及参数校验的基础参数类型。</summary>
    public enum VisionParameterType { Text, Integer, Number, Boolean }

    /// <summary>不可变端口定义，由算子提供者声明。</summary>
    public sealed class VisionPortDefinition
    {
        /// <summary>创建端口；输入端口可选，输出端口必须返回。</summary>
        public VisionPortDefinition(string key, string name, VisionDataType dataType, bool required = true)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("端口键不能为空。", nameof(key));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("端口名称不能为空。", nameof(name));
            if (!Enum.IsDefined(typeof(VisionDataType), dataType)) throw new ArgumentOutOfRangeException(nameof(dataType));
            Key = key; Name = name; DataType = dataType; Required = required;
        }
        /// <summary>稳定键，不使用界面显示名称作为绑定依据。</summary>
        public string Key { get; }
        /// <summary>显示名称。</summary>
        public string Name { get; }
        /// <summary>数据类型，第一版只允许精确匹配。</summary>
        public VisionDataType DataType { get; }
        /// <summary>输入是否必需。</summary>
        public bool Required { get; }
    }

    /// <summary>通用参数定义；单位和有效范围由视觉接口提供者确认。</summary>
    public sealed class VisionParameterDefinition
    {
        /// <summary>创建定义并检查默认值，数值范围含边界。</summary>
        public VisionParameterDefinition(string key, string name, VisionParameterType type, string defaultValue,
            string unit = "", double? minimum = null, double? maximum = null)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("参数键不能为空。", nameof(key));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("参数名称不能为空。", nameof(name));
            if (!Enum.IsDefined(typeof(VisionParameterType), type)) throw new ArgumentOutOfRangeException(nameof(type));
            if ((minimum.HasValue && !Finite(minimum.Value)) || (maximum.HasValue && !Finite(maximum.Value))
                || (minimum.HasValue && maximum.HasValue && minimum.Value > maximum.Value))
                throw new ArgumentException("参数范围无效。");
            if ((minimum.HasValue || maximum.HasValue) && type != VisionParameterType.Integer && type != VisionParameterType.Number)
                throw new ArgumentException("仅数值参数允许设置范围。");
            Key = key; Name = name; Type = type; DefaultValue = defaultValue; Unit = unit ?? "";
            Minimum = minimum; Maximum = maximum;
            if (!IsValid(defaultValue)) throw new ArgumentException("默认参数不合法。", nameof(defaultValue));
        }
        /// <summary>参数稳定键。</summary>
        public string Key { get; }
        /// <summary>参数显示名称。</summary>
        public string Name { get; }
        /// <summary>参数类型。</summary>
        public VisionParameterType Type { get; }
        /// <summary>创建节点时复制的默认值。</summary>
        public string DefaultValue { get; }
        /// <summary>显示单位；适配器负责与厂商接口单位转换。</summary>
        public string Unit { get; }
        /// <summary>可选数值下界。</summary>
        public double? Minimum { get; }
        /// <summary>可选数值上界。</summary>
        public double? Maximum { get; }

        /// <summary>按不变区域语言检查文本值，拒绝 NaN、Infinity 及超界数值。</summary>
        public bool IsValid(string value)
        {
            if (value == null) return false;
            if (Type == VisionParameterType.Text) return true;
            if (Type == VisionParameterType.Boolean) { bool b; return bool.TryParse(value, out b); }
            double number;
            if (Type == VisionParameterType.Integer)
            {
                int i;
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return false;
                number = i;
            }
            else if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)) return false;
            return Finite(number) && (!Minimum.HasValue || number >= Minimum.Value)
                && (!Maximum.HasValue || number <= Maximum.Value);
        }

        private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }

    /// <summary>算子元数据与实际节点参数分离；定义可被多个节点共享。</summary>
    public sealed class OperatorDefinition
    {
        /// <summary>创建不可变算子定义，拒绝重复端口及参数键。</summary>
        public OperatorDefinition(string typeId, string name, string category,
            IEnumerable<VisionPortDefinition> inputs, IEnumerable<VisionPortDefinition> outputs,
            IEnumerable<VisionParameterDefinition> parameters = null, string editorKey = null)
        {
            if (string.IsNullOrWhiteSpace(typeId)) throw new ArgumentException("算子类型不能为空。", nameof(typeId));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("算子名称不能为空。", nameof(name));
            TypeId = typeId; Name = name; Category = category ?? ""; EditorKey = editorKey ?? "Auto";
            Inputs = Freeze(inputs, x => x.Key); Outputs = Freeze(outputs, x => x.Key);
            Parameters = Freeze(parameters, x => x.Key);
        }

        /// <summary>稳定算子类型标识。</summary>
        public string TypeId { get; }
        /// <summary>工具箱显示名称。</summary>
        public string Name { get; }
        /// <summary>工具箱分类，例如 2D、3D、数据转换。</summary>
        public string Category { get; }
        /// <summary>参数编辑器标识；不引用实际 WinForms/WPF 控件。</summary>
        public string EditorKey { get; }
        /// <summary>输入端口定义。</summary>
        public IReadOnlyList<VisionPortDefinition> Inputs { get; }
        /// <summary>输出端口定义。</summary>
        public IReadOnlyList<VisionPortDefinition> Outputs { get; }
        /// <summary>参数定义。</summary>
        public IReadOnlyList<VisionParameterDefinition> Parameters { get; }

        private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> source, Func<T, string> key) where T : class
        {
            var values = (source ?? Enumerable.Empty<T>()).ToList();
            if (values.Any(x => x == null) || values.Select(key).Distinct(StringComparer.Ordinal).Count() != values.Count)
                throw new ArgumentException("定义包含空项或重复键。");
            return new ReadOnlyCollection<T>(values);
        }
    }
}
