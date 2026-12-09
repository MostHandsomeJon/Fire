using System;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 独立普通浏览的窗口级显示偏好，不保存文件、不涉及几何或物理尺寸。
    /// </summary>
    internal sealed class VtkViewPreferences
    {
        #region 显示限制

        /// <summary>
        /// 屏幕点大小最小值。
        /// </summary>
        public const int MinPointSize = 1;
        /// <summary>
        /// 屏幕点大小最大值。
        /// </summary>
        public const int MaxPointSize = 8;
        /// <summary>
        /// 新窗口默认点大小。
        /// </summary>
        public const int DefaultPointSize = 2;

        #endregion

        #region 显示状态

        /// <summary>
        /// 屏幕点显示大小；仅用于 Actor 的显示属性。
        /// </summary>
        public int PointSize { get; private set; } = DefaultPointSize;

        #endregion

        #region 偏好更新

        /// <summary>
        /// 更新显示偏好；原生属性调用失败时保留最近一次成功值。
        /// </summary>
        /// <param name="size">普通屏幕点大小。</param>
        /// <param name="apply">已有模型时由宿主提供显示属性更新回调，否则为空。</param>
        /// <returns>实际更新时为 true，相同值不触发重复更新。</returns>
        public bool SetPointSize(int size, Action<int> apply)
        {
            if (size < MinPointSize || size > MaxPointSize)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }
            if (PointSize == size)
            {
                return false;
            }
            // 先更新现有显示对象，再发布偏好；无模型时只记住本窗口的显示选择。
            apply?.Invoke(size);
            PointSize = size;
            return true;
        }

        #endregion
    }
}
