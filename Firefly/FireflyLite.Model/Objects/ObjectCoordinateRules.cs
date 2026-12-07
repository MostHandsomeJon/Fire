using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>沿用已有对象编辑坐标范围；仅约束离线输入，不定义物理设备范围。</summary>
    internal static class ObjectCoordinateRules
    {
        #region 内部方法

        /// <summary>检查数值的有限性及已有编辑范围。</summary>
        /// <param name="value">待检查值。</param>
        /// <param name="name">参数名称。</param>
        /// <param name="positive">是否要求严格正值。</param>
        internal static void Check(double value, string name, bool positive = false)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) ||
                Math.Abs(value) > PointObject.MaxCoordinate || (positive && value <= 0))
            {
                throw new ArgumentOutOfRangeException(name, value, "数值超出离线编辑范围。");
            }
        }

        #endregion
    }
}
