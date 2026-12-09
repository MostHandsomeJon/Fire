using System;

namespace FireflyLite.Geometry.Preview
{
    /// <summary>
    /// 普通图形预览的归一化二维纹理坐标。U、V 为无量纲数值，
    /// 不表示实际模型尺寸、设备坐标或加工位置。
    /// </summary>
    public readonly struct UvPreviewCoordinate
    {
        #region 属性

        /// <summary>纹理水平方向坐标，范围为 0 至 1。</summary>
        public double U { get; }

        /// <summary>纹理竖直方向坐标，范围为 0 至 1。</summary>
        public double V { get; }

        #endregion

        #region 构造方法

        /// <summary>建立有限且处于归一化显示范围内的坐标。</summary>
        /// <param name="u">纹理横坐标。</param>
        /// <param name="v">纹理纵坐标。</param>
        /// <exception cref="ArgumentOutOfRangeException">坐标非有限或超出显示范围。</exception>
        public UvPreviewCoordinate(double u, double v)
        {
            // 先验证两个分量，避免 NaN 进入二维显示数据。
            Validate(u, nameof(u));
            Validate(v, nameof(v));
            U = u;
            V = v;
        }

        #endregion

        #region 私有方法

        /// <summary>检查归一化纹理坐标的数值边界。</summary>
        /// <param name="value">待校验分量。</param>
        /// <param name="name">异常使用的参数名称。</param>
        private static void Validate(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 1)
                throw new ArgumentOutOfRangeException(name);
        }

        #endregion
    }
}
