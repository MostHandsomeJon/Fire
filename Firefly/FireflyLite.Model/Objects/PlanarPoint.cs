using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>不可变二维编辑坐标，单位毫米；不引用任何显示组件。</summary>
    public readonly struct PlanarPoint : IEquatable<PlanarPoint>
    {
        #region 字段与属性

        /// <summary>水平坐标。</summary>
        public double X { get; }

        /// <summary>垂直坐标，Y 向上。</summary>
        public double Y { get; }

        #endregion

        #region 构造函数

        /// <summary>构造范围内的有限二维坐标。</summary>
        /// <param name="x">水平坐标。</param>
        /// <param name="y">垂直坐标。</param>
        public PlanarPoint(double x, double y)
        {
            ObjectCoordinateRules.Check(x, nameof(x));
            ObjectCoordinateRules.Check(y, nameof(y));
            X = x;
            Y = y;
        }

        #endregion

        #region 公共方法

        /// <summary>精确比较坐标，不引入隐式容差。</summary>
        /// <param name="other">另一坐标。</param>
        /// <returns>坐标相同时为 true。</returns>
        public bool Equals(PlanarPoint other) => X.Equals(other.X) && Y.Equals(other.Y);

        /// <summary>比较装箱对象。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>同类型且坐标相等时为 true。</returns>
        public override bool Equals(object obj) => obj is PlanarPoint other && Equals(other);

        /// <summary>计算与精确比较一致的哈希。</summary>
        /// <returns>坐标哈希。</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return (X.GetHashCode() * 397) ^ Y.GetHashCode();
            }
        }

        #endregion
    }
}
