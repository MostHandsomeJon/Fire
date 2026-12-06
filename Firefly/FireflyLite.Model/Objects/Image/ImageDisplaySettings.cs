using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>不可变图片放置尺寸与显示属性，不改变原始资源。</summary>
    public sealed class ImageDisplaySettings
    {
        #region 字段与属性

        /// <summary>显示框宽度，毫米。</summary>
        public double Width { get; }

        /// <summary>显示框高度，毫米。</summary>
        public double Height { get; }

        /// <summary>单轴调整尺寸时是否保持当前显示框宽高比。</summary>
        public bool LockAspectRatio { get; }

        /// <summary>屏幕显示不透明度，0 至 1。</summary>
        public double Opacity { get; }

        #endregion

        #region 构造函数

        /// <summary>创建完整显示配置。</summary>
        /// <param name="width">正显示宽度。</param>
        /// <param name="height">正显示高度。</param>
        /// <param name="lockAspectRatio">是否锁定当前显示框比例。</param>
        /// <param name="opacity">屏幕不透明度。</param>
        public ImageDisplaySettings(double width = 10, double height = 10,
            bool lockAspectRatio = true, double opacity = 1)
        {
            // 先校验所有输入，防止非法尺寸或显示属性进入草稿。
            ObjectCoordinateRules.Check(width, nameof(width), true);
            ObjectCoordinateRules.Check(height, nameof(height), true);
            if (double.IsNaN(opacity) || double.IsInfinity(opacity) || opacity < 0 || opacity > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(opacity));
            }

            Width = width;
            Height = height;
            LockAspectRatio = lockAspectRatio;
            Opacity = opacity;
        }

        #endregion

        #region 公共方法

        /// <summary>按宽度调整显示框；锁定比例时同步计算高度。</summary>
        /// <param name="width">目标宽度。</param>
        /// <returns>新的独立显示配置。</returns>
        public ImageDisplaySettings WithWidth(double width)
        {
            ObjectCoordinateRules.Check(width, nameof(width), true);
            double height = LockAspectRatio ? Height * (width / Width) : Height;
            return new ImageDisplaySettings(width, height, LockAspectRatio, Opacity);
        }

        /// <summary>按高度调整显示框；锁定比例时同步计算宽度。</summary>
        /// <param name="height">目标高度。</param>
        /// <returns>新的独立显示配置。</returns>
        public ImageDisplaySettings WithHeight(double height)
        {
            ObjectCoordinateRules.Check(height, nameof(height), true);
            double width = LockAspectRatio ? Width * (height / Height) : Width;
            return new ImageDisplaySettings(width, height, LockAspectRatio, Opacity);
        }

        #endregion
    }
}
