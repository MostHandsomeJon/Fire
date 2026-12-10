using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.Operators.Services
{
    /// <summary>
    /// 2D / 3D 算子配置文件的界面层校验规则。
    /// 仅校验 JSON 结构和参数值类型，不加载 DLL、不反射调用函数、不执行视觉算子。
    /// </summary>
    internal static class OperatorJsonSchema
    {
        #region 常量与空文档

        /// <summary>限制配置文件大小，避免界面一次性读取无界文本。</summary>
        internal const int MaximumFileBytes = 256 * 1024;

        /// <summary>单个配置允许的最大算子数量。</summary>
        internal const int MaximumOperators = 512;

        /// <summary>单个算子允许的最大参数数量。</summary>
        internal const int MaximumParameters = 256;

        /// <summary>创建指定维度的空白算子配置。</summary>
        /// <param name="dimension">只能是 2D 或 3D。</param>
        /// <returns>可继续添加算子的独立 JSON 草稿。</returns>
        internal static JObject CreateEmpty(string dimension)
        {
            EnsureDimension(dimension);
            return new JObject
            {
                ["schemaVersion"] = 1,
                ["dimension"] = dimension,
                ["operators"] = new JArray()
            };
        }

        #endregion

        #region 文件读取与验证

        /// <summary>读取本地算子 JSON 并完整校验；失败时不返回半份文档。</summary>
        /// <param name="path">用户选择的本地 JSON 文件。</param>
        /// <param name="expectedDimension">当前页面维度。</param>
        /// <returns>通过结构校验的独立 JSON 对象。</returns>
        internal static JObject Load(string path, string expectedDimension)
        {
            EnsureDimension(expectedDimension);
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("配置文件路径不能为空。", nameof(path));

            // 1、使用同一个已打开文件句柄检查大小并读取，避免路径检查与实际读取指向不同文件。
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length <= 0 || stream.Length > MaximumFileBytes)
                    throw new InvalidDataException("算子 JSON 文件为空或超过 256 KB。");

                // 2、限制 JSON 深度并拒绝重复属性名，避免 JObject 默认覆盖造成配置歧义。
                using (var textReader = new StreamReader(stream, Encoding.UTF8, true, 4096, true))
                using (var jsonReader = new JsonTextReader(textReader)
                {
                    MaxDepth = 32,
                    DateParseHandling = DateParseHandling.None,
                    SupportMultipleContent = false
                })
                {
                    JObject root = JObject.Load(jsonReader, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });

                    // 3、全部结构验证通过后才交给页面替换当前文档。
                    Validate(root, expectedDimension);
                    return root;
                }
            }
        }

        /// <summary>验证维度、算子序号、DLL 函数名、算子级使能和动态参数。</summary>
        /// <param name="root">待验证的 JSON 根对象。</param>
        /// <param name="expectedDimension">当前页面维度，必须精确匹配。</param>
        internal static void Validate(JObject root, string expectedDimension)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            EnsureDimension(expectedDimension);

            // 1、验证文档版本及维度，防止将 2D 配置误导入 3D 页面。
            if (root["schemaVersion"] == null || root["schemaVersion"].Type != JTokenType.Integer ||
                root["schemaVersion"].Value<int>() != 1)
                throw new InvalidDataException("不支持的算子配置 schemaVersion。");
            if (root["dimension"] == null || root["dimension"].Type != JTokenType.String ||
                !string.Equals((string)root["dimension"], expectedDimension, StringComparison.Ordinal))
                throw new InvalidDataException("算子配置维度与当前页面不一致。");

            JArray operators = root["operators"] as JArray;
            if (operators == null || operators.Count > MaximumOperators)
                throw new InvalidDataException("operators 必须是数组，且最多包含 512 个算子。");

            // 2、序号唯一且为正整数；enabled 只属于算子，不属于参数。
            var sequences = new HashSet<int>();
            foreach (JToken token in operators)
            {
                JObject op = token as JObject;
                if (op == null) throw new InvalidDataException("算子条目必须是 JSON 对象。");

                int sequence = ReadRequiredInteger(op, "sequence");
                if (sequence <= 0 || !sequences.Add(sequence))
                    throw new InvalidDataException("算子执行序号必须为唯一正整数。");

                string functionName = ReadRequiredString(op, "dllFunctionName", true);
                bool enabled = ReadRequiredBoolean(op, "enabled");
                if (enabled && string.IsNullOrWhiteSpace(functionName))
                    throw new InvalidDataException("已使能的算子必须填写 DLL 函数名。");

                JArray parameters = op["parameters"] as JArray;
                if (parameters == null || parameters.Count > MaximumParameters)
                    throw new InvalidDataException("每个算子的 parameters 必须是数组，且最多包含 256 项。");

                // 3、参数键在同一算子内唯一；禁止把 enabled 误放到参数对象上。
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (JToken parameterToken in parameters)
                {
                    JObject parameter = parameterToken as JObject;
                    if (parameter == null) throw new InvalidDataException("参数条目必须是 JSON 对象。");
                    if (parameter.Property("enabled", StringComparison.Ordinal) != null)
                        throw new InvalidDataException("使能状态属于算子，不允许配置到单个参数。");

                    string key = ReadRequiredString(parameter, "key", false);
                    ReadRequiredString(parameter, "name", false);
                    if (!keys.Add(key)) throw new InvalidDataException("同一算子内参数键不能重复：" + key);

                    string type = ReadRequiredString(parameter, "type", false);
                    ValidateParameterValue(type, parameter["value"], parameter);
                    JToken unit = parameter["unit"];
                    if (unit != null && unit.Type != JTokenType.String)
                        throw new InvalidDataException("参数 unit 必须是字符串：" + key);
                }
            }
        }

        #endregion

        #region 参数值校验

        /// <summary>按声明类型验证 JSON 值，并应用可选的数值上下界。</summary>
        private static void ValidateParameterValue(string type, JToken value, JObject parameter)
        {
            if (value == null) throw new InvalidDataException("参数缺少 value。");
            bool numeric = false;
            decimal number = 0m;

            switch (type)
            {
                case "string":
                    if (value.Type != JTokenType.String)
                        throw new InvalidDataException("string 参数的 value 必须是字符串。");
                    break;
                case "integer":
                    if (value.Type != JTokenType.Integer)
                        throw new InvalidDataException("integer 参数的 value 必须是整数。");
                    numeric = true;
                    number = value.Value<decimal>();
                    break;
                case "number":
                    if (value.Type != JTokenType.Integer && value.Type != JTokenType.Float)
                        throw new InvalidDataException("number 参数的 value 必须是数值。");
                    numeric = true;
                    number = value.Value<decimal>();
                    break;
                case "boolean":
                    if (value.Type != JTokenType.Boolean)
                        throw new InvalidDataException("boolean 参数的 value 必须是布尔值。");
                    break;
                case "choice":
                    if (value.Type != JTokenType.String)
                        throw new InvalidDataException("choice 参数的 value 必须是稳定字符串值。");
                    ValidateChoiceValue((string)value, parameter["choices"] as JArray);
                    break;
                default:
                    throw new InvalidDataException("不支持的参数类型：" + type);
            }

            // 选择项属于算子定义元数据；非 Choice 参数不能携带 choices，避免产生歧义。
            if (type != "choice" && parameter["choices"] != null)
                throw new InvalidDataException("只有 choice 参数可以声明 choices。");

            JToken minimumToken = parameter["minimum"];
            JToken maximumToken = parameter["maximum"];
            if ((minimumToken != null || maximumToken != null) && !numeric)
                throw new InvalidDataException("只有 integer / number 参数可以声明 minimum 或 maximum。");

            decimal minimum = decimal.MinValue;
            decimal maximum = decimal.MaxValue;
            if (minimumToken != null) minimum = ReadNumericBound(minimumToken, "minimum");
            if (maximumToken != null) maximum = ReadNumericBound(maximumToken, "maximum");
            if (minimum > maximum)
                throw new InvalidDataException("参数 minimum 不能大于 maximum。");
            if (numeric && (number < minimum || number > maximum))
                throw new InvalidDataException("参数 value 超出声明范围。");
        }

        /// <summary>验证 Choice 参数的选项结构、稳定值唯一性及当前值归属。</summary>
        /// <param name="currentValue">当前参数值，使用选项稳定值而非显示名称。</param>
        /// <param name="choices">算子定义提供的选项集合。</param>
        private static void ValidateChoiceValue(string currentValue, JArray choices)
        {
            // 1、选择列表必须存在且有界，防止配置导入生成无意义的大量 UI 项。
            if (choices == null || choices.Count == 0 || choices.Count > 128)
                throw new InvalidDataException("choice 参数必须提供 1 至 128 个 choices。");

            var values = new HashSet<string>(StringComparer.Ordinal);
            bool foundCurrent = false;
            foreach (JToken token in choices)
            {
                JObject choice = token as JObject;
                if (choice == null)
                    throw new InvalidDataException("choice 选项必须是 JSON 对象。");

                string stableValue = ReadRequiredString(choice, "value", false);
                ReadRequiredString(choice, "name", false);
                if (!values.Add(stableValue))
                    throw new InvalidDataException("choice 选项稳定值不能重复：" + stableValue);
                if (string.Equals(stableValue, currentValue, StringComparison.Ordinal))
                    foundCurrent = true;
            }

            // 2、当前值必须指向已声明的稳定值，不能把显示名称误存入工程。
            if (!foundCurrent)
                throw new InvalidDataException("choice 参数 value 不属于 choices 中的稳定值。");
        }

        /// <summary>读取必需的整数属性。</summary>
        private static int ReadRequiredInteger(JObject parent, string key)
        {
            JToken token = parent[key];
            if (token == null || token.Type != JTokenType.Integer)
                throw new InvalidDataException(key + " 必须是整数。");
            return token.Value<int>();
        }

        /// <summary>读取必需的字符串属性，并按需要允许空值。</summary>
        private static string ReadRequiredString(JObject parent, string key, bool allowEmpty)
        {
            JToken token = parent[key];
            if (token == null || token.Type != JTokenType.String)
                throw new InvalidDataException(key + " 必须是字符串。");
            string value = (string)token;
            if (!allowEmpty && string.IsNullOrWhiteSpace(value))
                throw new InvalidDataException(key + " 不能为空。");
            return value;
        }

        /// <summary>读取必需的布尔属性。</summary>
        private static bool ReadRequiredBoolean(JObject parent, string key)
        {
            JToken token = parent[key];
            if (token == null || token.Type != JTokenType.Boolean)
                throw new InvalidDataException(key + " 必须是布尔值。");
            return token.Value<bool>();
        }

        /// <summary>读取有限数值范围边界。</summary>
        private static decimal ReadNumericBound(JToken token, string key)
        {
            if (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)
                throw new InvalidDataException(key + " 必须是数值。");
            return token.Value<decimal>();
        }

        /// <summary>校验页面维度。</summary>
        private static void EnsureDimension(string dimension)
        {
            if (!string.Equals(dimension, "2D", StringComparison.Ordinal) &&
                !string.Equals(dimension, "3D", StringComparison.Ordinal))
                throw new ArgumentException("算子配置维度只能为 2D 或 3D。", nameof(dimension));
        }

        #endregion
    }
}
