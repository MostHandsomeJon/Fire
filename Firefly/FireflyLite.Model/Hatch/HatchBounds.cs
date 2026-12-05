using System;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 轴对齐包围盒，单位 mm，Y 向上。只描述位置和尺寸，不包含任何几何内容。
    /// 宽度和高度允许为 0，不允许为负，坐标必须是有限数值。
    /// </summary>
    public struct HatchBounds
    {
        /// <summary>
        /// 创建包围盒。
        /// </summary>
        /// <param name="x">左下角 X。</param>
        /// <param name="y">左下角 Y。</param>
        /// <param name="width">宽度，不能为负。</param>
        /// <param name="height">高度，不能为负。</param>
        public HatchBounds(double x, double y, double width, double height)
        {
            // 1、检查数值，NaN、无穷和负尺寸都不允许。
            if (!IsFinite(x) || !IsFinite(y) || !IsFinite(width) || !IsFinite(height))
            {
                throw new ArgumentException("包围盒的坐标和尺寸必须是有限数值。");
            }

            if (width < 0 || height < 0)
            {
                throw new ArgumentException("包围盒的宽度和高度不能为负。");
            }

            // 2、保存。
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>
        /// 左下角 X。
        /// </summary>
        public double X { get; private set; }

        /// <summary>
        /// 左下角 Y。
        /// </summary>
        public double Y { get; private set; }

        /// <summary>
        /// 宽度。
        /// </summary>
        public double Width { get; private set; }

        /// <summary>
        /// 高度。
        /// </summary>
        public double Height { get; private set; }

        /// <summary>
        /// 右边界 X。
        /// </summary>
        public double Right
        {
            get
            {
                return X + Width;
            }
        }

        /// <summary>
        /// 上边界 Y。
        /// </summary>
        public double Top
        {
            get
            {
                return Y + Height;
            }
        }

        /// <summary>
        /// 中心 X。
        /// </summary>
        public double CenterX
        {
            get
            {
                return X + Width / 2;
            }
        }

        /// <summary>
        /// 中心 Y。
        /// </summary>
        public double CenterY
        {
            get
            {
                return Y + Height / 2;
            }
        }

        /// <summary>
        /// 是否为有限数值。
        /// </summary>
        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
