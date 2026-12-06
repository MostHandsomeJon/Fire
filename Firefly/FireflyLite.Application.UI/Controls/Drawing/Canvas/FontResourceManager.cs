using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>本机屏幕字体资源状态，不代表字形覆盖或其他设备的字体能力。</summary>
    public enum FontResourceStatus
    {
        /// <summary>本机可创建请求的字体族及样式。</summary>
        Available,
        /// <summary>字体族不存在或无法加载。</summary>
        FamilyUnavailable,
        /// <summary>字体样式不可用或发生隐式替换。</summary>
        StyleUnavailable,
        /// <summary>特殊字体适配尚未接入。</summary>
        AdapterUnavailable,
        /// <summary>系统字体服务查询失败。</summary>
        SystemUnavailable
    }

    /// <summary>
    /// 统一离线屏幕字体查询；只返回名称和状态，不持有系统字体句柄。
    /// 不读取私有字体文件、提取字形或生成几何。
    /// </summary>
    public static class FontResourceManager
    {
        #region 公共方法

        /// <summary>查询当前类别可选的本机字体名称。</summary>
        /// <param name="kind">字体类别。</param>
        /// <param name="reason">查询失败或未接入的原因；成功时为空。</param>
        /// <returns>独立的只读名称列表，按名称排序。</returns>
        public static IReadOnlyList<string> ListFamilies(TextFontKind kind, out string reason)
        {
            reason = null;
            if (kind != TextFontKind.TrueType)
            {
                reason = Describe(FontResourceStatus.AdapterUnavailable);
                return Array.AsReadOnly(new string[0]);
            }
            try
            {
                using (var installed = new InstalledFontCollection())
                {
                    var families = installed.Families;
                    try
                    {
                        return Array.AsReadOnly(families.Select(f => f.Name)
                            .Where(n => !string.IsNullOrWhiteSpace(n))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray());
                    }
                    finally
                    {
                        foreach (var family in families) family.Dispose();
                    }
                }
            }
            catch (ArgumentException) { }
            catch (ExternalException) { }
            catch (InvalidOperationException) { }
            reason = Describe(FontResourceStatus.SystemUnavailable);
            return Array.AsReadOnly(new string[0]);
        }

        /// <summary>检查请求字体族及样式在本机是否能创建。</summary>
        /// <param name="settings">不可变字体配置。</param>
        /// <returns>本机资源检查状态，不改变输入配置。</returns>
        public static FontResourceStatus Check(FontSettings settings)
        {
            using (var font = TryCreateScreenFont(settings, 16, out var status))
                return status;
        }

        /// <summary>将资源检查状态转为统一中文反馈。</summary>
        public static string Describe(FontResourceStatus status)
        {
            switch (status)
            {
                case FontResourceStatus.Available: return "本机字体及样式可用";
                case FontResourceStatus.FamilyUnavailable: return "请求的字体族不存在或无法加载";
                case FontResourceStatus.StyleUnavailable: return "请求的字体样式不可用";
                case FontResourceStatus.AdapterUnavailable: return "该字体类别尚未接入显示适配";
                default: return "系统字体服务查询失败";
            }
        }

        #endregion

        #region 内部屏幕适配

        /// <summary>创建短生命周期系统屏幕字体，调用方负责释放；不主动替代请求字体。</summary>
        /// <param name="settings">字体配置。</param>
        /// <param name="pixels">当前屏幕 em 像素大小。</param>
        /// <param name="status">检查状态。</param>
        /// <returns>可用字体或空。</returns>
        internal static Font TryCreateScreenFont(FontSettings settings, float pixels, out FontResourceStatus status)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (float.IsNaN(pixels) || float.IsInfinity(pixels) || pixels < 1 || pixels > 512)
                throw new ArgumentOutOfRangeException(nameof(pixels));
            if (settings.Kind != TextFontKind.TrueType)
            {
                status = FontResourceStatus.AdapterUnavailable;
                return null;
            }

            // 1、确认本机字体身份和组合样式，不接受不同名称的替代字体。
            status = FontResourceStatus.FamilyUnavailable;
            try
            {
                using (var family = new FontFamily(settings.FamilyName))
                {
                    if (!string.Equals(family.Name, settings.FamilyName, StringComparison.OrdinalIgnoreCase))
                        return null;
                    FontStyle style = FontStyle.Regular;
                    if (settings.Bold) style |= FontStyle.Bold;
                    if (settings.Italic) style |= FontStyle.Italic;
                    status = FontResourceStatus.StyleUnavailable;
                    if (!family.IsStyleAvailable(style)) return null;

                    // 2、仅将已验证的屏幕字体交给调用方。
                    var font = new Font(family, pixels, style, GraphicsUnit.Pixel);
                    if (!string.Equals(font.Name, family.Name, StringComparison.OrdinalIgnoreCase) ||
                        font.Style != style)
                    {
                        font.Dispose();
                        return null;
                    }
                    status = FontResourceStatus.Available;
                    return font;
                }
            }
            catch (ArgumentException) { return null; }
            catch (ExternalException) { status = FontResourceStatus.SystemUnavailable; return null; }
            catch (InvalidOperationException) { status = FontResourceStatus.SystemUnavailable; return null; }
        }

        #endregion
    }
}
