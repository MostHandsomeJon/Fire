using System;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 原位编辑时读写文本框的共用小工具。
    /// </summary>
    internal static class EditFieldHelper
    {
        #region 文本

        /// <summary>
        /// 把“—”和空白当成空值。
        /// </summary>
        /// <param name="text">界面文本。</param>
        /// <returns>修剪后的文本；占位或空白则 null。</returns>
        public static string TextOrNull(string text)
        {
            // 1、空白、破折号、未配置都当没有值。
            if (string.IsNullOrWhiteSpace(text) || text == "—" || text == "未配置")
            {
                return null;
            }

            return text.Trim();
        }

        /// <summary>
        /// 把“—”和空白当成空字符串。
        /// </summary>
        /// <param name="text">界面文本。</param>
        /// <returns>修剪后的文本；占位或空白则空串。</returns>
        public static string TextOrEmpty(string text)
        {
            // 1、在 TextOrNull 基础上把 null 收成空串。
            return TextOrNull(text) ?? string.Empty;
        }

        /// <summary>
        /// 从相机类型显示文案还原配置值 Mono / Stereo。
        /// </summary>
        /// <param name="text">界面显示文本。</param>
        /// <returns>Mono、Stereo，或其它原文；空则 null。</returns>
        public static string CameraTypeFromDisplay(string text)
        {
            // 1、先按空值规则处理。
            string value = TextOrNull(text);
            if (value == null)
            {
                return null;
            }

            // 2、双目。
            if (value.IndexOf("Stereo", StringComparison.OrdinalIgnoreCase) >= 0 || value.Contains("双目"))
            {
                return "Stereo";
            }

            // 3、单目。
            if (value.IndexOf("Mono", StringComparison.OrdinalIgnoreCase) >= 0 || value.Contains("单目"))
            {
                return "Mono";
            }

            return value;
        }

        #endregion

        #region 解析

        /// <summary>
        /// 解析必填整数。空或非法时抛出带字段名的异常。
        /// </summary>
        /// <param name="text">界面文本。</param>
        /// <param name="fieldName">字段中文名，用于错误提示。</param>
        /// <returns>整数值。</returns>
        public static int ParseInt(string text, string fieldName)
        {
            // 1、空值不允许。
            string value = TextOrNull(text);
            if (value == null)
            {
                throw new InvalidDataException(fieldName + "：请填写整数。");
            }

            // 2、按不变区域文化解析。
            int parsed;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                throw new InvalidDataException(fieldName + "：不是有效整数。");
            }

            return parsed;
        }

        /// <summary>
        /// 解析可空整数。空值返回 null，非空则走 <see cref="ParseInt"/>。
        /// </summary>
        /// <param name="text">界面文本。</param>
        /// <param name="fieldName">字段中文名，用于错误提示。</param>
        /// <returns>整数或 null。</returns>
        public static int? ParseNullableInt(string text, string fieldName)
        {
            // 1、空直接返回 null。
            string value = TextOrNull(text);
            if (value == null)
            {
                return null;
            }

            // 2、有内容再按必填整数解析。
            return ParseInt(text, fieldName);
        }

        /// <summary>
        /// 解析必填浮点数。空或非法时抛出带字段名的异常。
        /// </summary>
        /// <param name="text">界面文本。</param>
        /// <param name="fieldName">字段中文名，用于错误提示。</param>
        /// <returns>浮点值。</returns>
        public static double ParseDouble(string text, string fieldName)
        {
            // 1、空值不允许。
            string value = TextOrNull(text);
            if (value == null)
            {
                throw new InvalidDataException(fieldName + "：请填写数值。");
            }

            // 2、按不变区域文化解析。
            double parsed;
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
            {
                throw new InvalidDataException(fieldName + "：不是有效数值。");
            }

            return parsed;
        }

        /// <summary>
        /// 解析可空浮点数。空值返回 null，非空则走 <see cref="ParseDouble"/>。
        /// </summary>
        /// <param name="text">界面文本。</param>
        /// <param name="fieldName">字段中文名，用于错误提示。</param>
        /// <returns>浮点或 null。</returns>
        public static double? ParseNullableDouble(string text, string fieldName)
        {
            // 1、空直接返回 null。
            string value = TextOrNull(text);
            if (value == null)
            {
                return null;
            }

            // 2、有内容再按必填浮点解析。
            return ParseDouble(text, fieldName);
        }

        /// <summary>
        /// 复选框勾选状态转布尔：仅 Checked 为 true。
        /// </summary>
        /// <param name="state">复选框状态。</param>
        /// <returns>是否勾选。</returns>
        public static bool ParseBool(CheckState state)
        {
            // 1、只有勾选才当真。
            return state == CheckState.Checked;
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换圆角文本框只读。
        /// </summary>
        /// <param name="box">文本框。可为 null。</param>
        /// <param name="editable">true 可编辑，false 只读。</param>
        public static void SetBoxEditable(RoundedTextBox box, bool editable)
        {
            // 1、有控件才改 ReadOnly。
            if (box != null)
            {
                box.ReadOnly = !editable;
            }
        }

        /// <summary>
        /// 切换复选框是否可点。
        /// </summary>
        /// <param name="box">复选框。可为 null。</param>
        /// <param name="editable">true 可用，false 禁用。</param>
        public static void SetCheckEditable(CheckBox box, bool editable)
        {
            // 1、有控件才改 Enabled。
            if (box != null)
            {
                box.Enabled = editable;
            }
        }

        /// <summary>
        /// 切换下拉或其它控件是否可用。
        /// </summary>
        /// <param name="box">控件。可为 null。</param>
        /// <param name="editable">true 可用，false 禁用。</param>
        public static void SetComboEditable(Control box, bool editable)
        {
            // 1、有控件才改 Enabled。
            if (box != null)
            {
                box.Enabled = editable;
            }
        }

        #endregion
    }
}
