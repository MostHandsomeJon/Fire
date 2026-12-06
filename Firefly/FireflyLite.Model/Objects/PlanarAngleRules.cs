using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>独立二维显示角度约定，不引用设备坐标或接口。</summary>
    internal static class PlanarAngleRules
    {
        #region 内部方法

        /// <summary>将有限角度规范化到 [0,360)，不改变几何方向。</summary>
        /// <param name="degrees">角度，单位度。</param>
        /// <returns>规范化角度。</returns>
        internal static double Normalize(double degrees)
        {
            if (double.IsNaN(degrees) || double.IsInfinity(degrees))
            {
                throw new ArgumentOutOfRangeException(nameof(degrees));
            }

            double result = degrees % 360;
            return result < 0 ? result + 360 : result;
        }

        #endregion
    }
}
