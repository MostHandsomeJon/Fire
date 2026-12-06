using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>离线对象名称的统一验证规则，不负责分配 ID。</summary>
    internal static class ObjectMetadata
    {
        #region 公共方法

        /// <summary>检查并规范显示名称。</summary>
        /// <param name="name">用户输入。</param>
        /// <returns>去除首尾空白的有效名称。</returns>
        internal static string ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("对象名称不能为空。", nameof(name));
            }

            return name.Trim();
        }

        #endregion
    }
}
